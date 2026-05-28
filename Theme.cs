using System.Drawing;
using System.Windows.Forms;

namespace ShoeStoreApp;

public static class UIStyle
{
    // Цветовая палитра
    public static Color LightBg => Color.FromArgb(247, 244, 250);
    public static Color DarkHeader => Color.FromArgb(88, 24, 69);
    public static Color PrimaryAccent => Color.FromArgb(120, 72, 170);
    public static Color SecondaryAccent => Color.FromArgb(160, 80, 180);
    public static Color DarkText => Color.FromArgb(48, 18, 60);

    // Шрифты
    public static Font HeadingFont => new Font("Segoe UI", 20F, FontStyle.Bold);
    public static Font BodyFont => new Font("Segoe UI", 10F, FontStyle.Regular);

    // Стилизованные элементы управления
    public static Button CreatePrimaryButton(string caption, int width = 145, int height = 34)
    {
        return new Button
        {
            Text = caption,
            Height = height,
            Width = width,
            BackColor = PrimaryAccent,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            Font = BodyFont
        };
    }

    public static Button CreateSecondaryButton(string caption, int width = 145, int height = 34)
    {
        return new Button
        {
            Text = caption,
            Height = height,
            Width = width,
            BackColor = SecondaryAccent,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            Font = BodyFont
        };
    }

    public static TextBox CreateInputField(string defaultValue = "", int customWidth = 0, bool isPassword = false)
    {
        var box = new TextBox
        {
            Text = defaultValue,
            Dock = DockStyle.Fill,
            Font = BodyFont,
            BackColor = Color.White,
            ForeColor = DarkText,
            UseSystemPasswordChar = isPassword
        };
        if (customWidth > 0) box.Width = customWidth;
        return box;
    }

    public static Label CreateCaptionLabel(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Margin = new Padding(0, 8, 8, 8),
            Font = BodyFont,
            ForeColor = DarkText
        };
    }
}