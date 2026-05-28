namespace ShoeStoreApp;

public sealed class LoginForm : Form
{
    private readonly DataStore _store = new();
    private readonly TextBox _loginBox = new() { Width = 260 };
    private readonly TextBox _passwordBox = new() { Width = 260, UseSystemPasswordChar = true };

    public LoginForm()
    {
        Text = "OOO \"Твой Шаг\" - вход";
        Width = 460;
        Height = 360;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        Icon = LoadAppIcon();

        _store.Load();

        var logo = new PictureBox
        {
            SizeMode = PictureBoxSizeMode.Zoom,
            Width = 120,
            Height = 70,
            ImageLocation = _store.ImportFile("Icon.png")
        };

        var title = new Label
        {
            Text = "OOO \"Твой Шаг\"",
            AutoSize = true,
            Font = Theme.TitleFont,
            ForeColor = Color.FromArgb(48, 18, 60)
        };

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(35),
            RowCount = 8,
            ColumnCount = 1
        };
        panel.RowStyles.Clear();
        for (var i = 0; i < 8; i++) panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var loginButton = Theme.AccentButton("Войти", 260, 38);
        loginButton.Click += (_, _) => Login();

        var guestButton = Theme.AccentButton("Войти как гость", 260, 36);
        guestButton.Click += (_, _) => OpenMain(null);

        panel.Controls.Add(Center(logo));
        panel.Controls.Add(Center(title));
        panel.Controls.Add(Theme.ThemedLabel("Логин"));
        panel.Controls.Add(_loginBox);
        panel.Controls.Add(Theme.ThemedLabel("Пароль"));
        panel.Controls.Add(_passwordBox);
        panel.Controls.Add(loginButton);
        panel.Controls.Add(guestButton);
        Controls.Add(panel);

        AcceptButton = loginButton;
    }

    private void Login()
    {
        string login = _loginBox.Text.Trim();
        string password = _passwordBox.Text;

        var authorizedUser = _store.Authenticate(login, password);

        bool isLoginFailed = authorizedUser == null;
        if (isLoginFailed)
        {
            ShowInvalidCredentialsMessage();
            return;
        }

        LaunchMainWindow(authorizedUser);
    }

    private void ShowInvalidCredentialsMessage()
    {
        MessageBox.Show("Неверный логин или пароль.", "Ошибка входа", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void LaunchMainWindow(User user)
    {
        OpenMain(user);
    }

    private void OpenMain(AppUser? user)
    {
        Hide();
        using var form = new MainForm(_store, user);
        form.ShowDialog(this);
        Show();
        _loginBox.Clear();
        _passwordBox.Clear();
    }

    private static Control Center(Control control) => new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Controls = { control } };

    private static Button AccentButton(string text) => Theme.AccentButton(text, 260, 38);

    private static Icon? LoadAppIcon()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "import", "Icon.ico");
        try
        {
            return File.Exists(path) ? new Icon(path) : null;
        }
        catch
        {
            return null;
        }
    }
}
