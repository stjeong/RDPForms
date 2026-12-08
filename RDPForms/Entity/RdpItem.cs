using CredentialManagement;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;

namespace RDPForms.Entity
{
    public class RdpItem
    {
        public string Name;
        public string IP;
        public string User;
        public string Password;
        public string Group;
        public int Port;
        public bool RedirectDrives;
        public string DefaultSharedDrive;
        public string SharedDrives;
        public bool RedirectPrinters;
        public string Plugins;
        internal XmlElement SourceElement;

        readonly byte[] entropy = { 0xbc, 0xc9, 0xa3, 0x53, 0xb2, 0x36 };
        public string DecryptedPassword
        {
            get
            {
                if (Password.StartsWith("generic-credential") == true)
                {
                    Credential genericCredential = new Credential
                    {
                        Target = this.Name
                    };

                    if (genericCredential.Load() == false)
                    {
                        return "";
                    }

                    return genericCredential.Password;
                }

                if (string.IsNullOrEmpty(Password) == true)
                {
                    return "";
                }

                byte[] encryptedText = Convert.FromBase64String(Password);
                byte[] plainText = null;

                try
                {
                    plainText = ProtectedData.Unprotect(encryptedText, entropy, DataProtectionScope.CurrentUser);
                }
                catch
                {
                    return "";
                }

                return Encoding.Unicode.GetString(plainText);
            }
        }

        // Drive letters of a sharedDrives value: "C;D" (current form) as well as "C:;D:" or "C:\;D:\" (older lists).
        public static IEnumerable<char> ParseDriveLetters(string drives)
        {
            return (drives ?? "").Split(';')
                .Select(drive => drive.Trim())
                .Where(drive => drive.Length > 0 && char.IsLetter(drive[0]))
                .Select(drive => char.ToUpperInvariant(drive[0]));
        }

        public static RdpItem FromXml(string defaultSharedDrive, XmlNode node)
        {
            RdpItem item = new RdpItem();
            item.SourceElement = (XmlElement)node;

            item.Name = node.Attributes.GetNamedItem("name").InnerText;
            item.IP = node.Attributes.GetNamedItem("ip").InnerText;
            item.User = node.Attributes.GetNamedItem("user").InnerText;
            item.Password = node.Attributes.GetNamedItem("password").InnerText;
            item.Group = node.Attributes.GetNamedItem("group").InnerText;
            item.SharedDrives = node.Attributes.GetNamedItem("sharedDrives")?.InnerText;
            
            item.Port = 3389;
            XmlNode portNode = node.Attributes.GetNamedItem("port");
            if (portNode != null)
            {
                item.Port = int.Parse(portNode.InnerText);
            }

            XmlNode driveShare = node.Attributes.GetNamedItem("drive");
            if (driveShare != null)
            {
                item.RedirectDrives = driveShare.InnerText == "true";
            } 
            else
            {
                item.DefaultSharedDrive = defaultSharedDrive;
            }

            XmlNode printShare = node.Attributes.GetNamedItem("printer");
            if (printShare != null)
            {
                item.RedirectPrinters = string.Equals(printShare.InnerText, "true", StringComparison.OrdinalIgnoreCase);
            }

            XmlNode pluginsNode = node.Attributes.GetNamedItem("plugins");
            if (pluginsNode != null)
            {
                item.Plugins = pluginsNode.InnerText;
            }

            return item;
        }

        public static TreeNode TreeNodeFromXml(string defaultSharedDrive, XmlNode node)
        {
            RdpItem item = FromXml(defaultSharedDrive, node);
            TreeNode treeNode = new TreeNode();
            treeNode.Text = string.Format("{0}({1})", item.Name, item.IP);
            treeNode.ImageIndex = 2;
            treeNode.SelectedImageIndex = 2;
            treeNode.Tag = item;

            return treeNode;
        }

        public static RdpItem FromTreeNode(object node)
        {
            RdpItem item = (node as TreeNode).Tag as RdpItem;
            return item;
        }

        public static RdpItem FromTreeNode(TreeNode node)
        {
            RdpItem item = node.Tag as RdpItem;
            return item;
        }
    }
}
