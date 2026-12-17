using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace RDPForms.UI
{
    public class AboutForm : Form
    {
        const int LogicalIconSize = 48;

        readonly Icon _appIcon;
        readonly PictureBox _iconBox;
        readonly Label _titleLabel;
        readonly TextBox _exePathBox;
        readonly ToolTip _toolTip = new ToolTip();
        readonly string _exePath = Environment.ProcessPath ?? Application.ExecutablePath;

        public AboutForm(Icon appIcon)
        {
            _appIcon = appIcon;

            SuspendLayout();

            // Controls below use 96-DPI sizes; WinForms scales them to the current DPI.
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "정보";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(12);

            Assembly assembly = typeof(AboutForm).Assembly;
            string copyright = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? "";

            TableLayoutPanel layout = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Dock = DockStyle.Fill,
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _iconBox = new PictureBox
            {
                Size = new Size(LogicalIconSize, LogicalIconSize),
                SizeMode = PictureBoxSizeMode.CenterImage,
                Margin = new Padding(3, 3, 15, 3),
                Anchor = AnchorStyles.Top,
            };

            _titleLabel = new Label
            {
                Text = "RDPForms",
                AutoSize = true,
                Margin = new Padding(3, 3, 3, 6),
            };

            Label infoLabel = new Label
            {
                Text = "탭으로 여러 원격 데스크톱 연결을 관리하는 도구\r\n\r\n"
                    + "버전 " + MainForm.Version + "\r\n"
                    + copyright + "\r\n\r\n"
                    + "컴퓨터 이름: " + Environment.MachineName + "\r\n"
                    + "런타임: " + System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                AutoSize = true,
            };

            // A link in a read-only text box: a long path scrolls inside it instead of widening the window.
            _exePathBox = new TextBox
            {
                Text = _exePath,
                ReadOnly = true,
                Width = 340,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(6, 9, 3, 3),
                Cursor = Cursors.Hand,
            };
            _exePathBox.MouseClick += (s, e) =>
            {
                // A drag that selected text is for copying the path.
                if (e.Button == MouseButtons.Left && _exePathBox.SelectionLength == 0)
                {
                    OpenExeFolder();
                }
            };
            _toolTip.SetToolTip(_exePathBox, _exePath);

            Button okButton = new Button
            {
                Text = "확인",
                AutoSize = true,
                MinimumSize = new Size(80, 0),
                DialogResult = DialogResult.OK,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(3, 15, 3, 3),
            };

            layout.Controls.Add(_iconBox, 0, 0);
            layout.SetRowSpan(_iconBox, 3);
            layout.Controls.Add(_titleLabel, 1, 0);
            layout.Controls.Add(infoLabel, 1, 1);
            layout.Controls.Add(_exePathBox, 1, 2);
            layout.Controls.Add(okButton, 0, 3);
            layout.SetColumnSpan(okButton, 2);

            Controls.Add(layout);
            AcceptButton = okButton;
            CancelButton = okButton;
            ActiveControl = okButton;

            Theme.Apply(this);
            using (LinkLabel link = new LinkLabel { LinkColor = Theme.LinkColor })
            {
                _exePathBox.ForeColor = link.LinkColor;
            }
            UpdateFonts();
            ResumeLayout(false);
            PerformLayout();
        }

        void OpenExeFolder()
        {
            try
            {
                Process.Start(FolderOpener.ForFile(_exePath))?.Dispose();
            }
            catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
            {
                MessageBox.Show(this, "폴더를 열지 못했습니다.\r\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateIconImage(DeviceDpi);
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            if (!e.Cancel)
            {
                UpdateIconImage(e.DeviceDpiNew);
            }
        }

        // The form font is rescaled on DPI changes; derive the title and link fonts from it each time.
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            UpdateFonts();
        }

        void UpdateFonts()
        {
            if (_exePathBox == null)
            {
                return;
            }

            SetFont(_titleLabel, new Font(Font.FontFamily, Font.SizeInPoints * 1.5f, FontStyle.Bold, GraphicsUnit.Point));
            SetFont(_exePathBox, new Font(Font, FontStyle.Underline));
        }

        void SetFont(Control control, Font font)
        {
            Font previous = control.Font;
            control.Font = font;
            if (!ReferenceEquals(previous, Font))
            {
                previous.Dispose();
            }
        }

        void UpdateIconImage(int dpi)
        {
            int pixels = (int)Math.Round(LogicalIconSize * dpi / 96.0);
            _iconBox.Size = new Size(pixels, pixels);

            if (_appIcon == null)
            {
                return;
            }

            Image previous = _iconBox.Image;
            using (Icon sized = new Icon(_appIcon, pixels, pixels))
            {
                _iconBox.Image = sized.ToBitmap();
            }
            previous?.Dispose();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _iconBox.Image?.Dispose();
                _iconBox.Image = null;
                _toolTip.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
