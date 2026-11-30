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

        const string DefaultFileName = "rdpList.xml";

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

            XmlDocument xmlDoc = new XmlDocument();
            xmlDoc.Load(path);

            _treeView = treeView;
            _xmlDoc = xmlDoc;
            _treeView.BeginUpdate();
            try
            {
                _treeView.Nodes.Clear();
                FillTree();
            }
            finally
            {
                _treeView.EndUpdate();
            }
        }

        void FillTree()
        {

            var rootNode = _xmlDoc.SelectSingleNode("/rdp");
            string defaultSharedDrive = rootNode.Attributes.GetNamedItem("defaultSharedDrive")?.InnerText;

            Dictionary<string, TreeNode> groups = LoadGroup(_xmlDoc);

            var nodes = _xmlDoc.SelectNodes("/rdp/item");
            foreach (XmlNode node in nodes)
            {
                TreeNode item = RdpItem.TreeNodeFromXml(defaultSharedDrive, node);
                groups[(item.Tag as RdpItem).Group].Nodes.Add(item);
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
