using System;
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
            layout.SetRowSpan(_iconBox, 2);
            layout.Controls.Add(_titleLabel, 1, 0);
            layout.Controls.Add(infoLabel, 1, 1);
            layout.Controls.Add(okButton, 0, 2);
            layout.SetColumnSpan(okButton, 2);

            Controls.Add(layout);
            AcceptButton = okButton;
            CancelButton = okButton;

            UpdateTitleFont();
            ResumeLayout(false);
            PerformLayout();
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

        // The form font is rescaled on DPI changes; derive the title font from it each time.
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            UpdateTitleFont();
        }

        void UpdateTitleFont()
        {
            if (_titleLabel == null)
            {
                return;
            }

            Font previous = _titleLabel.Font;
            _titleLabel.Font = new Font(Font.FontFamily, Font.SizeInPoints * 1.5f, FontStyle.Bold, GraphicsUnit.Point);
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
            }
            base.Dispose(disposing);
        }
    }
}
