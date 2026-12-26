using System.Drawing;

namespace MyProject.Logging;

/// <summary>
/// 单条日志的数据结构。LogService 写文件后构造此对象并通过事件推给界面。
/// FullMessage 用于文件，DisplayLine 用于界面，两者分离是为了界面可以截断和加前缀。
/// </summary>
public sealed class LogEntry
{
    public DateTime Timestamp { get; }      // 日志产生时间
    public LogType Type { get; }            // 日志类型
    public string FullMessage { get; }      // 写文件的完整内容，不含时间戳和前缀
    public string DisplayLine { get; }      // 界面显示行，含时间戳、中文前缀、多行缩进、MES 截断
    public Color DisplayColor { get; }      // 界面显示颜色

    public LogEntry(
        DateTime timestamp,
        LogType type,
        string fullMessage,
        string displayLine,
        Color displayColor)
    {
        Timestamp = timestamp;
        Type = type;
        FullMessage = fullMessage;
        DisplayLine = displayLine;
        DisplayColor = displayColor;
    }
}