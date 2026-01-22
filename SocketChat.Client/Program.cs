using System;
using System.Windows.Forms;
using SocketChat.Common.Utils;

namespace SocketChat.Client
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            try
            {
                Logger.Info("=== SocketChat Client Starting ===", "Program");
                
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new FormClient());
                
                Logger.Info("=== SocketChat Client Exiting ===", "Program");
            }
            catch (Exception ex)
            {
                Logger.Error("Fatal error in client application", "Program", ex);
                MessageBox.Show($"Fatal error: {ex.Message}", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}



