namespace HuaweiAppMarket;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components    = new System.ComponentModel.Container();
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
        Name          = "MainForm";
        Text          = "华为应用市场查询工具";
    }
}
