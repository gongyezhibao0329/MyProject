using System.Drawing;
using MyProject.Data;
using MyProject.Layout;
using MyProject.Logging;
using MyProject.Settings;

namespace MyProject;

public partial class MainForm : Form // 主窗体：管理主运行按钮、日志显示、cellinfo 数据加载、整体缩放和窗体状态恢复
{
    private const int MaxLogLines = 200;     // 日志框最多保留行数，超过删除最早的行
    private const int DefaultDataRows = 200; // 第一阶段固定显示最新 200 条，后续由顶部配置栏传入

    private bool _isRunning;      // 主运行按钮状态：false=停止，true=运行中
    private bool _isLoadingData;  // 防止数据加载重入，避免重复查询叠加
    private AutoSizeFormHelper? _autoSize; // 窗体整体缩放辅助，构造时挂载，关闭时释放

    public MainForm() // 构造函数：初始化控件、挂载缩放、恢复窗体状态、同步按钮、订阅日志、注册显示后加载数据
    {
        InitializeComponent();

        _autoSize = new AutoSizeFormHelper(this); // 先挂 Helper，以设计尺寸为缩放基准

        WindowState = AppSettings.Current.LastWindowState == FormWindowState.Maximized
            ? FormWindowState.Maximized
            : FormWindowState.Normal; // 再恢复上次窗体状态，触发 Resize 由 Helper 缩放

        UpdateRunButtonState();                  // 按钮初始显示与 _isRunning 对齐
        LogService.LogAppended += OnLogAppended; // 先订阅，保证后续日志都能刷到界面
        LogService.Info("主窗体已加载");          // 写一条启动日志，验证日志链路

        Shown += MainForm_Shown; // 窗体显示后再加载数据，保证 dgvData 已创建
    }

    protected override void OnFormClosing(FormClosingEventArgs e) // 窗体关闭前保存当前窗体状态
    {
        AppSettings.Current.LastWindowState = WindowState == FormWindowState.Maximized
            ? FormWindowState.Maximized
            : FormWindowState.Normal; // 只保存最大化或正常，最小化不保存
        AppSettings.Current.Save();   // 写 settings.json

        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e) // 窗体关闭后释放缩放辅助并取消日志订阅
    {
        _autoSize?.Dispose(); // 取消 Resize 订阅并释放 Helper 创建的字体
        _autoSize = null;

        LogService.LogAppended -= OnLogAppended; // 避免静态事件持有已释放控件
        base.OnFormClosed(e);
    }

    private async void MainForm_Shown(object? sender, EventArgs e) // 窗体首次显示后异步加载一次 cellinfo
    {
        await LoadCellInfoAsync(); // 第一阶段只加载一次，定时刷新下一阶段再加
    }

    /// <summary>
    /// 异步加载 cellinfo 数据并绑定到 dgvData。
    /// 成功写“数据表加载成功！”，失败写“数据表加载失败！！！”并保留上一次界面数据。
    /// </summary>
    private async Task LoadCellInfoAsync()
    {
        if (_isLoadingData)
        {
            return; // 上一次还没结束，跳过本次，避免重复查询
        }

        _isLoadingData = true; // 标记加载中

        try
        {
            CellInfoLoadResult result = await CellInfoRepository.LoadAsync(DefaultDataRows); // 后台查询，不阻塞 UI

            if (IsDisposed)
            {
                return; // 查询期间窗体已关闭，直接返回
            }

            BindCellInfo(result); // 绑定数据和表头注释
            LogService.Info("数据表加载成功！"); // 成功状态日志
        }
        catch (Exception ex)
        {
            LogService.Error("数据表加载失败！！！", ex); // 失败状态日志，异常详情进异常日志文件
        }
        finally
        {
            _isLoadingData = false; // 无论成功失败都释放加载标记
        }
    }

    /// <summary>
    /// 把 DataTable 绑定到 DataGridView，并用字段注释替换自动生成的表头文本。
    /// </summary>
    private void BindCellInfo(CellInfoLoadResult result)
    {
        dgvData.DataSource = null; // 先解绑，避免旧列残留
        dgvData.Columns.Clear();   // 清空自动生成的列

        dgvData.AutoGenerateColumns = true; // 根据 DataTable 列自动生成 DataGridView 列
        dgvData.DataSource = result.Data;   // 绑定数据，列会自动生成

        foreach (DataGridViewColumn column in dgvData.Columns) // 遍历自动生成的列，替换表头
        {
            if (result.ColumnComments.TryGetValue(column.Name, out string? header)
                && !string.IsNullOrWhiteSpace(header))
            {
                column.HeaderText = header; // 有注释用注释，例如 Id -> 序号
            }
            else
            {
                column.HeaderText = column.Name; // 无注释回退字段名
            }
            if (column.ValueType == typeof(DateTime) || column.ValueType == typeof(DateTime?))
            {
                column.DefaultCellStyle.Format = "yyyy-MM-dd HH:mm:ss"; // 显式补秒，避免默认短格式省略秒
            }
        }

        _autoSize?.Refresh(); // 数据绑定后动态列已生成，登记列宽并按当前比例刷新
    }

    private void BtnRun_Click(object? sender, EventArgs e) // 主运行按钮点击：停止/运行切换
    {
        _isRunning = !_isRunning;
        UpdateRunButtonState();
        LogService.Info($"主运行状态切换: {(_isRunning ? "运行中" : "启动")}"); // 记录状态切换日志
    }

    private void UpdateRunButtonState() // 统一刷新按钮文本和颜色
    {
        if (_isRunning)
        {
            btnRun.Text = "运行中";
            btnRun.BackColor = Color.Green;
        }
        else
        {
            btnRun.Text = "启动";
            btnRun.BackColor = Color.Red;
        }
    }

    private void OnLogAppended(LogEntry entry) // 日志事件处理器：可能来自后台线程，先切换到 UI 线程
    {
        if (rtbLog.InvokeRequired)
        {
            rtbLog.BeginInvoke(new Action<LogEntry>(AppendEntryToUi), entry);
            return;
        }

        AppendEntryToUi(entry);
    }

    private void AppendEntryToUi(LogEntry entry) // 在 UI 线程把一条日志追加到 RichTextBox
    {
        rtbLog.SelectionStart = rtbLog.TextLength; // 光标移到末尾
        rtbLog.SelectionLength = 0;                // 不选中任何内容
        rtbLog.SelectionColor = entry.DisplayColor; // 设置本次追加文本的颜色
        rtbLog.AppendText(entry.DisplayLine + Environment.NewLine); // 追加显示行
        rtbLog.SelectionColor = rtbLog.ForeColor;   // 恢复默认颜色，避免影响后续操作

        TrimLogLines();   // 超过最大行数时裁剪最早的行
        ScrollLogToEnd(); // 滚动到底部，显示最新日志
    }

    private void TrimLogLines() // 按行数裁剪日志，保留最新 MaxLogLines 行
    {
        int excess = rtbLog.Lines.Length - MaxLogLines;
        if (excess <= 0)
        {
            return;
        }

        int cutIndex = rtbLog.GetFirstCharIndexFromLine(excess); // 第 excess 行的行首字符索引
        if (cutIndex <= 0)
        {
            return;
        }

        rtbLog.Select(0, cutIndex);            // 选中从开头到 cutIndex 的旧日志
        rtbLog.SelectedText = string.Empty;    // 删除选中内容
    }

    private void ScrollLogToEnd() // 滚动到末尾，保证最新日志可见
    {
        rtbLog.SelectionStart = rtbLog.TextLength;
        rtbLog.SelectionLength = 0;
        rtbLog.ScrollToCaret();
    }
}