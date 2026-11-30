using RDPForms.Entity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RDPForms.UI
{
    public interface IRdpService
    {
        void OpenRDP(RdpItem rdpItem);
        RdpItem[] GetGroupChild(string folderName);
    }
}
