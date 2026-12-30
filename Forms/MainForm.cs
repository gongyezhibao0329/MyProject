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
using System.Globalization;
using AntdUI.Svg;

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
    private System.Windows.Forms.Timer _refreshTimer = null!;
    private int _refreshIntervalSeconds = 30; // 当前生效的刷新间隔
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

        _refreshTimer = new System.Windows.Forms.Timer();
        _refreshTimer.Tick += RefreshTimer_Tick;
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

        btnRefresh.Location = new Point(122, 0);
        btnRefresh.Dock = DockStyle.None;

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
        // ----------------------------------------
        // 4. 刷新频率
        // ----------------------------------------
        lblRefreshInterval = new AntdUI.Label
        {
            Text = "刷新频率(秒):",
            
            BackColor = Color.Transparent,
            Location = new Point(230, 16),
            AutoSize = true
        };
        // ----------------------------------------
        // 5. 刷新频率Input
        // ----------------------------------------
        nudRefreshInterval = new AntdUI.InputNumber
        {
            Location = new Point(320, 3),
            Size = new Size(80, 46),
            Minimum = 1m,
            Maximum = 3600m,
            Increment = 10m,
            DecimalPlaces = 0,
            Value = AppSettings.Current.RefreshIntervalSeconds
        };
        _dataPanel.Controls.Add(lblRefreshInterval); 
        _dataPanel.Controls.Add(nudRefreshInterval);
        // ----------------------------------------
        // 6. 停止频率lable
        // ----------------------------------------
        lblStopRefresh = new AntdUI.Label
        {
            Name = "lblStopRefresh",
            Text = "停止刷新",
            Location = new Point(420, 16),
            AutoSize = true
        };
        // ----------------------------------------
        // 7. 停止频率switch
        // ----------------------------------------
        swStopRefresh = new AntdUI.Switch
        {
            Name = "swStopRefresh",
            Location = new Point(482, 8),
            Size = new Size(54, 36),
            Checked = AppSettings.Current.StopRefresh // 从配置恢复上次状态，默认 false
        };

        _dataPanel.Controls.Add(lblStopRefresh);
        _dataPanel.Controls.Add(swStopRefresh);
        // ----------------------------------------
        // 8. 筛选框Lable
        // ----------------------------------------
        lblSortField = new AntdUI.Label
        {
            Name = "lblSortField",
            Text = "排序字段",
            Location = new Point(570, 16),
            AutoSize = true
        };
        // ----------------------------------------
        // 9. 筛选框
        // ----------------------------------------
        cboSortField = new AntdUI.Select
        {
            Name = "cbSortField",
            Location = new Point(635, 3),
            Size = new Size(160, 48),
            PlaceholderText = "默认倒序",
        };
        // ----------------------------------------
        // 10. 正序排列按钮
        // ----------------------------------------
        btnSortAsc = new AntdUI.Button
        {
            Name = "btnSortAsc",
            Text = "正序排列",
            Location = new Point(790, 7),
            Size = new Size(100, 40),
            Radius = 5,
            Type = AntdUI.TTypeMini.Default
        };
        // ----------------------------------------
        // 11. 搜索框Input
        // ----------------------------------------
        txtSearch = new AntdUI.Input
        {
            Name = "txtSearch",
            Location = new Point(900, 7),
            Size = new Size(360, 40),
            PlaceholderText = "输入 KeyName 搜索，回车确认",
            AcceptsEnter = true
        };
        // ----------------------------------------
        // 12. 查找按钮
        // ----------------------------------------
        btnSearch = new AntdUI.Button
        {
            Name = "btnSearch",
            Text = "搜索",
            Location = new Point(1270, 7),
            Size = new Size(80, 40),
            Radius = 5,
            Type = AntdUI.TTypeMini.Primary
        };

        _dataPanel.Controls.Add(txtSearch);
        _dataPanel.Controls.Add(btnSearch);
        _dataPanel.Controls.Add(btnSortAsc);
        _dataPanel.Controls.Add(lblSortField);
        _dataPanel.Controls.Add(cboSortField);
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
        BindEvents();
        ResumeLayout(true);
    }
    private void BindEvents()
    {
        nudRefreshInterval.ValueChanged += NudRefreshInterval_ValueChanged;
        swStopRefresh.CheckedChanged += SwStopRefresh_CheckedChanged;
        cboSortField.SelectedValueChanged += CboSortField_SelectedValueChanged;
        txtSearch.KeyPress += TxtSearch_KeyPress;
        btnSearch.Click += BtnSearch_Click;
        btnSortAsc.Click += BtnSortAsc_Click;
        btnRun.Click += BtnRun_Click;
        btnRefresh.Click += BtnRefresh_Click;
    }

    private void CboSortField_SelectedValueChanged(object? sender, AntdUI.ObjectNEventArgs e)
    {
        string? field = e.Value?.ToString();

        if (string.IsNullOrEmpty(field))
        {
            LogService.Info("排序字段已清空，恢复默认排序");
        }
        else
        {
            LogService.Info($"排序字段切换为: {field}");
        }

        UpdateSortAscButtonEnabled(field); // 直接把事件里的值传进去，不等 SelectedValue 更新

        _ = LoadCellInfoAsync();
    }

    private void SwStopRefresh_CheckedChanged(object sender, BoolEventArgs e)
    {
        AppSettings.Current.StopRefresh = e.Value;
        if (e.Value)
        {
            StopRefreshTimer();
            LogService.Info("定时刷新已停止");
        }
        else
        {
            StartRefreshTimer();
            LogService.Info("定时刷新已恢复");
        }
    }

    private async void BtnRefresh_Click(object? sender, EventArgs e)
    {
        if (_isLoadingData)
        {
            LogService.Info("数据表正在加载，请稍后......");
            return;
        }
        LogService.Info("手动刷新数据表");
        btnRefresh.Enabled = false;
        try
        {
            await LoadCellInfoAsync();
        }
        finally
        {
            btnRefresh.Enabled = true;
        }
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

        if (_refreshTimer != null)
        {
            _refreshTimer.Stop();
            _refreshTimer.Tick -= RefreshTimer_Tick;
            _refreshTimer.Dispose();
        }
        LogService.LogAppended -= OnLogAppended;

        base.OnFormClosed(e);
    }

    private async void MainForm_Shown(object? sender, EventArgs e)
    {
        LogService.Info("主窗体加载完成");

        await LoadCellInfoAsync();

        if (!swStopRefresh.Checked)
        {
            StartRefreshTimer();
        }

        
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
            string? sortColumn = cboSortField.SelectedValue?.ToString();
            CellInfoLoadResult result =
                await _cellInfoService.LoadAsync(
    DefaultDataRows, sortColumn, _sortAscending, _searchKeyword);

            if (IsDisposed)
            {
                return;
            }

            BindCellInfo(result);

            if (_isSearchMode && result.Data.Rows.Count == 0)
            {
                LogService.Info($"未找到 KeyName 包含 \"{_searchKeyword}\" 的数据");
            }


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
        FillSortFieldOptions(result.Data,result.ColumnComments);

    }
    private void FillSortFieldOptions(DataTable data, IReadOnlyDictionary<string, string> comments)
    {
        string? currentValue = cboSortField.SelectedValue?.ToString();

        cboSortField.Items.Clear();

        // 第一项固定为“无”，Tag 用空字符串，表示不选排序字段
        cboSortField.Items.Add(new AntdUI.SelectItem("无", string.Empty));

        foreach (DataColumn column in data.Columns)
        {
            if (column.DataType == typeof(DateTime) || column.DataType == typeof(DateTime?))
            {
                string display = comments.TryGetValue(column.ColumnName, out string? c)
                    && !string.IsNullOrWhiteSpace(c)
                    ? c
                    : column.ColumnName;

                cboSortField.Items.Add(new AntdUI.SelectItem(display, column.ColumnName));
            }
        }

        // 尝试恢复上次选中项；没找到或之前就是“无”，就选第一项
        bool restored = false;

        if (!string.IsNullOrEmpty(currentValue))
        {
            for (int i = 0; i < cboSortField.Items.Count; i++)
            {
                if (cboSortField.Items[i] is AntdUI.SelectItem item
                    && item.Tag?.ToString() == currentValue)
                {
                    cboSortField.SelectedIndex = i;
                    restored = true;
                    break;
                }
            }
        }

        if (!restored)
        {
            cboSortField.SelectedIndex = 0; // 选中“无”
        }

        UpdateSortAscButtonEnabled(cboSortField.SelectedValue?.ToString()); // 重建选项后同步按钮可用性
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
    // 定时刷新
    // ----------------------------------------

    private async void RefreshTimer_Tick(object? sender, EventArgs e)
    {
        _refreshTimer.Stop(); // 先停，防止上一次加载未完成时再次触发

        try
        {
            await LoadCellInfoAsync();
        }
        finally
        {
            StartRefreshTimer(); // 加载结束后按当前配置恢复定时器
        }
    }

    private void StartRefreshTimer()
    {
        if (_refreshTimer == null || swStopRefresh.Checked)
        {
            return;
        }

        _refreshTimer.Stop();
        _refreshTimer.Interval = _refreshIntervalSeconds * 1000;
        _refreshTimer.Start();
    }

    private void StopRefreshTimer()
    {
        _refreshTimer?.Stop();
    }

    private void NudRefreshInterval_ValueChanged(object sender, AntdUI.DecimalEventArgs e)
    {
        int newInterval = (int)e.Value;
        if (newInterval == _refreshIntervalSeconds)
        {
            return;
        }

        _refreshIntervalSeconds = newInterval;
        AppSettings.Current.RefreshIntervalSeconds = newInterval;
        StartRefreshTimer();
        LogService.Info($"刷新频率已调整为 {newInterval} 秒");
    }
    //private void CboSortField_SelectedValueChanged(object? sender, object? value)
    //{
    //    string? field = value?.ToString();

    //    if (string.IsNullOrEmpty(field))
    //    {
    //        LogService.Info("排序字段已清空，恢复默认排序");
    //    }
    //    else
    //    {
    //        LogService.Info($"排序字段切换为: {field}");
    //    }

    //    UpdateSortAscButtonEnabled(); // 立即同步按钮可用性，不等下一次刷新

    //    _ = LoadCellInfoAsync(); // 立即按新排序刷新
    //}

    private void BtnSortAsc_Click(object? sender, EventArgs e)
    {
        _sortAscending = !_sortAscending;
        UpdateSortAscButton();
        LogService.Info($"排序方向切换为: {(_sortAscending ? "正序" : "默认")}");

        _ = LoadCellInfoAsync(); // 立即按新方向刷新
    }
    private void TxtSearch_KeyPress(object? sender, KeyPressEventArgs e)
    {
        if (e.KeyChar == (char)Keys.Enter)
        {
            e.Handled = true;
            _ = ExecuteSearchAsync();
        }
    }

    private void BtnSearch_Click(object? sender, EventArgs e)
    {
        _ = ExecuteSearchAsync();
    }

    private async Task ExecuteSearchAsync()
    {
        if (_isLoadingData)
        {
            LogService.Info("数据表正在加载，请稍后......");
            return;
        }

        string keyword = txtSearch.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(keyword))
        {
            LogService.Info("搜索关键词为空，恢复全量数据");
            _searchKeyword = string.Empty;
            _isSearchMode = false;
            await LoadCellInfoAsync();
            return;
        }

        LogService.Info($"开始搜索 KeyName: {keyword}");
        _searchKeyword = keyword;
        _isSearchMode = true;

        // 搜索后进入停止刷新状态
        if (!swStopRefresh.Checked)
        {
            swStopRefresh.Checked = true; // 会触发 CheckedChanged，停止定时器并写日志
        }
        else
        {
            swStopRefresh.Checked = false; // 恢复定时刷新
        }
        await LoadCellInfoAsync();
    }
    private void UpdateSortAscButton()
    {
        if (_sortAscending)
        {
            btnSortAsc.Type = AntdUI.TTypeMini.Success;
            btnSortAsc.BackColor = Color.Green;
        }
        else
        {
            btnSortAsc.Type = AntdUI.TTypeMini.Default;
            btnSortAsc.DefaultBack = Color.Gray; // Default 模式下背景色走 DefaultBack
            btnSortAsc.BackColor = Color.Gray;
        }
    }
    /// <summary>
    /// 根据当前是否选中了排序字段，同步“正序排列”按钮的可用性和颜色。
    /// 选“无”或未选字段时禁用按钮并重置正序状态。
    /// </summary>
    private void UpdateSortAscButtonEnabled(string? sortColumn)
    {
        bool hasField = !string.IsNullOrEmpty(sortColumn);

        btnSortAsc.Enabled = hasField;

        if (!hasField)
        {
            _sortAscending = false;
        }

        UpdateSortAscButton();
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
    private AntdUI.Label lblRefreshInterval = null!;
    private AntdUI.InputNumber nudRefreshInterval = null!;
    private AntdUI.Switch swStopRefresh = null!;
    private AntdUI.Label lblStopRefresh = null!;
    private AntdUI.Label lblSortField = null!;
    private AntdUI.Select cboSortField = null!;
    private AntdUI.Button btnSortAsc = null!;
    private bool _sortAscending = false; // false=默认(Id倒序或字段倒序)，true=正序
    private AntdUI.Input txtSearch = null!;
    private AntdUI.Button btnSearch = null!;
    private string _searchKeyword = string.Empty; // 当前生效的搜索关键词
    private bool _isSearchMode; // true=当前数据是搜索结果，停止定时刷新
}
