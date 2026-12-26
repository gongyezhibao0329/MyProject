using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Text;

namespace MyProject.Logging;

/// <summary>
/// 日志核心服务：负责写文件、按天分文件、线程安全、界面事件通知、清理过期日志。
/// 所有模块统一通过 Info / Error / Mes 写日志，不直接操作文件或日志控件。
/// </summary>
public static class LogService
{
    private static readonly object FileLock = new object(); // 保护文件写入的锁，保证多线程追加不冲突

    private static readonly Dictionary<LogType, string> DirectoryMap = new() // 日志类型到目录的映射
    {
        [LogType.Product] = @"D:\Log\ProductLog",
        [LogType.Exception] = @"D:\Log\TryCatchLog",
        [LogType.Mes] = @"D:\Log\MesLog"
    };

    private const int MesDisplayMaxLength = 300; // MES 报文在界面显示的最大字符数，超出截断
    private const int RetentionDays = 30;        // 日志保留天数，启动时清理更早的文件

    /// <summary>
    /// 每写一条日志触发一次，携带完整 LogEntry。界面订阅此事件刷新日志框。
    /// </summary>
    public static event Action<LogEntry>? LogAppended;

    /// <summary>
    /// 写正常日志，保存到 D:\ProductLog。
    /// </summary>
    public static void Info(string message) => Write(LogType.Product, message);

    /// <summary>
    /// 写异常日志，保存到 D:\TryCatchLog。传入 Exception 时自动拼接异常类型和堆栈。
    /// </summary>
    public static void Error(string message, Exception? ex = null)
    {
        string full = ex == null
            ? message
            : $"{message}{Environment.NewLine}{ex}";

        Write(LogType.Exception, full);
    }

    /// <summary>
    /// 写 MES 日志，保存到 D:\MesLog。direction 表示方向，如“发送”“返回”。
    /// </summary>
    public static void Mes(string direction, string payload)
    {
        string full = $"方向={direction} 报文={payload}";
        Write(LogType.Mes, full);
    }

    /// <summary>
    /// 清理超过保留天数的日志文件。启动时调用一次，删除失败不阻塞启动。
    /// </summary>
    public static void CleanupOldLogs()
    {
        DateTime cutoff = DateTime.Today.AddDays(-RetentionDays); // 早于该日期的文件删除

        foreach (string dir in DirectoryMap.Values)
        {
            if (!Directory.Exists(dir))
            {
                continue;
            }

            foreach (string file in Directory.GetFiles(dir, "*.txt"))
            {
                string name = Path.GetFileNameWithoutExtension(file);

                if (!DateTime.TryParseExact(
                        name,
                        "yyyyMMdd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out DateTime fileDate))
                {
                    continue; // 文件名不是日期格式，跳过，避免误删
                }

                if (fileDate < cutoff)
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"删除过期日志失败: {file}, {ex.Message}");
                    }
                }
            }
        }
    }

    private static void Write(LogType type, string fullMessage)
    {
        DateTime now = DateTime.Now;

        WriteToFile(type, now, fullMessage); // 先落盘，保证文件不丢

        LogEntry entry = BuildEntry(type, now, fullMessage); // 再构造界面数据
        LogAppended?.Invoke(entry); // 通知界面刷新，订阅者自行处理线程切换
    }

    private static void WriteToFile(LogType type, DateTime now, string fullMessage)
    {
        try
        {
            string dir = DirectoryMap[type];
            string path = Path.Combine(dir, $"{now:yyyyMMdd}.txt"); // 方案 A：目录区分类型，文件名只用日期
            string line = $"[{now:yyyy-MM-dd HH:mm:ss}] [{type}] {fullMessage}{Environment.NewLine}";

            lock (FileLock)
            {
                Directory.CreateDirectory(dir); // 目录不存在时自动创建，已存在则幂等返回
                File.AppendAllText(path, line, Encoding.UTF8); // 追加写入，跨天自动切新文件
            }
        }
        catch (Exception ex)
        {
            // 写文件失败不能抛异常，否则可能递归调用 Error 导致死循环；界面日志仍会通过事件显示
            Debug.WriteLine($"写日志文件失败: {ex}");
        }
    }

    private static LogEntry BuildEntry(LogType type, DateTime now, string fullMessage)
    {
        string prefix = type switch // 界面中文前缀
        {
            LogType.Product => "[正常]",
            LogType.Exception => "[异常]",
            LogType.Mes => "[MES]",
            _ => "[未知]"
        };

        string displayMessage = fullMessage;

        if (type == LogType.Mes && displayMessage.Length > MesDisplayMaxLength)
        {
            displayMessage = displayMessage[..MesDisplayMaxLength] + "...（完整内容见文件）"; // MES 界面截断
        }

        string[] lines = displayMessage.Split(
            new[] { "\r\n", "\n" },
            StringSplitOptions.None);

        string indented;
        if (lines.Length <= 1)
        {
            indented = displayMessage;
        }
        else
        {
            // 多行日志（如异常堆栈）：第一行带时间戳和前缀，后续行缩进，整块同色
            indented = lines[0]
                + Environment.NewLine
                + string.Join(
                    Environment.NewLine,
                    lines.Skip(1).Select(l => "    " + l));
        }

        string displayLine = $"{now:HH:mm:ss} {prefix} {indented}"; // 界面完整显示行

        Color color = type switch // 界面颜色：深色背景上分别用浅灰、红、蓝
        {
            LogType.Product => Color.FromArgb(220, 220, 220),
            LogType.Exception => Color.FromArgb(255, 100, 100),
            LogType.Mes => Color.FromArgb(100, 180, 255),
            _ => Color.FromArgb(220, 220, 220)
        };

        return new LogEntry(now, type, fullMessage, displayLine, color);
    }
}