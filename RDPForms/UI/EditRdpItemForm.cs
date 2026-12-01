using RDPForms.Entity;
using System;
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
        readonly ComboBox _scale;
        readonly ComboBox _drive;
        readonly TextBox _sharedDrives;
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
            _user = AddText(layout, "사용자", item.User);
            _group = AddText(layout, "그룹", item.Group);
            _port = AddText(layout, "포트", item.Port.ToString(CultureInfo.InvariantCulture));
            _scale = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _scale.Items.Add("기본값");
            foreach (uint scale in RdpItem.DesktopScaleOptions)
            {
                _scale.Items.Add(scale + "%");
            }
            _scale.SelectedIndex = item.DesktopScaleFactor.HasValue
                ? Array.IndexOf(RdpItem.DesktopScaleOptions, item.DesktopScaleFactor.Value) + 1 : 0;
            AddRow(layout, "원격 DPI 배율", _scale);

            _drive = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _drive.Items.AddRange(new object[] { "목록 기본값", "모든 드라이브", "지정한 드라이브만" });
            _drive.SelectedIndex = !item.SourceElement.HasAttribute("drive") ? 0 : item.RedirectDrives ? 1 : 2;
            AddRow(layout, "드라이브 공유", _drive);
            _sharedDrives = AddText(layout, "공유 드라이브 (; 구분)", item.SharedDrives);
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
        }

        string ItemName => _name.Text.Trim();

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
            string scale = _scale.SelectedIndex == 0 ? "" :
                RdpItem.DesktopScaleOptions[_scale.SelectedIndex - 1].ToString(CultureInfo.InvariantCulture);
            SetOptionalAttribute(element, "desktopScaleFactor", scale);
            SetOptionalAttribute(element, "drive", _drive.SelectedIndex == 0 ? "" : _drive.SelectedIndex == 1 ? "true" : "false");
            SetOptionalAttribute(element, "sharedDrives", _sharedDrives.Text.Trim());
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
