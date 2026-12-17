using Microsoft.Win32;
using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using RDPForms.Update;
using RDPForms.Properties;

namespace RDPForms.UI
{
    public class SettingsForm : Form
    {
        readonly TextBox _dataFilePathTextBox;
        readonly TextBox _resolvedPathTextBox;
        readonly ComboBox _desktopScaleComboBox;
        readonly CheckBox _runAtStartupCheckBox;
        readonly bool _initialRunAtStartup;
        const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunValueName = "RDPForms";

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int GetCurrentApplicationUserModelId(ref uint length, StringBuilder applicationUserModelId);

        public string DataFilePath
        {
            get { return _dataFilePathTextBox.Text.Trim(); }
        }

        public uint DesktopScaleFactor => Settings.DesktopScaleOptions[_desktopScaleComboBox.SelectedIndex];

        public SettingsForm(string dataFilePath, uint desktopScaleFactor)
        {
            SuspendLayout();

            // Controls below use 96-DPI sizes; WinForms scales them to the current DPI.
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "설정";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(8);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                Dock = DockStyle.Fill,
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Label pathLabel = new Label
            {
                Text = "RDP 목록 파일(&F):",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
            };
            _dataFilePathTextBox = new TextBox
            {
                Width = 420,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Text = dataFilePath ?? "",
            };
            _dataFilePathTextBox.TextChanged += (s, e) => UpdateResolvedPath();
            Button browseButton = new Button
            {
                Text = "찾아보기(&B)...",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
            };
            browseButton.Click += BrowseButton_Click;

            Label hintLabel = new Label
            {
                Text = "비워 두면 " + Path.Combine(XmlStroage.UserDataFolder, "rdpList.xml") + " 을(를) 사용합니다.\r\n"
                    + "상대 경로는 " + XmlStroage.UserDataFolder + " 기준이며, 파일 이름 앞에 PC 이름이 붙습니다.",
                AutoSize = true,
                ForeColor = SystemColors.GrayText,
                Margin = new Padding(3, 0, 3, 9),
            };

            Label resolvedLabel = new Label
            {
                Text = "실제 파일:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
            };
            _resolvedPathTextBox = new TextBox
            {
                ReadOnly = true,
                TabStop = false,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
            };

            _runAtStartupCheckBox = new CheckBox
            {
                Text = "Run at startup",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
            };
            try
            {
                using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath))
                {
                    _initialRunAtStartup = runKey?.GetValue(RunValueName) != null;
                }
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.Security.SecurityException || ex is IOException)
            {
                _runAtStartupCheckBox.Enabled = false;
                _runAtStartupCheckBox.Text += " (등록 상태를 읽을 수 없음)";
            }
            _runAtStartupCheckBox.Checked = _initialRunAtStartup;

            var scaleLabel = new Label
            {
                Text = "원격 DPI 배율(&S):",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
            };
            _desktopScaleComboBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Anchor = AnchorStyles.Left,
            };
            foreach (uint scale in Settings.DesktopScaleOptions)
            {
                _desktopScaleComboBox.Items.Add(scale == 0 ? "기본값" : scale + "%");
            }
            _desktopScaleComboBox.SelectedIndex = Math.Max(0, Array.IndexOf(Settings.DesktopScaleOptions, desktopScaleFactor));

            Button okButton = new Button { Text = "확인", AutoSize = true, MinimumSize = new Size(80, 0) };
            okButton.Click += OkButton_Click;
            Button cancelButton = new Button { Text = "취소", AutoSize = true, MinimumSize = new Size(80, 0), DialogResult = DialogResult.Cancel };
            Button defaultButton = new Button { Text = "기본값(&D)", AutoSize = true, MinimumSize = new Size(80, 0) };
            defaultButton.Click += (s, e) =>
            {
                _dataFilePathTextBox.Text = "";
                _desktopScaleComboBox.SelectedIndex = 0;
            };

            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 9, 0, 0),
                WrapContents = false,
            };
            buttons.Controls.Add(cancelButton);
            buttons.Controls.Add(okButton);
            buttons.Controls.Add(defaultButton);

            layout.Controls.Add(pathLabel, 0, 0);
            layout.Controls.Add(_dataFilePathTextBox, 1, 0);
            layout.Controls.Add(browseButton, 2, 0);
            layout.Controls.Add(hintLabel, 1, 1);
            layout.SetColumnSpan(hintLabel, 2);
            layout.Controls.Add(resolvedLabel, 0, 2);
            layout.Controls.Add(_resolvedPathTextBox, 1, 2);
            layout.SetColumnSpan(_resolvedPathTextBox, 2);
            layout.Controls.Add(scaleLabel, 0, 3);
            layout.Controls.Add(_desktopScaleComboBox, 1, 3);
            layout.Controls.Add(_runAtStartupCheckBox, 1, 4);
            layout.SetColumnSpan(_runAtStartupCheckBox, 2);
            layout.Controls.Add(buttons, 0, 5);
            layout.SetColumnSpan(buttons, 3);

            Controls.Add(layout);
            AcceptButton = okButton;
            CancelButton = cancelButton;

            UpdateResolvedPath();
            Theme.Apply(this);
            ResumeLayout(false);
            PerformLayout();
        }

        internal void SaveStartupSetting()
        {
            if (_runAtStartupCheckBox.Checked == _initialRunAtStartup)
            {
                return;
            }

            if (_runAtStartupCheckBox.Checked)
            {
                string command = GetStartupCommand();
                using (RegistryKey runKey = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    runKey.SetValue(RunValueName, command, RegistryValueKind.String);
                }
            }
            else
            {
                using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true))
                {
                    runKey?.DeleteValue(RunValueName, throwOnMissingValue: false);
                }
            }
        }

        static string GetStartupCommand()
        {
            if (!UpdateService.IsPackaged)
            {
                return "\"" + Application.ExecutablePath + "\"";
            }

            const int insufficientBuffer = 122;
            uint length = 0;
            if (GetCurrentApplicationUserModelId(ref length, null) != insufficientBuffer)
            {
                throw new InvalidOperationException("설치된 앱의 Windows ID를 읽을 수 없습니다.");
            }

            var appId = new StringBuilder((int)length);
            if (GetCurrentApplicationUserModelId(ref length, appId) != 0)
            {
                throw new InvalidOperationException("설치된 앱의 Windows ID를 읽을 수 없습니다.");
            }

            return "\"" + Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe")
                + "\" shell:AppsFolder\\" + appId;
        }

        string TryResolve(out string error)
        {
            try
            {
                error = null;
                return XmlStroage.ResolveXmlFilePath(DataFilePath);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
        }

        void UpdateResolvedPath()
        {
            string resolved = TryResolve(out string error);
            _resolvedPathTextBox.Text = resolved ?? ("잘못된 경로: " + error);
        }

        void BrowseButton_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "RDP 목록 파일 선택";
                dialog.Filter = "XML 파일 (*.xml)|*.xml|모든 파일 (*.*)|*.*";
                dialog.CheckFileExists = false;

                string resolved = TryResolve(out _);
                if (resolved != null)
                {
                    string folder = Path.GetDirectoryName(resolved);
                    if (Directory.Exists(folder))
                    {
                        dialog.InitialDirectory = folder;
                    }
                    dialog.FileName = Path.GetFileName(resolved);
                }

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    // The machine name is added when the path is resolved, so store the name without it.
                    _dataFilePathTextBox.Text = XmlStroage.StripMachinePrefix(dialog.FileName);
                }
            }
        }

        void OkButton_Click(object sender, EventArgs e)
        {
            string resolved = TryResolve(out string error);
            if (resolved == null)
            {
                MessageBox.Show(this, "경로가 올바르지 않습니다.\r\n" + error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!File.Exists(resolved))
            {
                DialogResult answer = MessageBox.Show(this,
                    resolved + "\r\n\r\n파일이 없습니다. 빈 목록 파일을 새로 만들까요?",
                    Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
                if (answer != DialogResult.OK)
                {
                    return;
                }
            }

            DialogResult = DialogResult.OK;
        }
    }
}
