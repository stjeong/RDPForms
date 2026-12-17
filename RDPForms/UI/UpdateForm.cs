using RDPForms.Update;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RDPForms.UI
{
    // Checks GitHub for a newer release, downloads it and installs it.
    // When it closes with ExitRequested set, the caller must exit the application.
    public class UpdateForm : Form
    {
        const int ContentWidth = 440;

        readonly int _openConnectionCount;
        readonly UpdateService _service = new UpdateService();
        readonly CancellationTokenSource _cancellation = new CancellationTokenSource();

        readonly Label _statusLabel;
        readonly ProgressBar _progressBar;
        readonly TextBox _notesBox;
        readonly LinkLabel _releaseLink;
        readonly Button _updateButton;
        readonly Button _closeButton;

        GitHubRelease _release;
        bool _installing;

        public bool ExitRequested { get; private set; }

        public UpdateForm(int openConnectionCount)
        {
            _openConnectionCount = openConnectionCount;

            SuspendLayout();

            // Controls below use 96-DPI sizes; WinForms scales them to the current DPI.
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "최신 버전 업데이트";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(12);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Dock = DockStyle.Fill,
            };

            _statusLabel = new Label
            {
                AutoSize = true,
                MinimumSize = new Size(ContentWidth, 0),
                MaximumSize = new Size(ContentWidth, 0),
                Margin = new Padding(3, 3, 3, 9),
            };

            _progressBar = new ProgressBar
            {
                Width = ContentWidth,
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
            };

            _notesBox = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Size = new Size(ContentWidth, 160),
                Visible = false,
            };

            _releaseLink = new LinkLabel
            {
                Text = "GitHub 릴리스 페이지 열기",
                AutoSize = true,
                Visible = false,
                Margin = new Padding(3, 6, 3, 3),
            };
            _releaseLink.LinkClicked += (s, e) => OpenReleasePage();

            _updateButton = new Button { Text = "업데이트(&U)", AutoSize = true, MinimumSize = new Size(80, 0), Visible = false };
            _updateButton.Click += UpdateButton_Click;
            _closeButton = new Button { Text = "취소", AutoSize = true, MinimumSize = new Size(80, 0) };
            _closeButton.Click += (s, e) => Close();

            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 12, 0, 0),
                WrapContents = false,
            };
            buttons.Controls.Add(_closeButton);
            buttons.Controls.Add(_updateButton);

            layout.Controls.Add(_statusLabel);
            layout.Controls.Add(_progressBar);
            layout.Controls.Add(_notesBox);
            layout.Controls.Add(_releaseLink);
            layout.Controls.Add(buttons);
            Controls.Add(layout);

            CancelButton = _closeButton;
            Theme.Apply(this);

            ResumeLayout(false);
            PerformLayout();
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            await CheckAsync();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Files are being replaced; closing now could leave a half-updated folder.
            if (_installing)
            {
                e.Cancel = true;
                return;
            }

            _cancellation.Cancel();
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _service.Dispose();
                _cancellation.Dispose();
            }
            base.Dispose(disposing);
        }

        void SetStatus(string text)
        {
            _statusLabel.Text = text;
        }

        void ShowProgress(bool visible, bool indeterminate = true)
        {
            _progressBar.Visible = visible;
            _progressBar.Style = indeterminate ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
            _progressBar.Value = 0;
        }

        void ShowFinished(string message, bool showReleaseLink)
        {
            SetStatus(message);
            ShowProgress(false);
            _updateButton.Visible = false;
            _releaseLink.Visible = showReleaseLink && _release?.HtmlUrl != null;
            _closeButton.Text = "닫기";
            _closeButton.Enabled = true;
        }

        void OpenReleasePage()
        {
            string url = _release?.HtmlUrl ?? $"https://github.com/{UpdateService.Repository}/releases";
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }

        async Task CheckAsync()
        {
            SetStatus("최신 버전을 확인하는 중입니다...");
            ShowProgress(true);

            try
            {
                _release = await _service.GetLatestReleaseAsync(_cancellation.Token);
            }
            catch (Exception ex) when (!_cancellation.IsCancellationRequested)
            {
                ShowFinished("최신 버전을 확인하지 못했습니다.\r\n" + ex.GetBaseException().Message, false);
                return;
            }
            catch (OperationCanceledException)
            {
                return;
            }

            Version current = UpdateService.CurrentVersion;
            Version latest = _release?.Version;
            if (latest == null)
            {
                ShowFinished("GitHub에 게시된 릴리스가 없습니다.", false);
                return;
            }

            if (current != null && latest <= current)
            {
                ShowFinished($"최신 버전({MainForm.Version})을 사용하고 있습니다.", false);
                return;
            }

            SetStatus($"새 버전 {_release.TagName}이(가) 있습니다. (현재 버전 {MainForm.Version})\r\n"
                + (UpdateService.IsPackaged ? "MSIX 패키지로 업데이트합니다." : "프로그램 폴더의 파일을 새 버전으로 바꾼 뒤 다시 시작합니다."));
            ShowProgress(false);
            if (!string.IsNullOrWhiteSpace(_release.Body))
            {
                _notesBox.Text = _release.Body.Replace("\r\n", "\n").Replace("\n", "\r\n");
                _notesBox.Visible = true;
            }
            _releaseLink.Visible = _release.HtmlUrl != null;
            _updateButton.Visible = true;
            _closeButton.Text = "닫기";
            AcceptButton = _updateButton;
            _updateButton.Focus();
        }

        async void UpdateButton_Click(object sender, EventArgs e)
        {
            if (_openConnectionCount > 0)
            {
                DialogResult answer = MessageBox.Show(this,
                    $"업데이트하면 프로그램이 종료되어 열려 있는 원격 연결 {_openConnectionCount}개가 끊어집니다.\r\n계속할까요?",
                    Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
                if (answer != DialogResult.OK)
                {
                    return;
                }
            }

            _updateButton.Visible = false;
            _notesBox.Visible = false;
            _releaseLink.Visible = false;
            _closeButton.Text = "취소";
            AcceptButton = null;

            try
            {
                if (UpdateService.IsPackaged)
                {
                    await InstallMsixAsync();
                }
                else
                {
                    await InstallZipAsync();
                }
            }
            catch (OperationCanceledException) when (_cancellation.IsCancellationRequested)
            {
                // closed by the user
            }
            catch (Exception ex)
            {
                ShowFinished("업데이트하지 못했습니다.\r\n" + ex.GetBaseException().Message, true);
            }
        }

        async Task<string> DownloadAsync(GitHubAsset asset)
        {
            SetStatus($"{asset.Name} 다운로드 중...");
            ShowProgress(true, indeterminate: false);
            Progress<double> progress = new Progress<double>(ratio =>
            {
                int percent = (int)Math.Round(Math.Min(1, ratio) * 100);
                _progressBar.Value = percent;
                SetStatus($"{asset.Name} 다운로드 중... {percent}%");
            });

            return await _service.DownloadAsync(asset, progress, _cancellation.Token);
        }

        async Task InstallZipAsync()
        {
            GitHubAsset zip = _release.FindAsset(".zip");
            if (zip == null)
            {
                ShowFinished("이 릴리스에는 zip 파일이 없습니다. 릴리스 페이지에서 직접 받아 주세요.", true);
                return;
            }

            if (!UpdateService.CanWriteAppDirectory())
            {
                ShowFinished($"프로그램 폴더에 쓸 권한이 없어 자동으로 업데이트할 수 없습니다.\r\n{UpdateService.AppDirectory}\r\n\r\n"
                    + "릴리스 페이지에서 직접 받아 설치해 주세요.", true);
                return;
            }

            string zipPath = await DownloadAsync(zip);

            SetStatus("새 버전을 설치하는 중입니다...");
            ShowProgress(true);
            _closeButton.Enabled = false;
            _installing = true;
            try
            {
                await Task.Run(() => UpdateService.ApplyZip(zipPath));
            }
            finally
            {
                _installing = false;
            }

            UpdateService.ScheduleRestart();
            ExitRequested = true;
            Close();
        }

        async Task InstallMsixAsync()
        {
            GitHubAsset msix = _release.FindAsset(".msix");
            if (msix == null)
            {
                ShowFinished("이 릴리스에는 MSIX 파일이 없습니다. 릴리스 페이지에서 직접 받아 주세요.", true);
                return;
            }

            // Self-signed releases ship their certificate; it must be trusted before the package installs.
            GitHubAsset cer = _release.FindAsset(".cer");
            if (cer != null)
            {
                string cerPath = await DownloadAsync(cer);
                if (!UpdateService.IsCertificateTrusted(cerPath))
                {
                    DialogResult answer = MessageBox.Show(this,
                        "새 버전은 자체 서명 인증서로 서명되어 있습니다.\r\n"
                        + "설치하려면 이 인증서를 컴퓨터의 신뢰할 수 있는 사용자 목록에 등록해야 합니다(관리자 권한 필요).\r\n\r\n"
                        + "인증서를 등록할까요?",
                        Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
                    if (answer != DialogResult.OK)
                    {
                        ShowFinished("인증서를 등록하지 않아 업데이트를 취소했습니다.", true);
                        return;
                    }

                    SetStatus("인증서를 등록하는 중입니다...");
                    ShowProgress(true);
                    bool trusted = await Task.Run(() => UpdateService.TrustCertificate(cerPath));
                    if (!trusted)
                    {
                        ShowFinished("인증서를 등록하지 못했습니다. 관리자 권한 요청이 취소되었거나 실패했습니다.", true);
                        return;
                    }
                }
            }

            string msixPath = await DownloadAsync(msix);

            MessageBox.Show(this,
                "RDPForms를 종료한 뒤 설치 프로그램을 시작합니다.\r\n설치 창에서 [업데이트]를 눌러 주세요.",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);

            UpdateService.ScheduleInstaller(msixPath);
            ExitRequested = true;
            Close();
        }
    }
}
