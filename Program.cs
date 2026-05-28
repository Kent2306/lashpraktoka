namespace ShoeStoreApp;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetDefaultFont(new Font("Times New Roman", 10F));
        Application.Run(new LoginForm());
    }    
}
