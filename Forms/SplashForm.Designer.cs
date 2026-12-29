using System.Drawing;
using System.Windows.Forms;

namespace MyProject.UI.Forms;

partial class SplashForm
{
    private System.ComponentModel.IContainer? components = null;
    private Label lblMessage = null!;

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
        lblMessage = new Label();
        SuspendLayout();

        lblMessage.Dock = DockStyle.Fill;
        lblMessage.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Regular, GraphicsUnit.Point);
        lblMessage.Location = new Point(0, 0);
        lblMessage.Name = "lblMessage";
        lblMessage.Size = new Size(360, 120);
        lblMessage.TabIndex = 0;
        lblMessage.Text = "系统打开中，请稍后......";
        lblMessage.TextAlign = ContentAlignment.MiddleCenter;

        AutoScaleDimensions = new SizeF(7F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(360, 120);
        Controls.Add(lblMessage);
        FormBorderStyle = FormBorderStyle.None;
        Name = "SplashForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "启动中";
        TopMost = true;

        ResumeLayout(false);
    }
}