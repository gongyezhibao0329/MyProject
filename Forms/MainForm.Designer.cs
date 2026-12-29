using System.Drawing;
using System.Windows.Forms;

namespace MyProject.UI.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer? components = null; // 设计器容器，用于释放设计器管理的组件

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
        btnRun = new AntdUI.Button();
        rtbLog = new AntdUI.Input();
        dgvData = new AntdUI.Table();
        SuspendLayout();
        // 
        // btnRun
        // 
        btnRun.BackColor = Color.Red;
        btnRun.Location = new Point(12, 965);
        btnRun.Name = "btnRun";
        btnRun.Radius = 5;
        btnRun.Size = new Size(94, 56);
        btnRun.TabIndex = 3;
        btnRun.Text = "button1";
        btnRun.Click += BtnRun_Click;
        // 
        // rtbLog
        // 
        rtbLog.AutoScroll = true;
        rtbLog.BackColor = Color.FromArgb(30, 30, 30);
        rtbLog.BorderColor = Color.Gray;
        rtbLog.ForeColor = Color.Gainsboro;
        rtbLog.Location = new Point(126, 804);
        rtbLog.Multiline = true;
        rtbLog.Name = "rtbLog";
        rtbLog.ReadOnly = true;
        rtbLog.Size = new Size(1462, 217);
        rtbLog.TabIndex = 4;
        rtbLog.Text = "input1";
        // 
        // dgvData
        // 
        dgvData.Location = new Point(126, 99);
        dgvData.Name = "dgvData";
        dgvData.Size = new Size(1764, 689);
        dgvData.TabIndex = 5;
        // 
        // MainForm
        // 
        //AutoScaleDimensions = new SizeF(9F, 20F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1902, 1033);
        Controls.Add(dgvData);
        Controls.Add(rtbLog);
        Controls.Add(btnRun);
        Margin = new Padding(4);
        MinimumSize = new Size(1000, 700);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "注液机追溯系统";
        ResumeLayout(false);
    }
    private AntdUI.Button btnRun;
    private AntdUI.Input rtbLog;
    private AntdUI.Table dgvData;
}