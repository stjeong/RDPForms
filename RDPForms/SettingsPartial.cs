using System;
using System.ComponentModel;
using System.Configuration;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Linq;

namespace RDPForms.Properties
{
    public enum ThemeMode
    {
        Light,
        Dark,
        // Follows DeskInfo's theme.
        Default,
    }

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

        // Replaced by Theme; read only to carry over the 1.0.25 "다크 테마" choice.
        [UserScopedSetting]
        [DefaultSettingValue("False")]
        public bool DarkTheme
        {
            get { return (bool)this[nameof(DarkTheme)]; }
            set { this[nameof(DarkTheme)] = value; }
        }

        // Empty until a theme is picked from the menu.
        [UserScopedSetting]
        [DefaultSettingValue("")]
        public string ThemeName
        {
            get { return (string)this[nameof(ThemeName)]; }
            set { this[nameof(ThemeName)] = value; }
        }

        public ThemeMode Theme
        {
            get
            {
                if (Enum.TryParse(ThemeName, out ThemeMode mode) && Enum.IsDefined(mode))
                {
                    return mode;
                }

                return DarkTheme ? ThemeMode.Dark : ThemeMode.Default;
            }
            set { ThemeName = value.ToString(); }
        }

        // DeskInfo's theme as last heard from it.
        [UserScopedSetting]
        [DefaultSettingValue("False")]
        public bool DeskInfoDarkTheme
        {
            get { return (bool)this[nameof(DeskInfoDarkTheme)]; }
            set { this[nameof(DeskInfoDarkTheme)] = value; }
        }

        public bool IsDarkThemeSelected
        {
            get
            {
                switch (Theme)
                {
                    case ThemeMode.Dark: return true;
                    case ThemeMode.Light: return false;
                    default: return DeskInfoDarkTheme;
                }
            }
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

        // Set once the .NET Framework build's settings were looked for; Upgrade() carries it to later versions.
        [UserScopedSetting]
        [DefaultSettingValue("False")]
        public bool LegacySettingsImported
        {
            get { return (bool)this[nameof(LegacySettingsImported)]; }
            set { this[nameof(LegacySettingsImported)] = value; }
        }

        // Takes over the previous version's settings on the first run of a new one.
        public void EnsureUpgraded()
        {
            if (UpgradeRequired)
            {
                Upgrade();
                if (!LegacySettingsImported)
                {
                    ImportLegacySettings();
                    LegacySettingsImported = true;
                }
                UpgradeRequired = false;
                Save();
            }
        }

        public void LoadPosition(MainForm mainForm)
        {
            EnsureUpgraded();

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

        // The .NET Framework builds (up to 1.0.17) kept user.config under
        // %LOCALAPPDATA%\RDPForms\RDPForms.exe_Url_<hash>\<version>\. The hash came from the exe's location in a way
        // .NET cannot reproduce, so the most recently written one is taken: the install that was in use last.
        void ImportLegacySettings()
        {
            try
            {
                string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RDPForms");
                if (!Directory.Exists(root))
                {
                    return;
                }

                string current = Path.GetFullPath(
                    ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal).FilePath);
                FileInfo latest = Directory.GetDirectories(root, "RDPForms.exe_Url_*")
                    .SelectMany(dir => Directory.GetFiles(dir, "user.config", SearchOption.AllDirectories))
                    .Where(file => !string.Equals(Path.GetFullPath(file), current, StringComparison.OrdinalIgnoreCase))
                    .Select(file => new FileInfo(file))
                    .OrderByDescending(file => file.LastWriteTimeUtc)
                    .FirstOrDefault();
                XElement section = latest == null ? null
                    : XDocument.Load(latest.FullName).Root?.Element("userSettings")?.Element("RDPForms.Properties.Settings");
                if (section == null)
                {
                    return;
                }

                foreach (XElement setting in section.Elements("setting"))
                {
                    string name = (string)setting.Attribute("name");
                    SettingsProperty property = name == null ? null : Properties[name];
                    if (property == null || name == nameof(UpgradeRequired) || name == nameof(LegacySettingsImported))
                    {
                        continue;
                    }

                    try
                    {
                        this[name] = TypeDescriptor.GetConverter(property.PropertyType)
                            .ConvertFromInvariantString((string)setting.Element("value") ?? "");
                    }
                    catch (Exception ex) when (ex is FormatException || ex is NotSupportedException || ex is ArgumentException)
                    {
                        Debug.WriteLine($"Legacy setting {name} skipped: {ex.Message}");
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is XmlException || ex is ConfigurationErrorsException)
            {
                Debug.WriteLine("Legacy settings import failed: " + ex.Message);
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
