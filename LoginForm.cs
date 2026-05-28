namespace ShoeStoreApp;

public sealed class AuthorizationForm : Form
{
    private readonly ShopDataCore _dataCore = new();
    private readonly TextBox _userNameField = new() { Width = 260 };
    private readonly TextBox _passwordField = new() { Width = 260, UseSystemPasswordChar = true };

    public AuthorizationForm()
    {
        Text = "OOO \"Твой Шаг\" - авторизация";
        Size = new Size(460, 360);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        Icon = LoadApplicationIcon();

        _dataCore.Initialize();

        var logoBox = new PictureBox
        {
            SizeMode = PictureBoxSizeMode.Zoom,
            Width = 120,
            Height = 70,
            ImageLocation = _dataCore.GetImportPath("Icon.png")
        };

        var headerLabel = new Label
        {
            Text = "OOO \"Твой Шаг\"",
            AutoSize = true,
            Font = Theme.TitleFont,
            ForeColor = Color.FromArgb(48, 18, 60)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(35),
            RowCount = 8,
            ColumnCount = 1
        };
        for (int i = 0; i < 8; i++)
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var submitButton = CreateStyledButton("Войти", 260, 38);
        submitButton.Click += (_, _) => AttemptLogin();

        var guestButton = CreateStyledButton("Войти как гость", 260, 36);
        guestButton.Click += (_, _) => OpenMainWindow(null);

        layout.Controls.Add(CenterControl(logoBox));
        layout.Controls.Add(CenterControl(headerLabel));
        layout.Controls.Add(Theme.ThemedLabel("Логин"));
        layout.Controls.Add(_userNameField);
        layout.Controls.Add(Theme.ThemedLabel("Пароль"));
        layout.Controls.Add(_passwordField);
        layout.Controls.Add(submitButton);
        layout.Controls.Add(guestButton);

        Controls.Add(layout);
        AcceptButton = submitButton;
    }

    private void AttemptLogin()
    {
        string enteredLogin = _userNameField.Text.Trim();
        string enteredPassword = _passwordField.Text;

        var authenticatedUser = _dataCore.ValidateUser(enteredLogin, enteredPassword);

        if (authenticatedUser == null)
        {
            DisplayAccessDeniedMessage();
            return;
        }

        LaunchMainInterface(authenticatedUser);
    }

    private void DisplayAccessDeniedMessage()
    {
        MessageBox.Show("Неверный логин или пароль.", "Ошибка доступа", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void LaunchMainInterface(AppUser user)
    {
        OpenMainWindow(user);
    }

    private void OpenMainWindow(AppUser? currentUser)
    {
        Hide();
        using var mainWindow = new MainForm(_dataCore, currentUser);
        mainWindow.ShowDialog(this);
        Show();
        _userNameField.Clear();
        _passwordField.Clear();
    }

    private static Control CenterControl(Control control)
        => new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Controls = { control } };

    private static Button CreateStyledButton(string caption, int width, int height)
        => Theme.AccentButton(caption, width, height);

    private static Icon? LoadApplicationIcon()
    {
        string iconPath = Path.Combine(AppContext.BaseDirectory, "import", "Icon.ico");
        try
        {
            return File.Exists(iconPath) ? new Icon(iconPath) : null;
        }
        catch
        {
            return null;
        }
    }
}