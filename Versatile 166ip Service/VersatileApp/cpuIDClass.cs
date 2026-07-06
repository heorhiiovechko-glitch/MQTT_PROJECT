using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Net.NetworkInformation;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace VersatileApp
{
    class cpuIDClass
    {
        string cpuIDStr;
        string cpuIDStr1;
        string cpuInfo = "";
        string cpuInfo1 = "";
        string sMacAddress = "";
        List<string> MAC=new List<string>();
          string GetMACAddress()
        {
            NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
            sMacAddress = string.Empty;
            foreach (NetworkInterface adapter in nics)
            {
                if (sMacAddress == String.Empty)// only return MAC Address from first card  
                {
                    IPInterfaceProperties properties = adapter.GetIPProperties();
                    sMacAddress = adapter.GetPhysicalAddress().ToString();
                }
            }
            return sMacAddress;
        }
        public List<string> GetAllMACAddress()
        {
            NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
           string sMac = string.Empty;
            string sMacsplit = string.Empty;
           // MAC.Clear();
            foreach (NetworkInterface adapter in nics)
            {
                //if (sMacAddress == String.Empty)// only return MAC Address from first card  
                {
                    IPInterfaceProperties properties = adapter.GetIPProperties();
                    sMac = adapter.GetPhysicalAddress().ToString();
                    if (sMac != "")
                    { 
                    sMacsplit = sMac.Substring(0, 2).ToUpper() + "-" + sMac.Substring(2, 2).ToUpper() + "-" + sMac.Substring(4, 2).ToUpper() + "-" + sMac.Substring(6, 2).ToUpper() + "-" + sMac.Substring(8, 2).ToUpper() + "-" + sMac.Substring(10, 2).ToUpper();
                    try
                    {
                        MAC.Add(sMacsplit);
                    }
                    catch { }
                    }
                }
            }
            //return sMacAddress;
            return MAC;
        }

        public string getallPCMACKADDRESS(string sMacid)
        {
          //  GetMACAddress();
            if (sMacid.Length < 16)
            {
                for (int i = sMacid.Length; i < 16; i++)
                {
                    sMacid = sMacid + "1";
                }
            }

            string s1 = sMacid.Substring(0, 4);
            string st1 = Convert.ToString(Convert.ToInt64(s1, 16) * 1);
            string s2 = sMacid.Substring(4, 4);
            string st2 = Convert.ToString(Convert.ToInt64(s2, 16) * 1);
            string s3 = sMacid.Substring(8, 4);
            string st3 = Convert.ToString(Convert.ToInt64(s3, 16) * 1);
            string s4 = sMacid.Substring(12, 4);
            string st4 = Convert.ToString(Convert.ToInt64(s4, 16) * 1);
            cpuIDStr = st1 + st2 + st3 + st4;

            cpuIDStr1 = Convert.ToString(Convert.ToInt64(cpuIDStr), 16);

            if (cpuIDStr1.Length < 16)
            {
                for (int j = cpuIDStr1.Length; j < 16; j++)
                    cpuIDStr1 += '0';
            }
            cpuInfo1 = cpuIDStr1.Substring(0, 4).ToUpper() + "-" + cpuIDStr1.Substring(4, 4).ToUpper() + "-" + cpuIDStr1.Substring(8, 4).ToUpper() + "-" + cpuIDStr1.Substring(12).ToUpper();
            return cpuInfo1;
        }
        public string getPCMACKADDRESS()
        {
            GetMACAddress();
            if (sMacAddress.Length < 16)
            {
                for (int i = sMacAddress.Length; i < 16; i++)
                {
                    sMacAddress = sMacAddress + "1";
                }
            }

            string s1 = sMacAddress.Substring(0, 4);
            string st1 = Convert.ToString(Convert.ToInt64(s1, 16) * 1);
            string s2 = sMacAddress.Substring(4, 4);
            string st2 = Convert.ToString(Convert.ToInt64(s2, 16) * 1);
            string s3 = sMacAddress.Substring(8, 4);
            string st3 = Convert.ToString(Convert.ToInt64(s3, 16) * 1);
            string s4 = sMacAddress.Substring(12, 4);
            string st4 = Convert.ToString(Convert.ToInt64(s4, 16) * 1);
            cpuIDStr = st1 + st2 + st3 + st4;

            cpuIDStr1 = Convert.ToString(Convert.ToInt64(cpuIDStr), 16);

            if (cpuIDStr1.Length < 16)
            {
                for (int j = cpuIDStr1.Length; j < 16; j++)
                    cpuIDStr1 += '0';
            }
            cpuInfo1 = cpuIDStr1.Substring(0, 4).ToUpper() + "-" + cpuIDStr1.Substring(4, 4).ToUpper() + "-" + cpuIDStr1.Substring(8, 4).ToUpper() + "-" + cpuIDStr1.Substring(12).ToUpper();
            return cpuInfo1;
        }

        public string getCpuID()
        {

            ManagementClass mc = new ManagementClass("win32_processor");
            ManagementObjectCollection moc = mc.GetInstances();
            foreach (ManagementObject mo in moc)
            {
                if (cpuInfo == "")
                {
                    cpuInfo = mo.Properties["processorID"].Value.ToString().ToUpper();
                    break;
                }
            }

            return cpuInfo;

        }

        public string getNewCpuId()
        {
            getCpuID();
            string s1 = cpuInfo.Substring(0, 4);
            string st1 = Convert.ToString(Convert.ToInt64(s1, 16) * 3);
            string s2 = cpuInfo.Substring(4, 4);
            string st2 = Convert.ToString(Convert.ToInt64(s2, 16) * 3);
            string s3 = cpuInfo.Substring(8, 4);
            string st3 = Convert.ToString(Convert.ToInt64(s3, 16) * 3);
            string s4 = cpuInfo.Substring(12, 4);
            string st4 = Convert.ToString(Convert.ToInt64(s4, 16) * 3);
            cpuIDStr = st1 + st2 + st3 + st4;
            if (cpuIDStr.Length > 16)
            {
                cpuIDStr = cpuIDStr.Substring(0, 16);
            }
            if (cpuIDStr.Length < 16)
            {
                for (int i = cpuIDStr.Length; i < 16; i++)
                    cpuIDStr += '0';
            }
            cpuIDStr1 = Convert.ToString(Convert.ToInt64(cpuIDStr), 16);
            if (cpuIDStr1.Length < 16)
            {
                for (int j = cpuIDStr1.Length; j < 16; j++)
                    cpuIDStr1 += '0';
            }
            cpuInfo1 = cpuIDStr1.Substring(0, 4).ToUpper() + "-" + cpuIDStr1.Substring(4, 4).ToUpper() + "-" + cpuIDStr1.Substring(8, 4).ToUpper() + "-" + cpuIDStr1.Substring(12).ToUpper();
            return cpuInfo1;
        }


    }

   



  


 

}
