using System.Drawing;
using MyProject.Business.Logging;

namespace MyProject.UI.Logging;

/// <summary>
/// 一条日志在界面上的显示结果：显示行和颜色。
/// </summary>
public sealed record LogDisplay(string Line, Color Color);

/// <summary>
/// 日志界面渲染器：把 Business 的 LogEntry 转成带中文前缀、MES 截断、多行缩进、颜色的显示行。
/// 这些属于展示逻辑，所以放在 UI，不放在 Business。
/// </summary>
public static class LogUiRenderer
{
    private const int MesDisplayMaxLength = 300; // MES 报文界面显示最大字符数

    public static LogDisplay Render(LogEntry entry)
    {
        string prefix = entry.Type switch // 界面中文前缀
        {
            LogType.Product => "[正常]",
            LogType.Exception => "[异常]",
            LogType.Mes => "[MES]",
            _ => "[未知]"
        };

        string displayMessage = entry.FullMessage;

        if (entry.Type == LogType.Mes && displayMessage.Length > MesDisplayMaxLength)
        {
            displayMessage = displayMessage[..MesDisplayMaxLength] + "...（完整内容见文件）";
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
            indented = lines[0]
                + Environment.NewLine
                + string.Join(
                    Environment.NewLine,
                    lines.Skip(1).Select(l => "    " + l));
        }

        string displayLine = $"{entry.Timestamp:HH:mm:ss} {prefix} {indented}";

        Color color = entry.Type switch // 深色背景上的日志颜色
        {
            LogType.Product => Color.FromArgb(220, 220, 220),
            LogType.Exception => Color.FromArgb(255, 100, 100),
            LogType.Mes => Color.FromArgb(100, 180, 255),
            _ => Color.FromArgb(220, 220, 220)
        };

        return new LogDisplay(displayLine, color);
    }
}