using MyProject.Business.Contracts;
using MyProject.Business.Data;
using MyProject.Business.Logging;
using MyProject.Business.Services;
using MyProject.UI.Logging;
using MyProject.UI.Settings;
using System.Data;
using System.Drawing;

namespace MyProject.UI.Forms;

public partial class MainForm : AntdUI.BaseForm
{
    private const int MaxLogLines = 200;
    private const int DefaultDataRows = 200;

    private bool _isRunning;
    private bool _isLoadingData;
    private readonly ICellInfoService _cellInfoService = new CellInfoService();

    // 用于记录日志中每行的起始字符索引，TrimLogLines 时用来重新应用颜色
    private readonly List<(int Start, int Length, Color Color)> _logStyleRanges = new();

    public MainForm()
    {
        InitializeComponent();

        // AutoSizeFormHelper 已移除，缩放和 DPI 由 AntdUI.BaseForm 接管
        WindowState = AppSettings.Current.LastWindowState == FormWindowState.Maximized
            ? FormWindowState.Maximized
            : FormWindowState.Normal;

        UpdateRunButtonState();
        LogService.LogAppended += OnLogAppended;
        LogService.Info("主窗体已加载");
        LogService.Error("主窗体已加载");
        LogService.Mes("主窗体已加载","");

        Shown += MainForm_Shown;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        AppSettings.Current.LastWindowState = WindowState == FormWindowState.Maximized
            ? FormWindowState.Maximized
            : FormWindowState.Normal;
        AppSettings.Current.Save();

        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        LogService.LogAppended -= OnLogAppended;
        base.OnFormClosed(e);
    }

    private async void MainForm_Shown(object? sender, EventArgs e)
    {
        await LoadCellInfoAsync();
    }

    private async Task LoadCellInfoAsync()
    {
        if (_isLoadingData)
        {
            return;
        }

        _isLoadingData = true;

        try
        {
            CellInfoLoadResult result = await _cellInfoService.LoadAsync(DefaultDataRows);

            if (IsDisposed)
            {
                return;
            }

            BindCellInfo(result);
            LogService.Info("数据表加载成功！");
        }
        catch (Exception ex)
        {
            LogService.Error("数据表加载失败！！！", ex);
        }
        finally
        {
            _isLoadingData = false;
        }
    }

    /// <summary>
    /// 将 DataTable 绑定到 AntdUI.Table。
    /// Table 需要先构建 Columns，再设置 DataSource；表头文本取自字段注释，时间列通过 DisplayFormat 格式化。
    /// </summary>
    private void BindCellInfo(CellInfoLoadResult result)
    {
        // AntdUI.Table 不会自动从 DataTable 生成列，必须手动构建 ColumnCollection
        var columns = new AntdUI.ColumnCollection();

        foreach (DataColumn dataColumn in result.Data.Columns)
        {
            string header = result.ColumnComments.TryGetValue(dataColumn.ColumnName, out string? comment)
                && !string.IsNullOrWhiteSpace(comment)
                ? comment
                : dataColumn.ColumnName;

            var column = new AntdUI.Column(dataColumn.ColumnName, header);

            // 时间列设置显示格式，补上秒
            if (dataColumn.DataType == typeof(DateTime) || dataColumn.DataType == typeof(DateTime?))
            {
                column.DisplayFormat = "yyyy-MM-dd HH:mm:ss";
            }

            columns.Add(column);
        }

        dgvData.Columns = columns;
        dgvData.DataSource = result.Data;
    }

    private void BtnRun_Click(object? sender, EventArgs e)
    {
        _isRunning = !_isRunning;
        UpdateRunButtonState();
        LogService.Info($"主运行状态切换: {(_isRunning ? "运行中" : "启动")}");
    }

    private void UpdateRunButtonState()
    {
        if (_isRunning)
        {
            btnRun.Text = "运行中";
            btnRun.Type = AntdUI.TTypeMini.Success; // 绿色
            btnRun.BackColor = Color.Green;              // 兜底显式指定
        }
        else
        {
            btnRun.Text = "启动";
            btnRun.Type = AntdUI.TTypeMini.Error;   // 红色
            btnRun.BackColor = Color.Red;                // 兜底显式指定
        }
    }

    // ───────────────────────── 日志显示 ─────────────────────────

    private void OnLogAppended(LogEntry entry)
    {
        if (rtbLog.InvokeRequired)
        {
            rtbLog.BeginInvoke(new Action<LogEntry>(AppendEntryToUi), entry);
            return;
        }

        AppendEntryToUi(entry);
    }

    /// <summary>
    /// 在 UI 线程追加一条日志到 AntdUI.Input。
    /// 与 RichTextBox 的 SelectionColor 不同，Input 使用 SetStyle 按字符范围着色。
    /// </summary>
    private void AppendEntryToUi(LogEntry entry)
    {
        LogDisplay display = LogUiRenderer.Render(entry);
        string textToAppend = display.Line + Environment.NewLine;

        int startIndex = rtbLog.Text?.Length ?? 0;
        rtbLog.AppendText(textToAppend);
        rtbLog.SetStyle(startIndex, textToAppend.Length, fore: display.Color);
        rtbLog.SetTextSelectionEnd = true; // 光标跟随到末尾

        _logStyleRanges.Add((startIndex, textToAppend.Length, display.Color));

        TrimLogLines();
    }

    private void ScrollLogToEnd()
    {
        rtbLog.SetTextSelectionEnd = true;
    }

    /// <summary>
    /// 按行数裁剪日志。AntdUI.Input 没有 RichTextBox 的 Select/SelectedText，
    /// 这里通过截断 Text 并用保留的样式范围重新着色。
    /// ⚠️ 此方法需要在实际环境中验证：不同 AntdUI 版本对 Text 赋值后 SetStyle 的行为可能不同。
    /// </summary>
    private void TrimLogLines()
    {
        int totalLines = rtbLog.TextTotalLine;
        if (totalLines <= MaxLogLines)
        {
            return;
        }

        // 需要删掉的行数
        int excess = totalLines - MaxLogLines;

        // 找到要保留的文本起点：按换行符计数，跳过最早的 excess 行
        string text = rtbLog.Text ?? string.Empty;
        int cutIndex = FindCutIndex(text, excess);
        if (cutIndex <= 0)
        {
            return;
        }

        string keptText = text.Substring(cutIndex);

        // 重新计算保留文本中每个样式范围的新起止位置
        var newRanges = new List<(int Start, int Length, Color Color)>();
        foreach (var range in _logStyleRanges)
        {
            int newStart = range.Start - cutIndex;
            int newEnd = newStart + range.Length;

            if (newEnd <= 0)
            {
                continue; // 整段都在被裁掉的部分里
            }

            if (newStart < 0)
            {
                newStart = 0;
                newEnd = Math.Min(newEnd, keptText.Length);
            }

            if (newStart < keptText.Length)
            {
                newEnd = Math.Min(newEnd, keptText.Length);
                newRanges.Add((newStart, newEnd - newStart, range.Color));
            }
        }

        _logStyleRanges.Clear();
        _logStyleRanges.AddRange(newRanges);

        rtbLog.Text = keptText;

        // 重新应用颜色
        foreach (var range in _logStyleRanges)
        {
            rtbLog.SetStyle(range.Start, range.Length, fore: range.Color);
        }
    }

    private static int FindCutIndex(string text, int linesToSkip)
    {
        int index = 0;
        for (int i = 0; i < linesToSkip; i++)
        {
            int next = text.IndexOf('\n', index);
            if (next < 0)
            {
                return -1;
            }

            index = next + 1;
        }

        return index;
    }

    //private void ScrollLogToEnd()
    //{
    //    // Input 没有 ScrollToCaret，用 SetTextSelectionEnd 让光标跟随到末尾
    //    rtbLog.SetTextSelectionEnd = true;
    //    rtbLog.Text = rtbLog.Text; // 触发重绘和滚动（如果 SetTextSelectionEnd 单独不生效）
    //}
}