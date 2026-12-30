using System.Text.Json;
using System.Text.Json.Serialization;
using MyProject.Business.Logging; // 原来 MyProject.Logging 改成 Business

namespace MyProject.UI.Settings;  // 原来 MyProject.Settings 改成 UI.Settings

/// <summary>
/// 程序持久化设置。当前只保存窗体状态，后续可扩展刷新频率、最大行数等。
/// 存储文件：exe 同目录下 settings.json。
/// </summary>
public sealed class AppSettings
{
    private static readonly string FilePath = Path.Combine(AppContext.BaseDirectory, "settings.json"); // 配置文件路径

    private static readonly JsonSerializerOptions JsonOptions = new() // JSON 序列化选项
    {
        WriteIndented = true, // 缩进，方便现场人工查看和修改
        Converters = { new JsonStringEnumConverter() } // 枚举存成字符串，如 "Maximized"，不存数字
    };
    
    /// <summary>
    /// 当前进程共享的设置实例，Program 启动时赋值。
    /// </summary>
    public static AppSettings Current { get; set; } = new();

    /// <summary>
    /// 上次退出时的窗体状态，只保存 Maximized 或 Normal。
    /// </summary>
    public FormWindowState LastWindowState { get; set; } = FormWindowState.Normal;
    /// <summary>
    /// 数据表自动刷新间隔，单位秒，默认 30。
    /// </summary>
    public int RefreshIntervalSeconds { get; set; } = 30;
    /// <summary>
    /// 是否停止刷新，默认false,不停止
    /// </summary>
    public bool StopRefresh { get; set; } = false;
    /// <summary>
    /// 从 settings.json 读取设置。文件不存在或读取失败时返回默认设置，不阻塞启动。
    /// </summary>
    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                string json = File.ReadAllText(FilePath); // 读取配置文件
                AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions); // 反序列化

                if (settings != null)
                {
                    return settings;
                }
            }
        }
        catch (Exception ex)
        {
            LogService.Error("读取程序设置失败", ex); // 读失败写异常日志，返回默认设置
        }

        return new AppSettings(); // 默认设置：WindowState = Normal
    }

    /// <summary>
    /// 将设置写入 settings.json。
    /// </summary>
    public void Save()
    {
        try
        {
            string json = JsonSerializer.Serialize(this, JsonOptions); // 序列化为带缩进的 JSON
            File.WriteAllText(FilePath, json); // 覆盖写入，设置文件很小，不需要追加
        }
        catch (Exception ex)
        {
            LogService.Error("保存程序设置失败", ex); // 写失败写异常日志，不弹窗打断关闭流程
        }
    }
}