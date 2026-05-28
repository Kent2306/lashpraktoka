using System;
using System.Windows.Forms;

namespace ShoeStoreApp
{
    internal static class EntryPoint
    {
        [STAThread]
        private static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.SetDefaultFont(new Font("Segoe UI", 9.75F));
            Application.Run(new AuthorizationForm());
        }
    }
}