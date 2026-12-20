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
            SaveDocument(updated, element);
        }

        // Writes the document to the list file, unless the file was changed outside since it was read,
        // then shows it in the tree with selectedElement selected.
        void SaveDocument(XmlDocument updated, XmlElement selectedElement)
        {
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

            ReplaceTree(updated, selectedElement);
        }

        internal sealed class ImportResult
        {
            public int Added;
            public int Skipped;
            // "old name -> new name" for items whose name was taken.
            public List<string> Renamed = new List<string>();
            // Names of items whose password cannot be read here (made by another Windows user or PC).
            public List<string> Unreadable = new List<string>();
        }

        // Appends the items of another RDP list file to this list. An item whose name is taken gets "name (2)",
        // "name (3)"...; an item missing a required attribute is skipped.
        internal ImportResult ImportItems(string sourcePath)
        {
            if (string.Equals(Path.GetFullPath(sourcePath), Path.GetFullPath(_loadedPath), StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("지금 쓰고 있는 RDP 목록 파일입니다. 다른 파일을 고르세요.");
            }

            var source = new XmlDocument();
            source.Load(sourcePath);
            if (source.DocumentElement?.Name != "rdp")
            {
                throw new InvalidOperationException("RDP 목록 파일이 아닙니다. 최상위 요소가 <rdp>여야 합니다.");
            }

            string sourceDefaultDrive = source.DocumentElement.GetAttribute("defaultSharedDrive");
            var updated = (XmlDocument)_xmlDoc.CloneNode(true);
            XmlElement root = updated.DocumentElement;
            List<XmlElement> existing = root.SelectNodes("item").Cast<XmlElement>().ToList();
            var names = new HashSet<string>(existing.Select(element => element.GetAttribute("name")));

            // New items go after the last one, indented like the first one.
            XmlNode anchor = existing.LastOrDefault();
            XmlNode before = existing.FirstOrDefault()?.PreviousSibling;
            string separator = before != null && before.NodeType == XmlNodeType.Whitespace ? before.Value : "\r\n    ";
            string closing = anchor == null ? "\r\n" : null;

            var result = new ImportResult();
            XmlElement firstAdded = null;
            foreach (XmlElement sourceElement in source.DocumentElement.SelectNodes("item"))
            {
                RdpItem item;
                try
                {
                    item = RdpItem.FromXml(null, sourceElement);
                }
                catch (Exception ex) when (ex is NullReferenceException || ex is FormatException || ex is OverflowException)
                {
                    result.Skipped++;
                    continue;
                }

                var element = (XmlElement)updated.ImportNode(sourceElement, true);
                string name = UniqueName(item.Name, names);
                names.Add(name);
                if (name != item.Name)
                {
                    element.SetAttribute("name", name);
                    result.Renamed.Add(item.Name + " → " + name);
                }

                // Without "drive" an item follows its list's defaultSharedDrive; spell that out, as the editor does,
                // so it keeps sharing the same drives under this list's default.
                if (!element.HasAttribute("drive"))
                {
                    string drives = string.Join(";", RdpItem.ParseDriveLetters(item.SharedDrives)
                        .Union(RdpItem.ParseDriveLetters(sourceDefaultDrive)));
                    element.SetAttribute("drive", "false");
                    element.RemoveAttribute("sharedDrives");
                    if (drives.Length > 0)
                    {
                        element.SetAttribute("sharedDrives", drives);
                    }
                }

                if (item.Password.Length > 0 && item.DecryptedPassword.Length == 0)
                {
                    result.Unreadable.Add(item.Name);
                }

                XmlNode space = updated.CreateWhitespace(separator);
                if (anchor == null)
                {
                    root.AppendChild(space);
                    root.AppendChild(element);
                }
                else
                {
                    root.InsertAfter(space, anchor);
                    root.InsertAfter(element, space);
                }

                anchor = element;
                firstAdded = firstAdded ?? element;
                result.Added++;
            }

            if (result.Added > 0)
            {
                if (closing != null)
                {
                    root.AppendChild(updated.CreateWhitespace(closing));
                }

                SaveDocument(updated, firstAdded);
            }

            return result;
        }

        static string UniqueName(string name, HashSet<string> taken)
        {
            string candidate = name;
            for (int number = 2; taken.Contains(candidate); number++)
            {
                candidate = $"{name} ({number})";
            }

            return candidate;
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
