using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HuaweiAppMarket;

/// <summary>
/// 渐变色按钮控件
/// </summary>
public class GradientButton : Button
{
    private readonly Color _colorStart;
    private readonly Color _colorEnd;
    private readonly Color _hoverColor;
    private bool _isHovered;

    public GradientButton(Color colorStart, Color colorEnd, Color hoverColor)
    {
        _colorStart = colorStart;
        _colorEnd   = colorEnd;
        _hoverColor = hoverColor;

        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _isHovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _isHovered = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(0, 0, Width, Height);
        int radius = 8;

        using var path = GetRoundedPath(rect, radius);

        if (_isHovered || !Enabled)
        {
            using var brush = new SolidBrush(_isHovered ? _hoverColor : Color.FromArgb(60, 60, 90));
            g.FillPath(brush, path);
        }
        else
        {
            using var brush = new LinearGradientBrush(rect, _colorStart, _colorEnd, LinearGradientMode.Horizontal);
            g.FillPath(brush, path);
        }

        // 文字
        var textColor = Enabled ? ForeColor : Color.FromArgb(120, 120, 150);
        TextRenderer.DrawText(g, Text, Font, rect, textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private static GraphicsPath GetRoundedPath(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        int d = radius * 2;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
