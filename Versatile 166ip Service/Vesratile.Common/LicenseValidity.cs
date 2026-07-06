using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Net.Sockets;
using System.Net;
using System.Windows.Forms;
using NotificationWindow;
using System.Drawing;

namespace Versatile.Common
{
    public class LicenseValidity
    {


        static public void popunitifier(string _Text, string Title)
        {

            Font _Font = new Font(FontFamily.GenericSansSerif, 16, FontStyle.Bold, GraphicsUnit.Pixel);



            PopupNotifier popupNotifier1 = new PopupNotifier();
            popupNotifier1.TitleText = Title;
            popupNotifier1.ContentText = _Text;
            popupNotifier1.ContentFont = _Font;
            popupNotifier1.ShowCloseButton = true;
            popupNotifier1.ShowOptionsButton = false;
            popupNotifier1.ShowGrip = true;
            popupNotifier1.Delay = int.Parse("3000");
            popupNotifier1.AnimationInterval = int.Parse("10");
            popupNotifier1.AnimationDuration = int.Parse("1000");
            popupNotifier1.TitlePadding = new Padding(int.Parse("0"));
            popupNotifier1.ContentPadding = new Padding(int.Parse("0"));
            popupNotifier1.ImagePadding = new Padding(int.Parse("0"));
            popupNotifier1.Scroll = false;


            popupNotifier1.Popup();
        }
        static public bool CheckLicense()
        {
            bool status = true;
             string Path_Directory = System.IO.Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath);
             string FilePath = Path_Directory + @"\License.vlic";
             if (System.IO.File.Exists(FilePath))
             {
                 DataSet ds = new DataSet();
                 XMLEncryptor enc = new XMLEncryptor("Versa", "Versa");
                 ds = enc.ReadEncryptedXML(FilePath);//
                 DataRow dr = ds.Tables[0].Rows[0];
                 DateTime InstalledDate = Convert.ToDateTime(dr["DOI"]);
                 int validity = Convert.ToInt32(dr["Validity"]);
                 InstalledDate = InstalledDate.AddDays(validity);

                 DateTime ModifiedDate;
                 try
                 {
                     ModifiedDate = Convert.ToDateTime(dr["DOM"]);
                     ModifiedDate = ModifiedDate.AddDays(validity);
                 }
                 catch
                 {
                     ModifiedDate = InstalledDate;
                 }

                 if (ModifiedDate.Date <= DateTime.Now.Date)
                 {
                     popunitifier("License Expired", "Versatile Software - License");
                    //@@ActionLog.Log(LocalIPAddress(), EventLog_VS.License, "License Expired", "OK", "COMMON");
                     status = false;

                 }
                 double Diff = (ModifiedDate.Date - DateTime.Now.Date).TotalDays;
                 if (Diff < 1)// Convert.ToInt32(dr["Validity"]))
                 {
                     status = false;
                 }
             }

             else
             {
                 popunitifier("License Not uploaded", "Versatile Software - License");
                //@@ActionLog.Log(LocalIPAddress(), EventLog_VS.License, "License Not uploaded", "OK", "COMMON");
                 status = false;
             }
            return status;
            //return true;
        }
        static public string LocalIPAddress()
        {
            IPHostEntry host;
            string localIP = "";
            host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (IPAddress ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                {
                    localIP = ip.ToString();
                    break;
                }
            }
            return localIP;
            //return ip;
        }
    }
}
