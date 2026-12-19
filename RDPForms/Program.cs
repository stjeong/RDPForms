using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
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

            // PerMonitorV2, visual styles and text rendering, as set in RDPForms.csproj
            ApplicationConfiguration.Initialize();
            UI.Theme.SetColorMode(LoadDarkTheme());
            DeskInfoRegistration.Add();
            try
            {
                Application.Run(new MainForm());
            }
            finally
            {
                DeskInfoRegistration.Remove();
            }

            // An update closed the app: start the new version (or installer) after this process has fully exited.
            if (Update.UpdateService.HasPendingLaunch)
            {
                Update.UpdateService.ExitAndLaunchPending();
            }
        }

        // The theme is needed before the first window, so before MainForm loads its settings.
        static bool LoadDarkTheme()
        {
            try
            {
                Properties.Settings.Default.EnsureUpgraded();
                return Properties.Settings.Default.IsDarkThemeSelected;
            }
            catch (ConfigurationErrorsException ex)
            {
                Debug.WriteLine("Theme setting could not be read: " + ex.Message);
                return false;
            }
        }
    }
}
