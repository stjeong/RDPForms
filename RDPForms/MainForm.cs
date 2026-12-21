using AxMSTSCLib;
using MSTSCLib;
using RDPForms.Entity;
using RDPForms.Properties;
using RDPForms.UI;
using RDPForms.Update;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;

namespace RDPForms
{
    public partial class MainForm : Form, IRdpService
    {
        XmlStroage _stroage = new XmlStroage();
        readonly HostResolver _hostResolver = new HostResolver();
        // Items waiting for their host URL before connecting; guards against opening the same item twice.
        readonly HashSet<string> _resolvingOpens = new HashSet<string>(StringComparer.Ordinal);
        int _rdpInstanceCount = 0;
        bool _isUpdateAvailable;
        CancellationTokenSource _releaseCheckCancellation;
        private TabPage tabDragSource;
        private Rectangle tabDragThreshold;
        public static readonly string Version = typeof(MainForm).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;

        public SplitContainer Splitter
        {
            get { return this.splitContainer; }
        }

        public MainForm()
        {
            InitializeComponent();

            this.tabControl.AllowDrop = true;
            // Once: subscribing per opened tab showed one context menu per connection ever opened.
            this.tabControl.MouseClick += TabPage_MouseClick;
            this.tabControl.MouseDown += TabControl_MouseDown;
            this.tabControl.MouseMove += TabControl_MouseMove;
            this.tabControl.MouseUp += TabControl_MouseUp;
            this.tabControl.DragOver += TabControl_DragOver;
            this.tabControl.DragDrop += TabControl_DragDrop;

            this.rdpTreeView.Initialize(this);
            this.rdpTreeView.ItemSelected += rdpTreeView_ItemSelected;
            _stroage.TreeReplaced += (sender, e) => OnTreeReplaced();

            UpdateRDPInstanceCount(0);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            _hostResolver.Dispose();
        }

        #region Host given as URL

        // Tree nodes were rebuilt: show host text and start requests for URLs not requested yet.
        void OnTreeReplaced()
        {
            RefreshHostText();
            foreach (string url in this.rdpTreeView.Items.Select(item => item.IP)
                .Where(HostResolver.IsUrl).Select(url => url.Trim()).Distinct())
            {
                ResolveInBackground(url);
            }
        }

        async void ResolveInBackground(string url)
        {
            try
            {
                await ResolveHostAsync(url, retryFailed: false);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Host URL request failed ({url}): {ex.Message}");
            }
        }

        // "Refresh Host" on a URL host: requests the URL again; the tree shows the new address.
        // The address of connections already open does not change.
        public async void RefreshHost(RdpItem item)
        {
            string url = item.IP.Trim();
            try
            {
                await ResolveHostAsync(url, retryFailed: true, refresh: true);
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    MessageBox.Show(this, $"'{item.Name}'의 호스트 주소를 가져오지 못했습니다.\r\n\r\nURL: {url}\r\n{ex.Message}",
                        "Refresh Host", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        async Task<string> ResolveHostAsync(string url, bool retryFailed, bool refresh = false)
        {
            Task<string> request = _hostResolver.ResolveAsync(url, retryFailed, refresh);
            RefreshHostText();
            try
            {
                return await request;
            }
            finally
            {
                RefreshHostText();
            }
        }

        void RefreshHostText()
        {
            if (IsDisposed || Disposing)
            {
                return;
            }

            this.rdpTreeView.UpdateItemText(ItemText, ItemToolTip);
        }

        // "name(host)" for a fixed host; "name/address" for a host URL so the two are easy to tell apart.
        string ItemText(RdpItem item)
        {
            if (!HostResolver.IsUrl(item.IP))
            {
                return $"{item.Name}({item.IP})";
            }

            switch (_hostResolver.GetState(item.IP, out string address, out _))
            {
                case HostState.Resolved: return $"{item.Name}/{address}";
                case HostState.Failed: return $"{item.Name}/확인 실패";
                default: return $"{item.Name}/확인 중...";
            }
        }

        // The item's current tree text, followed by the host URL (and its error) for URL hosts.
        string ItemToolTip(RdpItem item)
        {
            string text = ItemText(item);
            if (!HostResolver.IsUrl(item.IP))
            {
                return text;
            }

            string url = item.IP.Trim();
            return _hostResolver.GetState(url, out _, out string error) == HostState.Failed
                ? $"{text}\r\n호스트 URL: {url}\r\n오류: {error}"
                : $"{text}\r\n호스트 URL: {url}";
        }

        #endregion

        private void rdpTreeView_ItemSelected(object sender, string itemName)
        {
            this.tabControl.SelectedTab = GetPageByTitle(itemName);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            Settings.Default.LoadPosition(this);
            this.rdpTreeView.UpdateIconSize(this.DeviceDpi);
            UpdateWindowTitle();
            InitializeThemeMenu();
            Theme.Apply(this);
            _stroage.LoadRDPList(this.rdpTreeView);
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (IsDisposed || DesignMode)
            {
                return;
            }

            using (var cancellation = new CancellationTokenSource())
            {
                _releaseCheckCancellation = cancellation;
                CancellationToken token = cancellation.Token;
                try
                {
                    using (var service = new UpdateService())
                    {
                        while (!token.IsCancellationRequested)
                        {
                            try
                            {
                                GitHubRelease release = await service.GetLatestReleaseAsync(token);
                                token.ThrowIfCancellationRequested();

                                var latest = release?.Version;
                                var current = UpdateService.CurrentVersion;
                                _isUpdateAvailable = latest != null && current != null && latest > current;
                                UpdateWindowTitle();
                            }
                            catch (Exception ex) when (!token.IsCancellationRequested &&
                                (ex is HttpRequestException || ex is IOException ||
                                 ex is SerializationException || ex is OperationCanceledException))
                            {
                                Debug.WriteLine("GitHub release check failed: " + ex.Message);
                            }

                            await Task.Delay(TimeSpan.FromDays(1), token);
                        }
                    }
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                }
                finally
                {
                    _releaseCheckCancellation = null;
                }
            }
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            if (!e.Cancel)
            {
                this.rdpTreeView.UpdateIconSize(e.DeviceDpiNew);
                UpdateWindowTitle();
            }
        }

        TabPage GetPageByTitle(string title)
        {
            foreach (TabPage tab in this.tabControl.TabPages)
            {
                if (tab.Text == title)
                {
                    return tab;
                }
            }

            return null;
        }

        private void treeView_NodeMouseDoubleClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            RdpItem item = RdpItem.FromTreeNode(e.Node);
            if (item == null)
            {
                return;
            }

            OpenRDP(item);
        }

        public RdpItem[] GetGroupChild(string groupName)
        {
            return _stroage.GetGroupChild(groupName);
        }

        public void OpenRDP(RdpItem item)
        {
            OpenRDP(item, -1);
        }

        // tabIndex: where the new tab goes (-1: at the end).
        async void OpenRDP(RdpItem item, int tabIndex)
        {
            if (!HostResolver.IsUrl(item.IP))
            {
                ConnectRDP(item, item.IP, tabIndex);
                return;
            }

            TabPage existing = GetPageByTitle(item.Name);
            if (existing != null)
            {
                this.tabControl.SelectedTab = existing;
                return;
            }

            if (!_resolvingOpens.Add(item.Name))
            {
                return; // already waiting for this item's host
            }

            string server;
            try
            {
                server = await ResolveHostAsync(item.IP, retryFailed: true);
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    MessageBox.Show(this, $"'{item.Name}'의 호스트 URL에서 주소를 받지 못했습니다.\r\n{item.IP.Trim()}\r\n\r\n{ex.GetBaseException().Message}",
                        "RDP 연결", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return;
            }
            finally
            {
                _resolvingOpens.Remove(item.Name);
            }

            if (!IsDisposed)
            {
                ConnectRDP(item, server, tabIndex);
            }
        }

        void ConnectRDP(RdpItem item, string server, int tabIndex)
        {
            TabPage existing = GetPageByTitle(item.Name);
            if (existing != null)
            {
                this.tabControl.SelectedTab = existing;
                return;
            }

            System.Windows.Forms.TabPage tabPage = new TabPage(item.Name);
            Theme.Apply(tabPage);

            if (tabIndex >= 0 && tabIndex < this.tabControl.TabCount)
            {
                this.tabControl.TabPages.Insert(tabIndex, tabPage);
            }
            else
            {
                this.tabControl.TabPages.Add(tabPage);
            }
            this.tabControl.SelectedTab = tabPage;

            AxMSTSCLib.AxMsRdpClient9NotSafeForScripting rdp = new AxMSTSCLib.AxMsRdpClient9NotSafeForScripting();


            // drive = rdp

            tabPage.Controls.Add(rdp);
            rdp.Enabled = true;
            rdp.Dock = DockStyle.Fill;

            rdp.Show();

            uint desktopScaleFactor = Settings.Default.DesktopScaleFactor;
            if (desktopScaleFactor == 0 || Array.IndexOf(Settings.DesktopScaleOptions, desktopScaleFactor) < 0)
            {
                // Default: give the remote session the scale of the monitor this window is on now.
                desktopScaleFactor = GetNearestDesktopScaleOption(GetCurrentDpiScale());
            }

            try
            {
                var displaySettings = (IMsRdpExtendedSettings)rdp.GetOcx();
                displaySettings.set_Property("DesktopScaleFactor", desktopScaleFactor);
                displaySettings.set_Property("DeviceScaleFactor", 100u);
            }
            catch (Exception ex) when (ex is COMException || ex is InvalidCastException)
            {
                this.tabControl.TabPages.Remove(tabPage);
                tabPage.Dispose();
                MessageBox.Show(this, "원격 DPI 배율을 설정할 수 없습니다.\r\n" + ex.Message,
                    "RDP 연결", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            rdp.Server = server;
            rdp.UserName = item.User;
            rdp.AdvancedSettings9.RDPPort = item.Port;
            rdp.AdvancedSettings2.ClearTextPassword = item.DecryptedPassword;

            if (item.Plugins != null)
            {
                rdp.AdvancedSettings9.PluginDlls = item.Plugins;
            }

            // rdp.AdvancedSettings2.PluginDlls = item.Plugins;

            // rdp.AdvancedSettings9.RedirectClipboard - default = true

            // rdp.AdvancedSettings9.NetworkConnectionType = 6; // == CONNECTION_TYPE_LAN = font_smooting이 없음.
            // rdp.AdvancedSettings9.AuthenticationLevel = 2; // == 2인 경우, 다음의 확인창이 뜨는 경우가 있음
            /*
                The identity of the remote computer cannot be verified. Do you want to connect anyway?

                This problem can occur if the remote computer is running a version of Windows that is earlier than Windows Vista, or if the remote computer is not configured to support server authentication.
            */
            rdp.SecuredSettings2.KeyboardHookMode = 1;
            // rdp.AdvancedSettings9.NegotiateSecurityLayer = true;
            rdp.AdvancedSettings9.EnableCredSspSupport = true; // 일부 머신의 경우 false면 연결이 안 됨.

            // rdp.AdvancedSettings9.RedirectDrives = item.RedirectDrives;

            rdp.AdvancedSettings9.RedirectDrives = false;

            if (item.DefaultSharedDrive == null)
            {
                rdp.AdvancedSettings9.RedirectDrives = item.RedirectDrives;
            }
            else
            {
                object objOcx = rdp.GetOcx();
                IMsRdpClientNonScriptable8 scriptable = objOcx as IMsRdpClientNonScriptable8;
                IMsRdpDriveCollection driveCollection = scriptable.DriveCollection;
                for (uint i = 0; i < driveCollection.DriveCount; i++)
                {
                    IMsRdpDrive drive = driveCollection.DriveByIndex[i];

                    if (drive.Name.StartsWith(item.DefaultSharedDrive))
                    {
                        drive.RedirectionState = true;
                    }
                }
            }

            rdp.AdvancedSettings9.RedirectPrinters = item.RedirectPrinters;

            if (rdp.AdvancedSettings9.RedirectDrives == false)
            {
                if (string.IsNullOrEmpty(item.SharedDrives) == false)
                {
                    object objOcx = rdp.GetOcx();
                    IMsRdpClientNonScriptable8 scriptable = objOcx as IMsRdpClientNonScriptable8;
                    IMsRdpDriveCollection driveCollection = scriptable.DriveCollection;
                    for (uint i = 0; i < driveCollection.DriveCount; i++)
                    {
                        IMsRdpDrive drive = driveCollection.DriveByIndex[i];

                        if (ContainDrive(item.SharedDrives, drive.Name.Trim('\0')) == true)
                        {
                            drive.RedirectionState = true;
                        }
                    }
                }
            }

            // rdp.OnConnected += Rdp_OnConnected;
            rdp.OnDisconnected += Rdp_OnDisconnected;
            rdp.Tag = item;
            rdp.Connect();

            UpdateRDPInstanceCount(1);
        }

        public void EditRDP(RdpItem item)
        {
            using (var dialog = new EditRdpItemForm(item, name => name != item.Name &&
                (_stroage.HasOtherItemNamed(item, name) || GetPageByTitle(name) != null)))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    SaveRdpItemChange(item, dialog.ApplyTo);
                }
            }
        }

        public void DeleteRDP(RdpItem item)
        {
            if (MessageBox.Show(this, $"'{item.Name}' 연결을 목록에서 삭제할까요?", "RDP 연결 삭제",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            {
                SaveRdpItemChange(item, element => element.ParentNode.RemoveChild(element));
            }
        }

        void SaveRdpItemChange(RdpItem item, Action<XmlElement> change)
        {
            try
            {
                _stroage.SaveItemChange(item, change);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is InvalidOperationException || ex is XmlException)
            {
                MessageBox.Show(this, "RDP 목록 변경을 저장하지 못했습니다.\r\n" + ex.Message,
                    "RDP 목록", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private bool ContainDrive(string sharedDrives, string name)
        {
            // The control names a drive "C:"; the list keeps letters ("C;D", older lists "C:;D:").
            name = name.Trim();
            if (name.Length < 2 || name[1] != ':' || !char.IsLetter(name[0]))
            {
                return false;
            }

            return RdpItem.ParseDriveLetters(sharedDrives).Contains(char.ToUpperInvariant(name[0]));
        }

        private void Rdp_OnDisconnected(object sender, AxMSTSCLib.IMsTscAxEvents_OnDisconnectedEvent e)
        {
            RdpItem rdpItem = (sender as AxMSTSCLib.AxMsRdpClient9NotSafeForScripting).Tag as RdpItem;
            TabPage tabPage = GetPageByTitle(rdpItem.Name);

            RemoveRdpFromTab(tabPage, sender as AxMSTSCLib.AxMsRdpClient9NotSafeForScripting);
        }

        private TabPage GetTabAt(Point location)
        {
            for (int i = 0; i < this.tabControl.TabCount; i++)
            {
                if (this.tabControl.GetTabRect(i).Contains(location))
                {
                    return this.tabControl.TabPages[i];
                }
            }

            return null;
        }

        private void TabControl_MouseDown(object sender, MouseEventArgs e)
        {
            tabDragSource = e.Button == MouseButtons.Left ? GetTabAt(e.Location) : null;
            Size dragSize = SystemInformation.DragSize;
            tabDragThreshold = new Rectangle(
                e.X - dragSize.Width / 2, e.Y - dragSize.Height / 2,
                dragSize.Width, dragSize.Height);
        }

        private void TabControl_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || tabDragSource == null || tabDragThreshold.Contains(e.Location))
            {
                return;
            }

            TabPage source = tabDragSource;
            tabDragSource = null;
            if (this.tabControl.TabPages.Contains(source))
            {
                this.tabControl.DoDragDrop(source, DragDropEffects.Move);
            }
        }

        private void TabControl_MouseUp(object sender, MouseEventArgs e)
        {
            tabDragSource = null;
        }

        private int GetTabDropIndex(DragEventArgs e, out TabPage source)
        {
            source = e.Data?.GetData(typeof(TabPage)) as TabPage;
            TabPage target = GetTabAt(this.tabControl.PointToClient(new Point(e.X, e.Y)));
            if (source == null || target == null || source == target || !this.tabControl.TabPages.Contains(source))
            {
                return -1;
            }

            return this.tabControl.TabPages.IndexOf(target);
        }

        private void TabControl_DragOver(object sender, DragEventArgs e)
        {
            e.Effect = GetTabDropIndex(e, out _) >= 0 ? DragDropEffects.Move : DragDropEffects.None;
        }

        private void TabControl_DragDrop(object sender, DragEventArgs e)
        {
            int targetIndex = GetTabDropIndex(e, out TabPage source);
            if (targetIndex < 0)
            {
                return;
            }

            TabPage selectedTab = this.tabControl.SelectedTab;
            this.tabControl.TabPages.Remove(source);
            this.tabControl.TabPages.Insert(targetIndex, source);
            this.tabControl.SelectedTab = selectedTab;
            e.Effect = DragDropEffects.Move;
        }

        private void TabPage_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                // BeginInvoke로 하지 않으면 Close ContextMenu가 계속 떠 있음.
                this.BeginInvoke((System.Action)(() =>
                {
                    TabControl tc = sender as TabControl;
                    if (tc == null)
                    {
                        return;
                    }

                    ContextMenuStrip cm = new ContextMenuStrip { Tag = tc.SelectedTab };
                    cm.Items.Add("Reopen", null, reopenTabClick);
                    cm.Items.Add("Close", null, closeTabClick);
                    cm.Items.Add("Open as RDP", null, openAsRDPClick);
                    // Dispose after the clicked item's handler has run.
                    cm.Closed += (s, args) => BeginInvoke((Action)cm.Dispose);
                    cm.Show(this.tabControl, e.Location);
                }));
            }
            else
            {
                TabControl tc = sender as TabControl;
                string itemName = tc.SelectedTab.Text;

                this.rdpTreeView.SelectRDPItem(itemName);
            }
        }

        AxMSTSCLib.AxMsRdpClient9NotSafeForScripting GetRDPInstanceFromMenu(object sender, out TabPage page)
        {
            page = (sender as ToolStripItem)?.Owner?.Tag as TabPage;

            if (page == null || page.Controls.Count == 0)
            {
                return null;
            }

            return page.Controls[0] as AxMSTSCLib.AxMsRdpClient9NotSafeForScripting;
        }

        private void openAsRDPClick(object sender, EventArgs e)
        {
            var rdp = GetRDPInstanceFromMenu(sender, out _);
            if (rdp == null)
            {
                return;
            }

            string cmd = $"mstsc";
            string arg = $"/v:{rdp.Server}:{rdp.AdvancedSettings9.RDPPort}";

            Process.Start(cmd, arg);
        }

        private void closeTabClick(object sender, EventArgs e)
        {
            var rdp = GetRDPInstanceFromMenu(sender, out TabPage page);
            if (rdp == null)
            {
                return;
            }

            RemoveRdpFromTab(page, rdp);
        }

        private void reopenTabClick(object sender, EventArgs e)
        {
            var rdp = GetRDPInstanceFromMenu(sender, out TabPage page);
            if (!(rdp?.Tag is RdpItem opened))
            {
                return;
            }

            // Take the item as it is now in the list, so edits made since the tab opened apply.
            RdpItem item = this.rdpTreeView.Items.FirstOrDefault(i => i.Name == opened.Name) ?? opened;
            int tabIndex = this.tabControl.TabPages.IndexOf(page);

            RemoveRdpFromTab(page, rdp);
            OpenRDP(item, tabIndex);
        }

        private void UpdateRDPInstanceCount(int updated)
        {
            this._rdpInstanceCount += updated;
            UpdateWindowTitle();
        }

        private void UpdateWindowTitle()
        {
            string connections = _rdpInstanceCount == 0 ? "" : $": {_rdpInstanceCount}";
            string updateNotice = _isUpdateAvailable ? " — 최신 버전이 있습니다" : "";
            Text = $"RDPForms({Environment.MachineName}, DPI {GetCurrentDpiScale()}%){connections} (ver {Version}){updateNotice}";
        }

        private int GetCurrentDpiScale()
        {
            return (int)Math.Round(this.DeviceDpi * 100.0 / 96);
        }

        // The RDP client accepts only the listed scale factors, so pick the closest one.
        private static uint GetNearestDesktopScaleOption(int dpiScale)
        {
            uint nearest = 100;
            foreach (uint option in Settings.DesktopScaleOptions)
            {
                if (option != 0 && Math.Abs((int)option - dpiScale) < Math.Abs((int)nearest - dpiScale))
                {
                    nearest = option;
                }
            }
            return nearest;
        }

        private void RemoveRdpFromTab(TabPage page, AxMsRdpClient9NotSafeForScripting rdp)
        {
            // The tab is found by its title; a late event from this control must not close a reopened tab of the same name.
            rdp.OnDisconnected -= Rdp_OnDisconnected;
            try
            {
                rdp.Disconnect();
            }
            catch { }

            rdp.Dispose();

            page.Controls.Remove(rdp);
            this.tabControl.TabPages.Remove(page);

            UpdateRDPInstanceCount(-1);
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            Settings.Default.SavePosition(this);
        }

        private void openRDPListInExplorerOToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string filePath = _stroage.XmlFilePath;
            if (File.Exists(filePath))
            {
                Process.Start("explorer.exe", $"/select,\"{filePath}\"");
            }
            else
            {
                // .NET defaults UseShellExecute to false; a folder needs the shell to open.
                Process.Start(new ProcessStartInfo(Path.GetDirectoryName(filePath)) { UseShellExecute = true });
            }
        }

        private void importRDPListIToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string path;
            using (var dialog = new OpenFileDialog
            {
                Title = "RDP 목록 가져오기",
                Filter = "RDP 목록 (*.xml)|*.xml|모든 파일 (*.*)|*.*",
                InitialDirectory = Path.GetDirectoryName(_stroage.XmlFilePath),
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                path = dialog.FileName;
            }

            XmlStroage.ImportResult result;
            try
            {
                result = _stroage.ImportItems(path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is InvalidOperationException || ex is XmlException)
            {
                MessageBox.Show(this, "RDP 목록을 가져오지 못했습니다.\r\n\r\n" + ex.Message,
                    "RDP 목록 가져오기", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var message = new System.Text.StringBuilder($"{result.Added}개 항목을 가져왔습니다.");
            if (result.Renamed.Count > 0)
            {
                message.Append("\r\n\r\n이름이 겹쳐 바꾼 항목:\r\n" + string.Join("\r\n", result.Renamed));
            }

            if (result.Unreadable.Count > 0)
            {
                message.Append("\r\n\r\n이 PC에서 비밀번호를 읽을 수 없는 항목(다른 Windows 사용자나 PC에서 만든 목록이거나 " +
                    "Windows 자격 증명이 없음):\r\n" + string.Join("\r\n", result.Unreadable));
            }

            if (result.Skipped > 0)
            {
                message.Append($"\r\n\r\n형식이 맞지 않아 건너뛴 항목: {result.Skipped}개");
            }

            MessageBox.Show(this, message.ToString(), "RDP 목록 가져오기", MessageBoxButtons.OK,
                result.Added > 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void settingsSToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (SettingsForm settingsForm = new SettingsForm(Settings.Default.DataFilePath, Settings.Default.DesktopScaleFactor))
            {
                if (settingsForm.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                string previous = Settings.Default.DataFilePath;
                uint previousScale = Settings.Default.DesktopScaleFactor;
                Settings.Default.DataFilePath = settingsForm.DataFilePath;
                Settings.Default.DesktopScaleFactor = settingsForm.DesktopScaleFactor;
                try
                {
                    _hostResolver.Clear(); // reloading the list requests host URLs again
                    _stroage.LoadRDPList(this.rdpTreeView);
                    Settings.Default.Save();
                }
                catch (Exception ex)
                {
                    Settings.Default.DataFilePath = previous;
                    Settings.Default.DesktopScaleFactor = previousScale;
                    MessageBox.Show(this, "RDP 목록 파일을 읽지 못해 이전 설정을 유지합니다.\r\n\r\n" + ex.Message,
                        "설정", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    settingsForm.SaveStartupSetting();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "시작 프로그램 설정을 저장하지 못했습니다.\r\n\r\n" + ex.Message,
                        "설정", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void updateUToolStripMenuItem_Click(object sender, EventArgs e)
        {
            bool exitRequested;
            using (UpdateForm updateForm = new UpdateForm(this._rdpInstanceCount))
            {
                updateForm.ShowDialog(this);
                exitRequested = updateForm.ExitRequested;
            }

            if (exitRequested)
            {
                // Program.Main launches the update once the windows have closed; the watchdog covers a stalled close.
                UpdateService.StartExitWatchdog();
                Close();
            }
        }

        private void aboutAToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (AboutForm aboutForm = new AboutForm(this.Icon))
            {
                aboutForm.ShowDialog(this);
            }
        }

        private void exitXToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }
    }
}
