using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RDPForms
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            Update.UpdateService.CompleteZipUpdate(args);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());

            // An update closed the app: start the new version (or installer) after this process has fully exited.
            if (Update.UpdateService.HasPendingLaunch)
            {
                Update.UpdateService.ExitAndLaunchPending();
            }
        }
    }
}
