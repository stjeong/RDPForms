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
        void EditRDP(RdpItem rdpItem);
        void DeleteRDP(RdpItem rdpItem);
        // Requests the address of a host given as URL again.
        void RefreshHost(RdpItem rdpItem);
        RdpItem[] GetGroupChild(string folderName);
    }
}
