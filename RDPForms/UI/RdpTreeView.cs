using RDPForms.Entity;
using RDPForms.Properties;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RDPForms.UI
{
    public class RdpTreeView : System.Windows.Forms.TreeView
    {
        public event EventHandler<string> ItemSelected;
        IRdpService _rdpService;
        readonly ContextMenuStrip _itemMenu = new ContextMenuStrip();
        readonly ToolStripItem _refreshHostItem;

        public RdpTreeView()
        {
            ShowNodeToolTips = true;
            UpdateIconSize(96);
            _itemMenu.Items.Add("&Open", null, (sender, e) => _rdpService.OpenRDP((RdpItem)_itemMenu.Tag));
            _itemMenu.Items.Add("&Edit", null, (sender, e) => _rdpService.EditRDP((RdpItem)_itemMenu.Tag));
            _itemMenu.Items.Add("&Delete", null, (sender, e) => _rdpService.DeleteRDP((RdpItem)_itemMenu.Tag));
            // Shown only for an item whose host is a URL.
            _refreshHostItem = _itemMenu.Items.Add("Refresh &Host", null, (sender, e) => _rdpService.RefreshHost((RdpItem)_itemMenu.Tag));
        }

        internal void UpdateIconSize(int dpi)
        {
            int pixels = (int)Math.Round(16 * dpi / 96.0);
            Size imageSize = new Size(pixels, pixels);
            ImageList previousImages = this.ImageList;
            if (previousImages?.ImageSize == imageSize)
            {
                return;
            }

            ImageList images = new ImageList { ImageSize = imageSize, ColorDepth = ColorDepth.Depth32Bit };
            images.Images.Add(Resources.Folder);
            images.Images.Add(Resources.FolderOpen);
            images.Images.Add(Resources.RemoteDesktop);
            this.ImageList = images;
            previousImages?.Dispose();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _itemMenu.Dispose();
                ImageList images = this.ImageList;
                this.ImageList = null;
                images?.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnAfterExpand(TreeViewEventArgs e)
        {
            FolderExpand(e.Node, e.Action);
            base.OnAfterExpand(e);
        }

        private void FolderExpand(TreeNode node, TreeViewAction action)
        {
            if ((node.Tag as RdpItem) == null)
            {
                node.ImageIndex = (action == TreeViewAction.Expand) ? 1 : 0;
                node.SelectedImageIndex = node.ImageIndex;
            }
        }

        protected override void OnAfterCollapse(TreeViewEventArgs e)
        {
            FolderExpand(e.Node, e.Action);
            base.OnAfterCollapse(e);
        }

        public void Initialize(IRdpService rdpService)
        {
            _rdpService = rdpService;
        }

        public IEnumerable<RdpItem> Items
        {
            get { return ItemNodes(Nodes).Select(node => (RdpItem)node.Tag); }
        }

        // Sets each item node's text and tooltip, touching only nodes whose values changed.
        public void UpdateItemText(Func<RdpItem, string> itemText, Func<RdpItem, string> toolTip)
        {
            foreach (TreeNode node in ItemNodes(Nodes))
            {
                RdpItem item = (RdpItem)node.Tag;
                string text = itemText(item);
                if (node.Text != text)
                {
                    node.Text = text;
                }

                string tip = toolTip(item) ?? "";
                if (node.ToolTipText != tip)
                {
                    node.ToolTipText = tip;
                }
            }
        }

        static IEnumerable<TreeNode> ItemNodes(TreeNodeCollection nodes)
        {
            foreach (TreeNode node in nodes)
            {
                if (node.Tag is RdpItem)
                {
                    yield return node;
                }

                foreach (TreeNode child in ItemNodes(node.Nodes))
                {
                    yield return child;
                }
            }
        }

        public void SelectRDPItem(string itemName)
        {
            SelectTreeNode(this.Nodes, itemName);
        }

        void SelectTreeNode(TreeNodeCollection nodeList, string itemName)
        {
            foreach (TreeNode node in nodeList)
            {
                RdpItem rdpItem = node.Tag as RdpItem;
                if (rdpItem == null)
                {
                    SelectTreeNode(node.Nodes, itemName);
                    continue;
                }

                if (rdpItem.Name == itemName)
                {
                    this.SelectedNode = node;
                    return;
                }
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Enter || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyData == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                if (this.SelectedNode?.Tag is RdpItem item && _rdpService != null)
                {
                    _rdpService.OpenRDP(item);
                    OnItemSelected(item.Name);
                }
                return;
            }

            base.OnKeyDown(e);
        }

        protected override void OnNodeMouseClick(TreeNodeMouseClickEventArgs e)
        {
            base.OnNodeMouseClick(e);

            RdpItem item = RdpItem.FromTreeNode(e.Node);
            if (item == null)
            {
                if (e.Button == MouseButtons.Right)
                {
                    ContextMenuStrip cm = new ContextMenuStrip { Tag = e.Node.Text };
                    cm.Items.Add("Open _All", null, openAllClick);
                    // Dispose after the clicked item's handler has run.
                    cm.Closed += (s, args) => BeginInvoke((Action)cm.Dispose);
                    cm.Show(this, e.Location);
                }

                return;
            }

            if (e.Button == MouseButtons.Right && _rdpService != null)
            {
                SelectedNode = e.Node;
                _itemMenu.Tag = item;
                _refreshHostItem.Visible = HostResolver.IsUrl(item.IP);
                _itemMenu.Show(this, e.Location);
                return;
            }

            OnItemSelected(item.Name);
        }

        private void openAllClick(object sender, EventArgs e)
        {
            string groupName = (sender as ToolStripItem)?.Owner?.Tag as string;
            if (groupName == null)
            {
                return;
            }

            foreach (RdpItem item in _rdpService.GetGroupChild(groupName))
            {
                _rdpService.OpenRDP(item);
            }
        }

        protected virtual void OnItemSelected(string rdpItemName)
        {
            ItemSelected?.Invoke(this, rdpItemName);
        }
    }
}
