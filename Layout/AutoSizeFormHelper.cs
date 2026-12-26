using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MyProject.Layout;

/// <summary>
/// 窗体整体缩放辅助类。
/// 记录窗体设计时的 ClientSize 和每个控件的初始 Bounds/字体，
/// 在窗体 Resize 时按当前 ClientSize 与设计 ClientSize 的比例重算所有控件。
/// 使用前提：窗体 AutoScaleMode = None，控件 Dock = None、Anchor = Top,Left。
/// </summary>
public sealed class AutoSizeFormHelper : IDisposable
{
    /// <summary>
    /// 单个控件的设计基准：相对父容器的矩形和字体信息。
    /// </summary>
    private sealed class ControlSnapshot
    {
        public Rectangle Bounds;          // 设计时相对父容器的 Left/Top/Width/Height
        public FontFamily FontFamily = null!; // 设计时字体族
        public float FontSize;            // 设计时字号
        public FontStyle FontStyle;       // 设计时字体样式
        public bool HasFont;              // 是否记录到有效字体
    }

    private readonly Form _form; // 要缩放的窗体
    private readonly Size _designClientSize; // 窗体设计时的客户区尺寸，作为缩放基准
    private readonly bool _scaleFonts; // 是否同时缩放字体
    private readonly Dictionary<Control, ControlSnapshot> _snapshots = new(); // 控件 -> 设计基准
    private readonly Dictionary<DataGridViewColumn, float> _columnBaseWidths = new(); // DataGridView 列 -> 设计列宽
    private readonly Dictionary<DataGridView, float> _gridBaseRowHeight = new(); // DataGridView -> 设计行高
    private readonly Dictionary<DataGridView, float> _gridBaseHeaderHeight = new(); // DataGridView -> 设计列头高
    private readonly Dictionary<Control, Font> _appliedFonts = new(); // Helper 创建的字体，关闭时释放，避免 GDI 泄漏
    private bool _isApplying; // 防止缩放过程中再次触发 Resize 造成递归
    private bool _resizePending; // 合并多次 Resize，避免最大化动画期间高频缩放
    private bool _disposed; // 是否已释放

    /// <summary>
    /// 挂载到指定窗体。必须在 InitializeComponent() 之后调用，保证控件已创建。
    /// </summary>
    public AutoSizeFormHelper(Form form, bool scaleFonts = true)
    {
        _form = form ?? throw new ArgumentNullException(nameof(form));
        _scaleFonts = scaleFonts;

        _form.AutoScaleMode = AutoScaleMode.None; // 关闭 WinForms 自带缩放，避免双重缩放
        _designClientSize = _form.ClientSize;     // 记录设计基准
        CaptureControls(_form);                   // 递归记录现有控件
        _form.Resize += Form_Resize;              // 窗体尺寸变化时触发缩放
    }

    /// <summary>
    /// 动态新增控件或 DataGridView 动态生成列后调用。
    /// 登记新元素，并按当前窗体比例立即刷新一次。
    /// </summary>
    public void Refresh()
    {
        if (_disposed || _form.IsDisposed)
        {
            return;
        }

        CaptureControls(_form);   // 补录新控件和新列
        ApplyCurrentScale();      // 按当前比例应用
    }

    private void Form_Resize(object? sender, EventArgs e)
    {
        if (_disposed || _form.IsDisposed)
        {
            return;
        }

        if (!_form.IsHandleCreated)
        {
            ApplyCurrentScale(); // 句柄未创建时直接应用，避免 BeginInvoke 异常
            return;
        }

        if (_resizePending)
        {
            return; // 已经排队一次，合并后续 Resize
        }

        _resizePending = true;
        _form.BeginInvoke(new Action(() =>
        {
            _resizePending = false;
            if (_disposed || _form.IsDisposed)
            {
                return;
            }

            ApplyCurrentScale();
        }));
    }

    private void ApplyCurrentScale()
    {
        if (_isApplying || _disposed || _form.IsDisposed)
        {
            return;
        }

        if (_designClientSize.Width <= 0 || _designClientSize.Height <= 0)
        {
            return;
        }

        float sx = (float)_form.ClientSize.Width / _designClientSize.Width;   // 宽度比例
        float sy = (float)_form.ClientSize.Height / _designClientSize.Height; // 高度比例

        if (sx <= 0 || sy <= 0)
        {
            return;
        }

        _isApplying = true;
        _form.SuspendLayout();

        try
        {
            ApplyToChildren(_form, sx, sy);
        }
        finally
        {
            _form.ResumeLayout(true);
            _isApplying = false;
        }
    }

    /// <summary>
    /// 递归记录控件设计基准。已有记录的控件不覆盖，只补录新控件。
    /// </summary>
    private void CaptureControls(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            if (!_snapshots.ContainsKey(child))
            {
                _snapshots[child] = new ControlSnapshot
                {
                    Bounds = child.Bounds,
                    FontFamily = child.Font.FontFamily,
                    FontSize = child.Font.Size,
                    FontStyle = child.Font.Style,
                    HasFont = true
                };
            }

            if (child is DataGridView dgv)
            {
                CaptureGridBase(dgv); // DataGridView 需要单独记录列宽和行高
            }

            if (!HasInternalChildrenToSkip(child) && child.Controls.Count > 0)
            {
                CaptureControls(child); // 容器继续递归，复合控件内部不进入
            }
        }
    }

    /// <summary>
    /// 记录 DataGridView 的设计基准：列宽、行高、列头高。
    /// </summary>
    private void CaptureGridBase(DataGridView dgv)
    {
        if (!_gridBaseRowHeight.ContainsKey(dgv))
        {
            float baseHeight = dgv.Rows.Count > 0 ? dgv.Rows[0].Height : dgv.RowTemplate.Height;
            _gridBaseRowHeight[dgv] = baseHeight;
        }

        if (!_gridBaseHeaderHeight.ContainsKey(dgv))
        {
            _gridBaseHeaderHeight[dgv] = dgv.ColumnHeadersHeight;
        }

        foreach (DataGridViewColumn column in dgv.Columns)
        {
            if (!_columnBaseWidths.ContainsKey(column))
            {
                _columnBaseWidths[column] = column.Width;
            }
        }
    }

    /// <summary>
    /// 按比例缩放某个容器下的所有控件。
    /// </summary>
    private void ApplyToChildren(Control parent, float sx, float sy)
    {
        foreach (Control child in parent.Controls)
        {
            if (!_snapshots.TryGetValue(child, out ControlSnapshot? snap))
            {
                // 未登记的动态控件先按当前值补录，避免后续越缩越乱
                snap = new ControlSnapshot
                {
                    Bounds = child.Bounds,
                    FontFamily = child.Font.FontFamily,
                    FontSize = child.Font.Size,
                    FontStyle = child.Font.Style,
                    HasFont = true
                };
                _snapshots[child] = snap;
            }

            child.Left = (int)Math.Round(snap.Bounds.Left * sx);
            child.Top = (int)Math.Round(snap.Bounds.Top * sy);
            child.Width = Math.Max(1, (int)Math.Round(snap.Bounds.Width * sx));
            child.Height = Math.Max(1, (int)Math.Round(snap.Bounds.Height * sy));

            if (_scaleFonts && snap.HasFont)
            {
                ApplyFont(child, snap, Math.Min(sx, sy)); // 字体按较小比例缩放，避免横向溢出
            }

            if (child is DataGridView dgv)
            {
                ApplyGridScale(dgv, sx, sy); // DataGridView 列宽/行高单独处理
            }

            if (!HasInternalChildrenToSkip(child) && child.Controls.Count > 0)
            {
                ApplyToChildren(child, sx, sy);
            }
        }
    }

    /// <summary>
    /// 缩放控件字体。按设计字号乘比例，限制在 6~48pt，并释放上一次由 Helper 创建的字体。
    /// </summary>
    private void ApplyFont(Control control, ControlSnapshot snap, float fontScale)
    {
        float newSize = Math.Clamp(snap.FontSize * fontScale, 6f, 48f);

        if (Math.Abs(control.Font.Size - newSize) < 0.05f)
        {
            return;
        }

        Font newFont = new Font(snap.FontFamily, newSize, snap.FontStyle);
        control.Font = newFont;

        if (_appliedFonts.TryGetValue(control, out Font? oldFont))
        {
            if (!ReferenceEquals(oldFont, newFont))
            {
                oldFont.Dispose(); // 只释放 Helper 自己创建的字体
            }
        }

        _appliedFonts[control] = newFont;
    }

    /// <summary>
    /// 缩放 DataGridView：列宽按 sx，行高和列头高按 sy。
    /// 关闭自动列宽/行高，避免和缩放逻辑冲突。
    /// </summary>
    private void ApplyGridScale(DataGridView dgv, float sx, float sy)
    {
        CaptureGridBase(dgv);

        dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        dgv.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;

        foreach (DataGridViewColumn column in dgv.Columns)
        {
            if (_columnBaseWidths.TryGetValue(column, out float baseWidth))
            {
                int newWidth = Math.Max(column.MinimumWidth, (int)Math.Round(baseWidth * sx));
                column.Width = newWidth;
            }
        }

        if (_gridBaseRowHeight.TryGetValue(dgv, out float baseRowHeight))
        {
            int newRowHeight = Math.Max(2, (int)Math.Round(baseRowHeight * sy));
            dgv.RowTemplate.Height = newRowHeight;

            foreach (DataGridViewRow row in dgv.Rows)
            {
                row.Height = newRowHeight;
            }
        }

        if (_gridBaseHeaderHeight.TryGetValue(dgv, out float baseHeaderHeight))
        {
            int newHeaderHeight = Math.Max(2, (int)Math.Round(baseHeaderHeight * sy));
            dgv.ColumnHeadersHeight = newHeaderHeight;
        }
    }

    /// <summary>
    /// 这些复合控件内部有系统子控件，不能递归缩放，否则会破坏内部结构。
    /// </summary>
    private static bool HasInternalChildrenToSkip(Control control)
    {
        return control is DataGridView
            or NumericUpDown
            or ComboBox
            or DateTimePicker
            or TextBoxBase
            or ListBox
            or CheckedListBox
            or ProgressBar
            or TrackBar;
    }

    /// <summary>
    /// 取消订阅并释放 Helper 创建的字体。
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _form.Resize -= Form_Resize;

        foreach (Font font in _appliedFonts.Values)
        {
            font.Dispose();
        }

        _appliedFonts.Clear();
    }
}