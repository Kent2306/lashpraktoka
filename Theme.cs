using System.Drawing;
using System.Windows.Forms;

namespace ShoeStoreApp;

public static class Theme
{
    public static Color Background => Color.FromArgb(247, 244, 250);
    public static Color Header => Color.FromArgb(88, 24, 69);
    public static Color Accent => Color.FromArgb(120, 72, 170);
    public static Color AccentAlt => Color.FromArgb(160, 80, 180);
    public static Color Text => Color.FromArgb(48, 18, 60);

    public static Font TitleFont => new Font("Segoe UI", 20F, FontStyle.Bold);
    public static Font RegularFont => new Font("Segoe UI", 10F, FontStyle.Regular);

    public static Button AccentButton(string text, int width = 145, int height = 34)
    {
        return new Button
        {
            Text = text,
            Height = height,
            Width = width,
            BackColor = Accent,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            Font = RegularFont
        };
    }

    public static Button SecondaryButton(string text, int width = 145, int height = 34)
    {
        return new Button
        {
            Text = text,
            Height = height,
            Width = width,
            BackColor = AccentAlt,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            Font = RegularFont
        };
    }

    public static TextBox ThemedTextBox(string text = "", int width = 0, bool password = false)
    {
        var tb = new TextBox { Text = text, Dock = DockStyle.Fill };
        if (width > 0) tb.Width = width;
        tb.Font = RegularFont;
        tb.BackColor = Color.White;
        tb.ForeColor = Text;
        tb.UseSystemPasswordChar = password;
        return tb;
    }

    public static Label ThemedLabel(string text)
    {
        return new Label { Text = text, AutoSize = true, Margin = new Padding(0, 8, 8, 8), Font = RegularFont, ForeColor = Text };
    }
}
