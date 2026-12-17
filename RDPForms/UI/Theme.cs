using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RDPForms.UI
{
    // Fills in what WinForms' dark mode (Application.SetColorMode) leaves light, and switches open windows at run time.
    internal static class Theme
    {
        public static bool IsDark => Application.IsDarkModeEnabled;

        public static void SetColorMode(bool dark)
        {
            Application.SetColorMode(dark ? SystemColorMode.Dark : SystemColorMode.Classic);
        }

        // Call after creating a window's controls and after changing the color mode.
        public static void Apply(Control root)
        {
            switch (root)
            {
                case TreeView tree:
                    tree.BackColor = IsDark ? ToRgb(SystemColors.Window) : Color.Empty;
                    tree.ForeColor = IsDark ? ToRgb(SystemColors.WindowText) : Color.Empty;
                    break;
                case TextBoxBase text:
                    Color back = text.ReadOnly ? SystemColors.Control : SystemColors.Window;
                    text.BackColor = IsDark ? ToRgb(back) : back;
                    break;
                case LinkLabel link:
                    link.LinkColor = LinkColor;
                    break;
                case TabPage page:
                    page.BackColor = IsDark ? ToRgb(SystemColors.Control) : Color.Empty;
                    page.UseVisualStyleBackColor = !IsDark;
                    break;
            }

            foreach (Control child in root.Controls)
            {
                // The RDP control paints itself.
                if (!(child is AxHost))
                {
                    Apply(child);
                }
            }
        }

        // Empty: LinkLabel's own default.
        public static Color LinkColor => IsDark ? Color.LightSkyBlue : Color.Empty;

        // Window handles are kept: recreating them, the usual way to restyle a window, would destroy the RDP controls
        // inside and drop the open connections.
        public static void Switch(Form form, bool dark)
        {
            SetColorMode(dark);
            Apply(form);
            SetWindowThemes(form);

            int immersive = IsDark ? 1 : 0;
            DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref immersive, sizeof(int));
            form.Invalidate(true);
        }

        static void SetWindowThemes(Control root)
        {
            if (root is AxHost)
            {
                return;
            }

            if (root.IsHandleCreated && (root is TreeView || root is TabControl))
            {
                SetWindowTheme(root.Handle, IsDark ? "DarkMode_Explorer" : null, null);
            }

            foreach (Control child in root.Controls)
            {
                SetWindowThemes(child);
            }
        }

        // With a system color as BackColor, dark mode still fills empty areas with Windows' own (light) brush.
        static Color ToRgb(Color systemColor)
        {
            return Color.FromArgb(systemColor.ToArgb());
        }

        const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hWnd, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr hWnd, string subAppName, string subIdList);
    }
}
