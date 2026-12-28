using System;
using System.Threading;
using System.Windows.Forms;
using ExchangeTroubleshooter.Core;
using ExchangeTroubleshooter.UI;

namespace ExchangeTroubleshooter
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                Log.Error("Unhandled UI exception", e.Exception);
                MessageBox.Show(NetworkDiag.Explain(e.Exception) + "\r\n\r\nDetails written to: " + Log.FilePath, "Unexpected error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                Log.Error("Fatal exception", e.ExceptionObject as Exception);
            };
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
