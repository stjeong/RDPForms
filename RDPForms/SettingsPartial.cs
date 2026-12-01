using System;
using System.Configuration;
using System.Drawing;
using System.Windows.Forms;

namespace RDPForms.Properties
{
    partial class Settings
    {
        private static readonly Size MinimumWindowSize = new Size(600, 400);
        internal static readonly uint[] DesktopScaleOptions = { 0, 100, 125, 150, 175, 200, 250, 300, 400, 500 };

        [UserScopedSetting]
        [DefaultSettingValue("0")]
        public uint DesktopScaleFactor
        {
            get { return (uint)this[nameof(DesktopScaleFactor)]; }
            set { this[nameof(DesktopScaleFactor)] = value; }
        }

        [UserScopedSetting]
        [DefaultSettingValue("False")]
        public bool WindowMaximized
        {
            get { return (bool)this[nameof(WindowMaximized)]; }
            set { this[nameof(WindowMaximized)] = value; }
        }

        [UserScopedSetting]
        [DefaultSettingValue("True")]
        [NoSettingsVersionUpgrade]
        public bool UpgradeRequired
        {
            get { return (bool)this[nameof(UpgradeRequired)]; }
            set { this[nameof(UpgradeRequired)] = value; }
        }

        public void LoadPosition(MainForm mainForm)
        {
            if (UpgradeRequired)
            {
                Upgrade();
                UpgradeRequired = false;
                Save();
            }

            Rectangle bounds = new Rectangle(XPos, YPos,
                Math.Max(MinimumWindowSize.Width, XWidth),
                Math.Max(MinimumWindowSize.Height, YHeight));
            Rectangle workArea = Screen.FromPoint(bounds.Location).WorkingArea;
            if (!workArea.Contains(bounds.Location))
            {
                bounds.X = Math.Max(workArea.Left, Math.Min(bounds.X, workArea.Right - bounds.Width));
                bounds.Y = Math.Max(workArea.Top, Math.Min(bounds.Y, workArea.Bottom - bounds.Height));
            }

            mainForm.MinimumSize = MinimumWindowSize;
            mainForm.Bounds = bounds;
            if (WindowMaximized)
            {
                mainForm.WindowState = FormWindowState.Maximized;
            }

            SplitContainer splitter = mainForm.Splitter;
            int maxDistance = splitter.ClientSize.Width - splitter.SplitterWidth - splitter.Panel2MinSize;
            if (maxDistance >= splitter.Panel1MinSize)
            {
                splitter.SplitterDistance = Math.Max(splitter.Panel1MinSize, Math.Min(SplitX, maxDistance));
            }
        }

        public void SavePosition(MainForm mainForm)
        {
            Rectangle bounds = mainForm.WindowState == FormWindowState.Normal
                ? mainForm.Bounds
                : mainForm.RestoreBounds;
            if (bounds.Width > 0 && bounds.Height > 0)
            {
                XPos = bounds.X;
                YPos = bounds.Y;
                XWidth = bounds.Width;
                YHeight = bounds.Height;
            }

            WindowMaximized = mainForm.WindowState == FormWindowState.Maximized;
            SplitX = mainForm.Splitter.SplitterDistance;
            Save();
        }
    }
}
