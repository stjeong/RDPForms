using RDPForms.UI;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace RDPForms
{
    // Lists this process under DeskInfo's "Programs" while it runs, when DeskInfo is in the Start menu.
    // Nothing happens when DeskInfo is missing or fails to start; RDPForms runs as usual.
    internal static class DeskInfoRegistration
    {
        const string DeskInfo = "DeskInfo";
        static bool _added;

        static string ProcessId => Environment.ProcessId.ToString(CultureInfo.InvariantCulture);

        public static void Add()
        {
            if (StartMenu.HasShortcut(DeskInfo))
            {
                _added = Run("--add-program", "RDPForms", ProcessId);
            }
        }

        public static void Remove()
        {
            if (_added)
            {
                _added = false;
                Run("--del-program", ProcessId);
            }
        }

        // Starts DeskInfo without waiting for it.
        static bool Run(params string[] arguments)
        {
            string exe = StartMenu.FindOnPath(DeskInfo + ".exe");
            if (exe == null)
            {
                return false;
            }

            var startInfo = new ProcessStartInfo(exe) { CreateNoWindow = true };
            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            try
            {
                using (Process process = Process.Start(startInfo))
                {
                    return process != null;
                }
            }
            catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
            {
                Debug.WriteLine("DeskInfo could not be started: " + ex.Message);
                return false;
            }
        }
    }
}
