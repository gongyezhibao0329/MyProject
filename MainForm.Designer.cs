using System.Drawing;
using System.Windows.Forms;

namespace MyProject;

partial class MainForm
{
    private System.ComponentModel.IContainer? components = null; // 设计器容器，用于释放设计器管理的组件

    private Button btnRun = null!; // 主运行按钮：默认“启动”红色，点击后切换“运行中”绿色

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        btnRun = new Button();
        rtbLog = new RichTextBox();
        dgvData = new DataGridView();
        ((System.ComponentModel.ISupportInitialize)dgvData).BeginInit();
        SuspendLayout();
        // 
        // btnRun
        // 
        btnRun.BackColor = Color.Red;
        btnRun.FlatAppearance.BorderSize = 0;
        btnRun.FlatStyle = FlatStyle.Flat;
        btnRun.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        btnRun.ForeColor = Color.White;
        btnRun.Location = new Point(13, 963);
        btnRun.Margin = new Padding(4);
        btnRun.Name = "btnRun";
        btnRun.Size = new Size(89, 57);
        btnRun.TabIndex = 0;
        btnRun.Text = "启动";
        btnRun.UseVisualStyleBackColor = false;
        btnRun.Click += BtnRun_Click;
        // 
        // rtbLog
        // 
        rtbLog.BackColor = Color.FromArgb(30, 30, 30);
        rtbLog.BorderStyle = BorderStyle.FixedSingle;
        rtbLog.DetectUrls = false;
        rtbLog.Font = new Font("Consolas", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
        rtbLog.ForeColor = Color.Gainsboro;
        rtbLog.Location = new Point(126, 804);
        rtbLog.Name = "rtbLog";
        rtbLog.ReadOnly = true;
        rtbLog.ScrollBars = RichTextBoxScrollBars.Vertical;
        rtbLog.Size = new Size(1508, 217);
        rtbLog.TabIndex = 1;
        rtbLog.Text = "";
        // 
        // dgvData
        // 
        dgvData.AllowUserToAddRows = false;
        dgvData.AllowUserToDeleteRows = false;
        dgvData.BackgroundColor = Color.NavajoWhite;
        dgvData.ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithoutHeaderText;
        dgvData.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        dgvData.Location = new Point(126, 91);
        dgvData.Name = "dgvData";
        dgvData.ReadOnly = true;
        dgvData.RowHeadersVisible = false;
        dgvData.RowHeadersWidth = 51;
        dgvData.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvData.Size = new Size(1764, 707);
        dgvData.TabIndex = 2;
        // 
        // MainForm
        // 
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(1902, 1033);
        Controls.Add(btnRun);
        Controls.Add(rtbLog);
        Controls.Add(dgvData);
        Margin = new Padding(4);
        MinimumSize = new Size(1000, 700);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "注液机追溯系统";
        ((System.ComponentModel.ISupportInitialize)dgvData).EndInit();
        ResumeLayout(false);
    }

    private RichTextBox rtbLog;
    private DataGridView dgvData;
}