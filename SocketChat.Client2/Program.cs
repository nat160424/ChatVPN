using System;
using System.Windows.Forms;
using SocketChat.Common.Utils;

namespace SocketChat.Client2
{
    static class Program
    {
        /// <summary>
        /// The main entry point for Client 2
        /// </summary>
        [STAThread]
        static void Main()
        {
            try
            {
                Logger.Info("=== SocketChat Client2 Starting ===", "Program");
                
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new FormClient2());
                
                Logger.Info("=== SocketChat Client2 Exiting ===", "Program");
            }
            catch (Exception ex)
            {
                Logger.Error("Fatal error in client2 application", "Program", ex);
                MessageBox.Show($"Fatal error: {ex.Message}", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}



