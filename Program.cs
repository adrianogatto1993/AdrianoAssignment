using System;
using System.Text;
using System.Windows.Forms;

namespace UwvMapApp
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            // Helps reading older CSV/Excel encodings on Windows.
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
    }
}
