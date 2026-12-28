using System;
using System.Threading;
using System.Windows.Forms;

namespace OutlookConnectionSimulator
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
            {
                MessageBox.Show("An unexpected error occurred in Outlook Connection Simulator:\r\n\r\n" + e.Exception.Message +
                    "\r\n\r\n" + e.Exception.StackTrace, "Application Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new OutlookSimForm());
        }
    }
}
