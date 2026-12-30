using Panel = System.Windows.Forms.Panel;
using AntdUI;
using MyProject.Business.Contracts;
using MyProject.Business.Data;
using MyProject.Business.Logging;
using MyProject.Business.Services;
using MyProject.UI.Logging;
using MyProject.UI.Settings;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace MyProject.UI.Forms;

public partial class MainForm : AntdUI.BaseForm
{
    private const int MaxLogLines = 200;
    private const int DefaultDataRows = 200;

    // 窗体初始客户区尺寸
    private static readonly Size InitialClientSize = new(1200, 700);

    // 最小窗体尺寸
    private static readonly Size MinimumClientSize = new(900, 600);

    private bool _isRunning;
    private bool _isLoadingData;

    private readonly ICellInfoService _cellInfoService = new CellInfoService();

    // 日志颜色范围，用于日志裁剪后重新着色
    // 保存当前日志框中显示的日志及其颜色
    private readonly List<LogDisplay> _visibleLogEntries = new();

    // 当前日志框中的实际显示行数
    private int _visibleLogLineCount;

    // 布局容器
    private TableLayoutPanel _mainLayout = null!;
    private Panel _dataPanel = null!;
    private TableLayoutPanel _bottomLayout = null!;
    private Panel _reservedPanel = null!;

    public MainForm()
    {
        InitializeComponent();

        // 使用 DPI 缩放模式
        AutoScaleMode = AutoScaleMode.Dpi;

        // 创建全新的自适应布局
        InitializeResponsiveLayout();

        // 恢复上次窗口状态
        WindowState = AppSettings.Current.LastWindowState == FormWindowState.Maximized
            ? FormWindowState.Maximized
            : FormWindowState.Normal;

        UpdateRunButtonState();

        LogService.LogAppended += OnLogAppended;


        Shown += MainForm_Shown;

        
    }

    /// <summary>
    /// 创建主窗体自适应布局
    /// </summary>
    private void InitializeResponsiveLayout()
    {
        SuspendLayout();

        // ----------------------------------------
        // 1. 主布局：上方数据表，下方操作区
        // ----------------------------------------

        _mainLayout = new TableLayoutPanel
        {
            Name = "mainLayout",
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Color.Transparent
        };

        _mainLayout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100F));

        // 上方数据表占据剩余空间
        _mainLayout.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100F));

        // 下方操作区域保持固定高度
        _mainLayout.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 200F));

        // ----------------------------------------
        // 2. 数据表区域
        // ----------------------------------------

        _dataPanel = new Panel
        {
            Name = "dataPanel",
            Dock = DockStyle.Fill,

            // 左侧 126，顶部 24，右侧 12，底部 16
            Padding = new Padding(126, 50, 12, 16),

            Margin = Padding.Empty,
            BackColor = Color.Transparent,
            
        };

        btnRefresh = new AntdUI.Button
        {
            Name = "btnRefresh",
            Text = "刷新数据",
            Size = new Size(94, 52),
            Location = new Point(122, 0),
            Dock = DockStyle.None,
            Radius = 5
        };
        dgvData.Dock = DockStyle.Fill;
        dgvData.Margin = Padding.Empty;

        _dataPanel.Controls.Add(btnRefresh);
        _dataPanel.Controls.Add(dgvData);

        // ----------------------------------------
        // 3. 底部布局
        // ----------------------------------------

        _bottomLayout = new TableLayoutPanel
        {
            Name = "bottomLayout",
            Dock = DockStyle.Fill,

            ColumnCount = 4,
            RowCount = 1,

            // 左右留白，以及上下留白
            Padding = new Padding(12, 8, 12, 12),

            Margin = Padding.Empty,
            BackColor = Color.Transparent
        };

        // 第一列：启动按钮，固定宽度 94
        _bottomLayout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 94F));

        // 第二列：按钮与日志之间的间距
        _bottomLayout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 20F));

        // 第三列：日志框，占剩余空间的 79%
        _bottomLayout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 79F));

        // 第四列：预留区域，占剩余空间的 21%
        _bottomLayout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 21F));

        _bottomLayout.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100F));

        // ----------------------------------------
        // 4. 启动按钮
        // ----------------------------------------

        btnRun.Size = new Size(94, 56);

        // 靠左下角
        btnRun.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;

        btnRun.Margin = Padding.Empty;

        // ----------------------------------------
        // 5. 日志框
        // ----------------------------------------

        rtbLog.Dock = DockStyle.Fill;

        rtbLog.Margin = Padding.Empty;
        rtbLog.Multiline = true;
        rtbLog.ReadOnly = true;
        rtbLog.AutoScroll = true;

        rtbLog.BackColor = Color.FromArgb(30, 30, 30);
        rtbLog.BorderColor = Color.Gray;
        rtbLog.ForeColor = Color.Gainsboro;

        // 清除 Designer 中可能残留的测试文本
        rtbLog.Text = string.Empty;

        // ----------------------------------------
        // 6. 右侧预留区域
        // ----------------------------------------

        _reservedPanel = new Panel
        {
            Name = "reservedPanel",
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            BackColor = Color.Transparent
        };

        // ----------------------------------------
        // 7. 将控件放入布局
        // ----------------------------------------

        _bottomLayout.Controls.Add(btnRun, 0, 0);
        _bottomLayout.Controls.Add(rtbLog, 2, 0);
        _bottomLayout.Controls.Add(_reservedPanel, 3, 0);

        _mainLayout.Controls.Add(_dataPanel, 0, 0);
        _mainLayout.Controls.Add(_bottomLayout, 0, 1);

        Controls.Add(_mainLayout);

        // 设置窗体初始尺寸和最小尺寸
        ClientSize = InitialClientSize;
        MinimumSize = new Size(
            MinimumClientSize.Width + (Width - ClientSize.Width),
            MinimumClientSize.Height + (Height - ClientSize.Height));

        ResumeLayout(true);
    }

    // ----------------------------------------
    // 窗体生命周期
    // ----------------------------------------

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        AppSettings.Current.LastWindowState =
            WindowState == FormWindowState.Maximized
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
        LogService.Info("主窗体加载完成");

        await LoadCellInfoAsync();
    }

    // ----------------------------------------
    // 数据加载
    // ----------------------------------------

    private async Task LoadCellInfoAsync()
    {
        if (_isLoadingData)
        {
            return;
        }

        _isLoadingData = true;

        try
        {
            CellInfoLoadResult result =
                await _cellInfoService.LoadAsync(DefaultDataRows);

            if (IsDisposed)
            {
                return;
            }

            BindCellInfo(result);
            // 第一组：裁剪前测试
            LogService.Info("裁剪前：正常日志");
            LogService.Error("裁剪前：异常日志");
            LogService.Mes("裁剪前：MES日志", "");

            // 连续输出 200 条正常日志
            for (int i = 0; i < 50; i++)
            {
                LogService.Info($"测试日志 {i + 1}");
                await Task.Delay(100);
            }

            // 第二组：裁剪后测试
            LogService.Info("裁剪后：正常日志");
            LogService.Error("裁剪后：异常日志");
            LogService.Mes("裁剪后：MES日志", "");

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
    /// 将 DataTable 绑定到 AntdUI.Table
    /// </summary>
    private void BindCellInfo(CellInfoLoadResult result)
    {
        var columns = new AntdUI.ColumnCollection();

        foreach (DataColumn dataColumn in result.Data.Columns)
        {
            string header =
                result.ColumnComments.TryGetValue(
                    dataColumn.ColumnName,
                    out string? comment)
                && !string.IsNullOrWhiteSpace(comment)
                    ? comment
                    : dataColumn.ColumnName;

            var column = new AntdUI.Column(
                dataColumn.ColumnName,
                header);

            if (dataColumn.DataType == typeof(DateTime)
                || dataColumn.DataType == typeof(DateTime?))
            {
                column.DisplayFormat = "yyyy-MM-dd HH:mm:ss";
            }

            columns.Add(column);
        }

        dgvData.Columns = columns;
        dgvData.DataSource = result.Data;
    }

    // ----------------------------------------
    // 启动按钮
    // ----------------------------------------

    private void BtnRun_Click(object? sender, EventArgs e)
    {
        _isRunning = !_isRunning;

        UpdateRunButtonState();

        LogService.Info(
            $"主运行状态切换: {(_isRunning ? "运行中" : "启动")}");
    }

    private void UpdateRunButtonState()
    {
        if (_isRunning)
        {
            btnRun.Text = "运行中";
            btnRun.Type = AntdUI.TTypeMini.Success;
            btnRun.BackColor = Color.Green;
        }
        else
        {
            btnRun.Text = "启动";
            btnRun.Type = AntdUI.TTypeMini.Error;
            btnRun.BackColor = Color.Red;
        }
    }

    // ----------------------------------------
    // 日志显示
    // ----------------------------------------

    private void OnLogAppended(LogEntry entry)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        if (rtbLog.InvokeRequired)
        {
            rtbLog.BeginInvoke(
                new Action<LogEntry>(AppendEntryToUi),
                entry);

            return;
        }

        AppendEntryToUi(entry);
    }

    private void AppendEntryToUi(LogEntry entry)
    {
        // 获取日志显示内容和颜色
        LogDisplay display = LogUiRenderer.Render(entry);

        // 拼接换行符
        string textToAppend =
            display.Line + Environment.NewLine;

        // 保存日志显示数据
        _visibleLogEntries.Add(display);

        // 统计这条日志占用的实际显示行数
        int lineCount = textToAppend.Count(c => c == '\n');

        _visibleLogLineCount += lineCount;

        // 超过最大显示行数时，重新构建日志框
        if (_visibleLogLineCount > MaxLogLines)
        {
            TrimLogLines();
            return;
        }

        // 创建文本配置
        var config = new TextOpConfig
        {
            Fore = display.Color,
            Redraw = true
        };

        // 追加文本时直接指定颜色
        rtbLog.AppendText(textToAppend, config);

        // 滚动到末尾
        rtbLog.ScrollToEnd();
    }

    /// <summary>
    /// 超过最大行数时，裁剪最早的日志
    /// </summary>
    /// <summary>
    /// 超过最大显示行数时，删除最早的日志并重建日志框
    /// </summary>
    private void TrimLogLines()
    {
        // 从最早的日志开始删除，直到不超过最大显示行数
        while (_visibleLogLineCount > MaxLogLines
            && _visibleLogEntries.Count > 0)
        {
            LogDisplay firstEntry = _visibleLogEntries[0];

            // 计算这条日志占用的显示行数
            int lineCount =
                (firstEntry.Line + Environment.NewLine)
                .Count(c => c == '\n');

            _visibleLogLineCount -= lineCount;

            _visibleLogEntries.RemoveAt(0);
        }

        // 清除 AntdUI Input 内部保存的历史样式
        rtbLog.ClearStyle(false);

        // 清空原来的文本
        rtbLog.Text = string.Empty;

        // 重新追加保留的日志
        foreach (LogDisplay display in _visibleLogEntries)
        {
            string textToAppend =
                display.Line + Environment.NewLine;

            var config = new TextOpConfig
            {
                Fore = display.Color,
                Redraw = false
            };

            rtbLog.AppendText(textToAppend, config);
        }

        // 滚动到末尾
        rtbLog.SetTextSelectionEnd = true;

        // 所有日志追加完成后统一刷新
        rtbLog.Invalidate();

        rtbLog.ScrollToEnd();
    }

    

    // ----------------------------------------
    // 控件字段
    // ----------------------------------------

    private AntdUI.Button btnRun = null!;
    private AntdUI.Button btnRefresh = null!;
    private AntdUI.Input rtbLog = null!;
    private AntdUI.Table dgvData = null!;
}
