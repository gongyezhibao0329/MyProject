
using System.Drawing;
using System.Windows.Forms;

namespace MyProject.UI.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer? components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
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
        btnRun.Location = new Point(0, 0);
        btnRun.Name = "btnRun";
        btnRun.Radius = 5;
        btnRun.Size = new Size(94, 56);
        btnRun.TabIndex = 0;
        btnRun.Text = "启动";
        //btnRun.Click += BtnRun_Click;
        // 
        // rtbLog
        // 
        rtbLog.AutoScroll = true;
        rtbLog.BackColor = Color.FromArgb(30, 30, 30);
        rtbLog.BorderColor = Color.Gray;
        rtbLog.ForeColor = Color.Gainsboro;
        rtbLog.Location = new Point(0, 0);
        rtbLog.Multiline = true;
        rtbLog.Name = "rtbLog";
        rtbLog.ReadOnly = true;
        rtbLog.Size = new Size(0, 0);
        rtbLog.TabIndex = 1;
        // 
        // dgvData
        // 
        dgvData.Location = new Point(0, 0);
        dgvData.Name = "dgvData";
        dgvData.Size = new Size(0, 0);
        dgvData.TabIndex = 2;
        //
        //  btnRefresh
        //
        btnRefresh = new AntdUI.Button();
        btnRefresh.Name = "btnRefresh";
        btnRefresh.Text = "刷新数据";
        btnRefresh.Type = AntdUI.TTypeMini.Primary;
        
        btnRefresh.Size = new Size(94, 52);
        btnRefresh.Radius = 5;
        //btnRefresh.Click += BtnRefresh_Click;
        // 
        // MainForm
        // 
        AutoScaleDimensions = new SizeF(120F, 120F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1200, 700);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "注液机追溯系统";
        ResumeLayout(false);
    }

    
}
