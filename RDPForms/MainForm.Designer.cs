using RDPForms.UI;

namespace RDPForms
{
    partial class MainForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _releaseCheckCancellation?.Cancel();
                components?.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            this.splitContainer = new System.Windows.Forms.SplitContainer();
            this.rdpTreeView = new RDPForms.UI.RdpTreeView();
            this.tabControl = new RDPForms.UI.ThemedTabControl();
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.fileFToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.openRDPListInExplorerOToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.importRDPListIToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.exitXToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.updateUToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.helpMenuSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.viewVToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.themeTToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.lightThemeToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.darkThemeToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.defaultThemeToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.settingsSToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.helpHToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.aboutAToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer)).BeginInit();
            this.splitContainer.Panel1.SuspendLayout();
            this.splitContainer.Panel2.SuspendLayout();
            this.splitContainer.SuspendLayout();
            this.menuStrip1.SuspendLayout();
            this.SuspendLayout();
            // 
            // splitContainer
            // 
            this.splitContainer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitContainer.Location = new System.Drawing.Point(0, 24);
            this.splitContainer.Name = "splitContainer";
            // 
            // splitContainer.Panel1
            // 
            this.splitContainer.Panel1.Controls.Add(this.rdpTreeView);
            // 
            // splitContainer.Panel2
            // 
            this.splitContainer.Panel2.Controls.Add(this.tabControl);
            this.splitContainer.Size = new System.Drawing.Size(755, 498);
            this.splitContainer.SplitterDistance = 251;
            this.splitContainer.TabIndex = 0;
            // 
            // rdpTreeView
            // 
            this.rdpTreeView.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rdpTreeView.ImageIndex = 0;
            this.rdpTreeView.Location = new System.Drawing.Point(0, 0);
            this.rdpTreeView.Name = "rdpTreeView";
            this.rdpTreeView.SelectedImageIndex = 0;
            this.rdpTreeView.Size = new System.Drawing.Size(251, 498);
            this.rdpTreeView.TabIndex = 0;
            this.rdpTreeView.NodeMouseDoubleClick += new System.Windows.Forms.TreeNodeMouseClickEventHandler(this.treeView_NodeMouseDoubleClick);
            // 
            // tabControl
            // 
            this.tabControl.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabControl.Location = new System.Drawing.Point(0, 0);
            this.tabControl.Name = "tabControl";
            this.tabControl.SelectedIndex = 0;
            this.tabControl.Size = new System.Drawing.Size(500, 498);
            this.tabControl.TabIndex = 0;
            // 
            // menuStrip1
            // 
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.fileFToolStripMenuItem,
            this.viewVToolStripMenuItem,
            this.helpHToolStripMenuItem});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(755, 24);
            this.menuStrip1.TabIndex = 1;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // fileFToolStripMenuItem
            // 
            this.fileFToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.openRDPListInExplorerOToolStripMenuItem,
            this.importRDPListIToolStripMenuItem,
            this.exitXToolStripMenuItem});
            this.fileFToolStripMenuItem.Name = "fileFToolStripMenuItem";
            this.fileFToolStripMenuItem.Size = new System.Drawing.Size(54, 20);
            this.fileFToolStripMenuItem.Text = "File (&F)";
            // 
            // openRDPListInExplorerOToolStripMenuItem
            // 
            this.openRDPListInExplorerOToolStripMenuItem.Name = "openRDPListInExplorerOToolStripMenuItem";
            this.openRDPListInExplorerOToolStripMenuItem.Size = new System.Drawing.Size(227, 22);
            this.openRDPListInExplorerOToolStripMenuItem.Text = "Open RDP List in Explorer (&O)";
            this.openRDPListInExplorerOToolStripMenuItem.Click += new System.EventHandler(this.openRDPListInExplorerOToolStripMenuItem_Click);
            //
            // importRDPListIToolStripMenuItem
            //
            this.importRDPListIToolStripMenuItem.Name = "importRDPListIToolStripMenuItem";
            this.importRDPListIToolStripMenuItem.Size = new System.Drawing.Size(227, 22);
            this.importRDPListIToolStripMenuItem.Text = "RDP 목록 가져오기 (&I)...";
            this.importRDPListIToolStripMenuItem.Click += new System.EventHandler(this.importRDPListIToolStripMenuItem_Click);
            //
            // updateUToolStripMenuItem
            //
            this.updateUToolStripMenuItem.Name = "updateUToolStripMenuItem";
            this.updateUToolStripMenuItem.Size = new System.Drawing.Size(227, 22);
            this.updateUToolStripMenuItem.Text = "최신 버전 업데이트 (&U)...";
            this.updateUToolStripMenuItem.Click += new System.EventHandler(this.updateUToolStripMenuItem_Click);
            //
            // helpMenuSeparator
            //
            this.helpMenuSeparator.Name = "helpMenuSeparator";
            this.helpMenuSeparator.Size = new System.Drawing.Size(224, 6);
            //
            // exitXToolStripMenuItem
            //
            this.exitXToolStripMenuItem.Name = "exitXToolStripMenuItem";
            this.exitXToolStripMenuItem.Size = new System.Drawing.Size(227, 22);
            this.exitXToolStripMenuItem.Text = "Exit (&X)";
            this.exitXToolStripMenuItem.Click += new System.EventHandler(this.exitXToolStripMenuItem_Click);
            //
            // viewVToolStripMenuItem
            //
            this.viewVToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.themeTToolStripMenuItem,
            this.settingsSToolStripMenuItem});
            this.viewVToolStripMenuItem.Name = "viewVToolStripMenuItem";
            this.viewVToolStripMenuItem.Size = new System.Drawing.Size(59, 20);
            this.viewVToolStripMenuItem.Text = "보기 (&V)";
            //
            // themeTToolStripMenuItem
            //
            this.themeTToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.lightThemeToolStripMenuItem,
            this.darkThemeToolStripMenuItem,
            this.defaultThemeToolStripMenuItem});
            this.themeTToolStripMenuItem.Name = "themeTToolStripMenuItem";
            this.themeTToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.themeTToolStripMenuItem.Text = "테마 (&T)";
            //
            // lightThemeToolStripMenuItem
            //
            this.lightThemeToolStripMenuItem.Name = "lightThemeToolStripMenuItem";
            this.lightThemeToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.lightThemeToolStripMenuItem.Text = "Light (&L)";
            //
            // darkThemeToolStripMenuItem
            //
            this.darkThemeToolStripMenuItem.Name = "darkThemeToolStripMenuItem";
            this.darkThemeToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.darkThemeToolStripMenuItem.Text = "Dark (&D)";
            //
            // defaultThemeToolStripMenuItem
            //
            this.defaultThemeToolStripMenuItem.Name = "defaultThemeToolStripMenuItem";
            this.defaultThemeToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.defaultThemeToolStripMenuItem.Text = "기본 (&B)";
            //
            // settingsSToolStripMenuItem
            //
            this.settingsSToolStripMenuItem.Name = "settingsSToolStripMenuItem";
            this.settingsSToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.settingsSToolStripMenuItem.Text = "설정 (&S)...";
            this.settingsSToolStripMenuItem.Click += new System.EventHandler(this.settingsSToolStripMenuItem_Click);
            //
            // helpHToolStripMenuItem
            //
            this.helpHToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.updateUToolStripMenuItem,
            this.helpMenuSeparator,
            this.aboutAToolStripMenuItem});
            this.helpHToolStripMenuItem.Name = "helpHToolStripMenuItem";
            this.helpHToolStripMenuItem.Size = new System.Drawing.Size(72, 20);
            this.helpHToolStripMenuItem.Text = "도움말 (&H)";
            //
            // aboutAToolStripMenuItem
            //
            this.aboutAToolStripMenuItem.Name = "aboutAToolStripMenuItem";
            this.aboutAToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.aboutAToolStripMenuItem.Text = "정보 (&A)...";
            this.aboutAToolStripMenuItem.Click += new System.EventHandler(this.aboutAToolStripMenuItem_Click);
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(755, 522);
            this.Controls.Add(this.splitContainer);
            this.Controls.Add(this.menuStrip1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.Manual;
            this.Text = "Form1";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
            this.Load += new System.EventHandler(this.Form1_Load);
            this.splitContainer.Panel1.ResumeLayout(false);
            this.splitContainer.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer)).EndInit();
            this.splitContainer.ResumeLayout(false);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.SplitContainer splitContainer;
        private RdpTreeView rdpTreeView;
        private ThemedTabControl tabControl;
        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem fileFToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem openRDPListInExplorerOToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem importRDPListIToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exitXToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem updateUToolStripMenuItem;
        private System.Windows.Forms.ToolStripSeparator helpMenuSeparator;
        private System.Windows.Forms.ToolStripMenuItem viewVToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem themeTToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem lightThemeToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem darkThemeToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem defaultThemeToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem settingsSToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem helpHToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem aboutAToolStripMenuItem;
    }
}

