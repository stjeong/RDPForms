using RDPForms.Entity;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Xml;

namespace RDPForms.UI
{
    internal sealed class EditRdpItemForm : Form
    {
        readonly TextBox _name;
        readonly TextBox _host;
        readonly TextBox _user;
        readonly TextBox _group;
        readonly TextBox _port;
        readonly ComboBox _drive;
        readonly FlowLayoutPanel _sharedDrives;
        readonly CheckBox _printer;
        readonly TextBox _plugins;
        readonly Func<string, bool> _nameInUse;

        internal EditRdpItemForm(RdpItem item, Func<string, bool> nameInUse)
        {
            _nameInUse = nameInUse;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "RDP 연결 편집";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(10);

            var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Fill };
            _name = AddText(layout, "이름", item.Name);
            _host = AddText(layout, "호스트", item.IP);
            var hostHint = new Label
            {
                AutoSize = true,
                ForeColor = SystemColors.GrayText,
                Text = "IP, 호스트 이름 또는 접속할 주소를 응답하는 http(s) URL",
            };
            layout.Controls.Add(hostHint, 1, layout.RowCount++);
            _user = AddText(layout, "사용자", item.User);
            _group = AddText(layout, "그룹", item.Group);
            _port = AddText(layout, "포트", item.Port.ToString(CultureInfo.InvariantCulture));
            _drive = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _drive.Items.AddRange(new object[] { "모든 드라이브", "지정한 드라이브만" });
            bool allDrives = item.SourceElement.HasAttribute("drive") && item.RedirectDrives;
            _drive.SelectedIndex = allDrives ? AllDrivesIndex : SelectedDrivesIndex;
            AddRow(layout, "드라이브 공유", _drive);
            _sharedDrives = CreateDriveList(item);
            AddRow(layout, "공유 드라이브", _sharedDrives);
            _sharedDrives.Enabled = !allDrives;
            _drive.SelectedIndexChanged += (s, e) => _sharedDrives.Enabled = _drive.SelectedIndex == SelectedDrivesIndex;
            _printer = new CheckBox { AutoSize = true, Checked = item.RedirectPrinters, Text = "사용" };
            AddRow(layout, "프린터 공유", _printer);
            _plugins = AddText(layout, "플러그인", item.Plugins);

            if (item.Password.StartsWith("generic-credential", StringComparison.Ordinal))
            {
                var hint = new Label { AutoSize = true, Text = "이름 변경 시 Windows 자격 증명의 대상 이름도 맞춰 주세요." };
                AddWideRow(layout, hint);
            }

            var ok = new Button { AutoSize = true, Text = "확인" };
            ok.Click += Confirm;
            var cancel = new Button { AutoSize = true, Text = "취소", DialogResult = DialogResult.Cancel };
            var buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false
            };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);
            AddWideRow(layout, buttons);
            Controls.Add(layout);
            AcceptButton = ok;
            CancelButton = cancel;
            Theme.Apply(this);
        }

        const int AllDrivesIndex = 0;
        const int SelectedDrivesIndex = 1;

        string ItemName => _name.Text.Trim();

        // One check box per drive of this system ("C:\"), checked when the item shares it. Drives the item shares
        // that this system lacks are listed too, so saving does not drop them.
        static FlowLayoutPanel CreateDriveList(RdpItem item)
        {
            var shared = new HashSet<char>(RdpItem.ParseDriveLetters(item.SharedDrives));
            if (!item.SourceElement.HasAttribute("drive") && !string.IsNullOrEmpty(item.DefaultSharedDrive))
            {
                // The list's defaultSharedDrive applied to this item until now; keep sharing that drive.
                shared.UnionWith(RdpItem.ParseDriveLetters(item.DefaultSharedDrive));
            }

            IEnumerable<char> systemDrives = DriveInfo.GetDrives()
                .Select(drive => char.ToUpperInvariant(drive.Name[0]))
                .Where(char.IsLetter);
            var panel = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(3, 3, 3, 0) };
            foreach (char letter in systemDrives.Union(shared).Distinct().OrderBy(letter => letter))
            {
                panel.Controls.Add(new CheckBox
                {
                    AutoSize = true,
                    Checked = shared.Contains(letter),
                    Tag = letter,
                    Text = letter + @":\",
                });
            }

            return panel;
        }

        static TextBox AddText(TableLayoutPanel layout, string label, string value)
        {
            var input = new TextBox { Width = 320, Text = value ?? "" };
            AddRow(layout, label, input);
            return input;
        }

        static void AddRow(TableLayoutPanel layout, string label, Control input)
        {
            int row = layout.RowCount++;
            layout.Controls.Add(new Label { AutoSize = true, Anchor = AnchorStyles.Left, Text = label }, 0, row);
            input.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            layout.Controls.Add(input, 1, row);
        }

        static void AddWideRow(TableLayoutPanel layout, Control control)
        {
            layout.Controls.Add(control, 0, layout.RowCount++);
            layout.SetColumnSpan(control, 2);
        }

        void Confirm(object sender, EventArgs e)
        {
            string error = null;
            if (ItemName.Length == 0 || _host.Text.Trim().Length == 0)
            {
                error = "이름과 호스트를 입력하세요.";
            }
            else if (_host.Text.Contains("://") && !HostResolver.IsUrl(_host.Text))
            {
                error = "호스트 URL은 http:// 또는 https://로 시작하는 올바른 주소여야 합니다.";
            }
            else if (_nameInUse(ItemName))
            {
                error = "이미 사용 중인 연결 이름입니다.";
            }
            else if (!int.TryParse(_port.Text, out int port) || port < 1 || port > 65535)
            {
                error = "포트는 1~65535 사이의 정수여야 합니다.";
            }

            if (error != null)
            {
                MessageBox.Show(this, error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
        }

        internal void ApplyTo(XmlElement element)
        {
            element.SetAttribute("name", ItemName);
            element.SetAttribute("ip", _host.Text.Trim());
            element.SetAttribute("user", _user.Text.Trim());
            element.SetAttribute("group", _group.Text.Trim());
            int port = int.Parse(_port.Text);
            SetOptionalAttribute(element, "port", port == 3389 ? "" : port.ToString(CultureInfo.InvariantCulture));
            bool allDrives = _drive.SelectedIndex == AllDrivesIndex;
            element.SetAttribute("drive", allDrives ? "true" : "false");
            string sharedDrives = allDrives ? "" : string.Join(";", _sharedDrives.Controls.OfType<CheckBox>()
                .Where(box => box.Checked)
                .Select(box => ((char)box.Tag).ToString()));
            SetOptionalAttribute(element, "sharedDrives", sharedDrives);
            SetOptionalAttribute(element, "printer", _printer.Checked ? "true" : "");
            SetOptionalAttribute(element, "plugins", _plugins.Text.Trim());
        }

        static void SetOptionalAttribute(XmlElement element, string name, string value)
        {
            if (value.Length == 0)
            {
                element.RemoveAttribute(name);
            }
            else
            {
                element.SetAttribute(name, value);
            }
        }
    }
}
