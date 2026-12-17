using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RDPForms.UI
{
    // Paints the tab strip and border itself in the dark theme, where the Windows control draws them light.
    public class ThemedTabControl : TabControl
    {
        const int WM_PAINT = 0x000F;
        const int WM_ERASEBKGND = 0x0014;
        const int WM_PRINTCLIENT = 0x0318;

        protected override void WndProc(ref Message m)
        {
            if (Theme.IsDark)
            {
                switch (m.Msg)
                {
                    case WM_ERASEBKGND:
                        m.Result = 1;
                        return;
                    case WM_PRINTCLIENT:
                        using (Graphics g = Graphics.FromHdc(m.WParam))
                        {
                            PaintDark(g);
                        }
                        return;
                    case WM_PAINT:
                        IntPtr hdc = BeginPaint(Handle, out PAINTSTRUCT ps);
                        try
                        {
                            if (hdc != IntPtr.Zero && ClientSize.Width > 0 && ClientSize.Height > 0)
                            {
                                using (BufferedGraphics buffer = BufferedGraphicsManager.Current.Allocate(hdc, ClientRectangle))
                                {
                                    PaintDark(buffer.Graphics);
                                    buffer.Render(hdc);
                                }
                            }
                        }
                        finally
                        {
                            EndPaint(Handle, ref ps);
                        }
                        return;
                }
            }

            base.WndProc(ref m);
        }

        void PaintDark(Graphics g)
        {
            g.Clear(SystemColors.Control);
            if (TabCount == 0)
            {
                return;
            }

            using (var border = new Pen(SystemColors.ControlDark))
            using (var selectedBack = new SolidBrush(SystemColors.ControlLight))
            {
                int top = GetTabRect(Math.Max(SelectedIndex, 0)).Bottom;
                g.DrawRectangle(border, 0, top, Width - 1, Height - top - 1);
                for (int i = 0; i < TabCount; i++)
                {
                    Rectangle tab = GetTabRect(i);
                    if (!tab.IntersectsWith(ClientRectangle))
                    {
                        continue;
                    }

                    bool selected = i == SelectedIndex;
                    if (selected)
                    {
                        g.FillRectangle(selectedBack, tab);
                    }
                    g.DrawRectangle(border, tab.X, tab.Y, tab.Width - 1, tab.Height);
                    TextRenderer.DrawText(g, TabPages[i].Text, Font, tab,
                        selected ? SystemColors.ControlText : SystemColors.GrayText,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                    if (selected && Focused && ShowFocusCues)
                    {
                        ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(tab, -2, -2));
                    }
                }
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PAINTSTRUCT
        {
            public IntPtr hdc;
            public int fErase;
            public int left, top, right, bottom;
            public int fRestore, fIncUpdate;
            public long reserved0, reserved1, reserved2, reserved3;
        }

        [DllImport("user32.dll")]
        static extern IntPtr BeginPaint(IntPtr hWnd, out PAINTSTRUCT ps);

        [DllImport("user32.dll")]
        static extern bool EndPaint(IntPtr hWnd, ref PAINTSTRUCT ps);
    }
}
