using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace RDPForms
{
    // Lists this process under DeskInfo's "Programs" while it runs, by sending WM_COPYDATA to the DeskInfo window.
    // That window is learned from DeskInfo's SetCurrentTheme message (its lParam); nothing happens before one arrives.
    internal static class DeskInfoRegistration
    {
        const int WM_COPYDATA = 0x004A;
        // DeskInfo's MainForm.CMD_ADD_PROGRAM and CMD_DEL_PROGRAM (COPYDATASTRUCT.dwData).
        const int CMD_ADD_PROGRAM = 1;
        const int CMD_DEL_PROGRAM = 2;
        const uint SMTO_ABORTIFHUNG = 0x0002;
        const uint SendTimeoutMilliseconds = 2000;

        // The DeskInfo window this process is registered with, or Zero.
        static IntPtr _registeredWindow;

        static string ProcessId => Environment.ProcessId.ToString(CultureInfo.InvariantCulture);

        // Registers with a DeskInfo window not registered with yet (DeskInfo was started again, for one).
        public static void Register(IntPtr deskInfoWindow)
        {
            if (deskInfoWindow == _registeredWindow || !IsDeskInfoWindow(deskInfoWindow))
            {
                return;
            }

            if (Send(deskInfoWindow, CMD_ADD_PROGRAM, "{\"name\":\"RDPForms\",\"pid\":" + ProcessId + "}"))
            {
                _registeredWindow = deskInfoWindow;
            }
        }

        public static void Remove()
        {
            IntPtr window = _registeredWindow;
            _registeredWindow = IntPtr.Zero;
            if (window != IntPtr.Zero && IsWindow(window))
            {
                Send(window, CMD_DEL_PROGRAM, "{\"pid\":" + ProcessId + "}");
            }
        }

        // Any program can broadcast the theme message, so only a window of a DeskInfo process gets the PID.
        static bool IsDeskInfoWindow(IntPtr window)
        {
            if (window == IntPtr.Zero || !IsWindow(window) || GetWindowThreadProcessId(window, out uint pid) == 0)
            {
                return false;
            }

            try
            {
                using (Process process = Process.GetProcessById((int)pid))
                {
                    return string.Equals(process.ProcessName, "DeskInfo", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception)
            {
                return false;
            }
        }

        // DeskInfo answers 1 when it did the command. A hung DeskInfo is given up on after the timeout.
        static bool Send(IntPtr window, int command, string json)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            IntPtr buffer = Marshal.AllocHGlobal(bytes.Length);
            try
            {
                Marshal.Copy(bytes, 0, buffer, bytes.Length);
                var data = new COPYDATASTRUCT { dwData = (IntPtr)command, cbData = bytes.Length, lpData = buffer };
                IntPtr sent = SendMessageTimeout(window, WM_COPYDATA, IntPtr.Zero, ref data,
                    SMTO_ABORTIFHUNG, SendTimeoutMilliseconds, out IntPtr result);
                if (sent == IntPtr.Zero || result != (IntPtr)1)
                {
                    Debug.WriteLine($"DeskInfo refused or did not answer command {command}.");
                    return false;
                }

                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct COPYDATASTRUCT
        {
            public IntPtr dwData;
            public int cbData;
            public IntPtr lpData;
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern IntPtr SendMessageTimeout(IntPtr hWnd, int msg, IntPtr wParam, ref COPYDATASTRUCT lParam,
            uint flags, uint timeout, out IntPtr result);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    }
}
