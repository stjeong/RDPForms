using RDPForms.Properties;
using RDPForms.UI;
using System;
using System.Configuration;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RDPForms
{
    // "보기 → 테마": Light, Dark, or 기본 (Default), which follows DeskInfo's theme through its registered window messages:
    // "sysnet.DeskInfo.GetCurrentTheme" (wParam: the window to answer) and "sysnet.DeskInfo.SetCurrentTheme"
    // (wParam 1: dark, 0: light; lParam: the DeskInfo window), which DeskInfo also broadcasts whenever its setting
    // changes. The DeskInfo window is kept for listing this process in DeskInfo (DeskInfoRegistration).
    public partial class MainForm
    {
        static readonly uint WM_USER_GET_CURRENT_THEME = RegisterWindowMessage("sysnet.DeskInfo.GetCurrentTheme");
        static readonly uint WM_USER_SET_CURRENT_THEME = RegisterWindowMessage("sysnet.DeskInfo.SetCurrentTheme");
        static readonly IntPtr HWND_BROADCAST = new IntPtr(0xFFFF);

        // The DeskInfo window from the last SetCurrentTheme message, or Zero (DeskInfo before 1.0.40 sends none).
        IntPtr _deskInfoWindow;

        void InitializeThemeMenu()
        {
            this.lightThemeToolStripMenuItem.Tag = ThemeMode.Light;
            this.darkThemeToolStripMenuItem.Tag = ThemeMode.Dark;
            this.defaultThemeToolStripMenuItem.Tag = ThemeMode.Default;
            foreach (ToolStripMenuItem item in this.themeTToolStripMenuItem.DropDownItems)
            {
                item.Click += ThemeMenuItem_Click;
            }
            UpdateThemeMenu();
        }

        void UpdateThemeMenu()
        {
            ThemeMode mode = Settings.Default.Theme;
            foreach (ToolStripMenuItem item in this.themeTToolStripMenuItem.DropDownItems)
            {
                item.Checked = (ThemeMode)item.Tag == mode;
            }
        }

        void ThemeMenuItem_Click(object sender, EventArgs e)
        {
            Settings.Default.Theme = (ThemeMode)((ToolStripItem)sender).Tag;
            UpdateThemeMenu();
            ApplyThemeSetting();
            SaveThemeSettings();
        }

        void ApplyThemeSetting()
        {
            bool dark = Settings.Default.IsDarkThemeSelected;
            if (dark != Theme.IsDark)
            {
                Theme.Switch(this, dark);
            }
        }

        void SaveThemeSettings()
        {
            try
            {
                Settings.Default.Save();
            }
            catch (ConfigurationErrorsException ex)
            {
                MessageBox.Show(this, "테마 설정을 저장하지 못했습니다.\r\n\r\n" + ex.Message,
                    "테마", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (WM_USER_SET_CURRENT_THEME == 0 || WM_USER_GET_CURRENT_THEME == 0)
            {
                return;
            }

            // Lets DeskInfo's answer through even when this process runs at a higher integrity level.
            ChangeWindowMessageFilterEx(Handle, WM_USER_SET_CURRENT_THEME, MSGFLT_ALLOW, IntPtr.Zero);
            // Posted, so a hung window cannot stall startup; DeskInfo answers to this window with SetCurrentTheme.
            PostMessage(HWND_BROADCAST, WM_USER_GET_CURRENT_THEME, Handle, IntPtr.Zero);
        }

        protected override void WndProc(ref Message m)
        {
            if (WM_USER_SET_CURRENT_THEME != 0 && (uint)m.Msg == WM_USER_SET_CURRENT_THEME)
            {
                _deskInfoWindow = m.LParam;
                DeskInfoRegistration.Register(_deskInfoWindow);
                OnDeskInfoTheme(m.WParam != IntPtr.Zero);
                m.Result = (IntPtr)1;
                return;
            }

            base.WndProc(ref m);
        }

        // Remembered for the next start, so "기본" opens in DeskInfo's theme even before DeskInfo answers.
        void OnDeskInfoTheme(bool dark)
        {
            if (Settings.Default.DeskInfoDarkTheme == dark)
            {
                return;
            }

            Settings.Default.DeskInfoDarkTheme = dark;
            if (Settings.Default.Theme == ThemeMode.Default)
            {
                ApplyThemeSetting();
            }

            try
            {
                Settings.Default.Save();
            }
            catch (ConfigurationErrorsException ex)
            {
                System.Diagnostics.Debug.WriteLine("Theme setting could not be saved: " + ex.Message);
            }
        }

        const uint MSGFLT_ALLOW = 1;

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern uint RegisterWindowMessage(string name);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool ChangeWindowMessageFilterEx(IntPtr hwnd, uint message, uint action, IntPtr changeFilterStruct);
    }
}
