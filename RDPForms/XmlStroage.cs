using RDPForms.Entity;
using RDPForms.Properties;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Linq;

namespace RDPForms
{
    public class XmlStroage
    {
        XmlDocument _xmlDoc;
        TreeView _treeView;
        string _loadedPath;
        byte[] _loadedContent;

        const string DefaultFileName = "rdpList.xml";

        // Raised after the tree nodes are rebuilt, while the tree is still in BeginUpdate.
        public event EventHandler TreeReplaced;

        public static string UserDataFolder
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "RDPForms");
            }
        }

        public string XmlFilePath
        {
            get { return ResolveXmlFilePath(Settings.Default.DataFilePath); }
        }

        // DataFilePath: empty -> %USERPROFILE%\RDPForms\rdpList.xml,
        // relative -> resolved against %USERPROFILE%\RDPForms, environment variables are expanded.
        // The machine name is prefixed to the file name.
        public static string ResolveXmlFilePath(string dataFilePath)
        {
            string configured = Environment.ExpandEnvironmentVariables(dataFilePath ?? "").Trim();
            if (configured.Length == 0)
            {
                configured = DefaultFileName;
            }

            string fullPath = Path.GetFullPath(Path.Combine(UserDataFolder, configured));
            string folder = Path.GetDirectoryName(fullPath);
            string fileName = Path.GetFileName(fullPath);

            return Path.Combine(folder, Environment.MachineName + "." + fileName);
        }

        // Inverse of the machine-name prefix: "PC.rdpList.xml" -> "rdpList.xml".
        public static string StripMachinePrefix(string filePath)
        {
            string prefix = Environment.MachineName + ".";
            string fileName = Path.GetFileName(filePath);
            if (fileName.Length > prefix.Length && fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return Path.Combine(Path.GetDirectoryName(filePath), fileName.Substring(prefix.Length));
            }

            return filePath;
        }

        static void EnsureDataFile(string path)
        {
            if (File.Exists(path))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            new XDocument(new XElement("rdp")).Save(path);
        }

        public void LoadRDPList(TreeView treeView)
        {
            string path = XmlFilePath;
            EnsureDataFile(path);

            byte[] content = File.ReadAllBytes(path);
            var xmlDoc = new XmlDocument { PreserveWhitespace = true };
            using (var stream = new MemoryStream(content))
            {
                xmlDoc.Load(stream);
            }

            _treeView = treeView;
            ReplaceTree(xmlDoc);
            _loadedPath = path;
            _loadedContent = content;
        }

        void ReplaceTree(XmlDocument document, XmlElement selectedElement = null)
        {
            _xmlDoc = document;
            _treeView.BeginUpdate();
            try
            {
                _treeView.Nodes.Clear();
                FillTree(selectedElement);
                TreeReplaced?.Invoke(this, EventArgs.Empty);
            }
            finally
            {
                _treeView.EndUpdate();
            }
        }

        internal void SaveItemChange(RdpItem item, Action<XmlElement> change)
        {
            var elements = _xmlDoc.SelectNodes("/rdp/item").Cast<XmlElement>().ToList();
            int index = elements.IndexOf(item.SourceElement);
            if (index < 0)
            {
                throw new InvalidOperationException("선택한 연결이 현재 목록에 없습니다.");
            }

            var updated = (XmlDocument)_xmlDoc.CloneNode(true);
            var element = (XmlElement)updated.SelectNodes("/rdp/item")[index];
            change(element);

            string tempPath = Path.Combine(Path.GetDirectoryName(_loadedPath), Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                updated.Save(tempPath);
                byte[] newContent = File.ReadAllBytes(tempPath);
                if (!File.ReadAllBytes(_loadedPath).SequenceEqual(_loadedContent))
                {
                    throw new IOException("목록 파일이 외부에서 변경되었습니다. 설정에서 목록을 다시 불러온 뒤 시도하세요.");
                }

                File.Replace(tempPath, _loadedPath, null);
                _loadedContent = newContent;
            }
            finally
            {
                File.Delete(tempPath);
            }

            ReplaceTree(updated, element);
        }

        internal bool HasOtherItemNamed(RdpItem item, string name)
        {
            return _xmlDoc.SelectNodes("/rdp/item").Cast<XmlElement>().Any(element =>
                element != item.SourceElement && element.GetAttribute("name") == name);
        }

        void FillTree(XmlElement selectedElement)
        {
            var rootNode = _xmlDoc.SelectSingleNode("/rdp");
            string defaultSharedDrive = rootNode.Attributes.GetNamedItem("defaultSharedDrive")?.InnerText;

            Dictionary<string, TreeNode> groups = LoadGroup(_xmlDoc);

            var nodes = _xmlDoc.SelectNodes("/rdp/item");
            foreach (XmlNode node in nodes)
            {
                TreeNode item = RdpItem.TreeNodeFromXml(defaultSharedDrive, node);
                groups[(item.Tag as RdpItem).Group].Nodes.Add(item);
                if (node == selectedElement)
                {
                    _treeView.SelectedNode = item;
                }
            }

            _treeView.HideSelection = false;
            _treeView.ExpandAll();
        }

        public RdpItem [] GetGroupChild(string groupName)
        {
            List<RdpItem> list = new List<RdpItem>();

            var rootNode = _xmlDoc.SelectSingleNode("/rdp");
            string defaultSharedDrive = rootNode.Attributes.GetNamedItem("defaultSharedDrive")?.InnerText;

            var nodes = _xmlDoc.SelectNodes("/rdp/item");
            foreach (XmlNode node in nodes)
            {
                RdpItem item = RdpItem.FromXml(defaultSharedDrive, node);
                if (item.Group != groupName)
                {
                    continue;
                }

                list.Add(item);
            }

            return list.ToArray();
        }

        private Dictionary<string, TreeNode> LoadGroup(XmlDocument xmlDoc)
        {
            Dictionary<string, TreeNode> groups = new Dictionary<string, TreeNode>();

            var rootNode = xmlDoc.SelectSingleNode("/rdp");
            string defaultSharedDrive = rootNode.Attributes.GetNamedItem("defaultSharedDrive")?.InnerText;

            var nodes = xmlDoc.SelectNodes("/rdp/item");
            foreach (XmlNode node in nodes)
            {
                RdpItem item = RdpItem.FromXml(defaultSharedDrive, node);
                if (groups.ContainsKey(item.Group) == false)
                {
                    TreeNode groupNode = _treeView.Nodes.Add(item.Group);
                    groupNode.ImageIndex = 0;
                    groupNode.SelectedImageIndex = 0;
                    groups[item.Group] = groupNode;
                }
            }

            return groups;
        }
    }
}
