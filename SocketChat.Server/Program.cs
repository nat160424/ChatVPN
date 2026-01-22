using System;
using System.Windows.Forms;
using SocketChat.Common.Utils;

namespace SocketChat.Server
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
                Logger.Info("=== SocketChat Server Starting ===", "Program");
                
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new FormServer());
                
                Logger.Info("=== SocketChat Server Exiting ===", "Program");
            }
            catch (Exception ex)
            {
                Logger.Error("Fatal error in server application", "Program", ex);
                MessageBox.Show($"Fatal error: {ex.Message}", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}



