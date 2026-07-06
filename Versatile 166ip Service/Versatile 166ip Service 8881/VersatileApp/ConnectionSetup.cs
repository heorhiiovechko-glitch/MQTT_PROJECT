using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Configuration;

namespace VersatileApp
{
    public partial class ConnectionSetup : Form
    {
        string oldIp;
        string oldPort;
        public ConnectionSetup()
        {
            InitializeComponent();
            oldIp = Properties.Settings.Default.IpAddress;
            oldPort = Properties.Settings.Default.PortNum;

        }
       
        private void ConnectionSetup_Load(object sender, EventArgs e)
        {

            if (oldIp == "$IPADDRESS$")
            {
                IP_textBox.Text = "";
            }
            else
            {
                IP_textBox.Text = oldIp.Split('$')[1]; ;
            }
            if (oldPort == "$PORT$")
            {
                Port_textBox.Text = "";
            }
            else
            {
                Port_textBox.Text = oldPort.Split('$')[1]; ;
            }

            try
            {
                LocalIp_label.Text = LocalIPAddress();
            }
            catch
            {
                LocalIp_label.Text = "Error";
            }

        }

        static public string LocalIPAddress()
        {
            IPHostEntry host;
            string localIP = "";
            host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (System.Net.IPAddress ip in host.AddressList)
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
        public Boolean CheckIPValid(String strIP)
        {
            //  Split string by ".", check that array length is 3
            char chrFullStop = '.';
            string[] arrOctets = strIP.Split(chrFullStop);
            if (arrOctets.Length != 4)
            {
                return false;
            }
            //  Check each substring checking that the int value is less than 255 and that is char[] length is !> 2
            Int16 MAXVALUE = 255;
            Int32 temp; // Parse returns Int32
            foreach (String strOctet in arrOctets)
            {
                if (strOctet.Length > 3)
                {
                    return false;
                }

                temp = int.Parse(strOctet);
                if (temp > MAXVALUE)
                {
                    return false;
                }
            }
            return true;
        }

   

        public static bool IsIPv4(string value)
        {
            IPAddress address;

            if (IPAddress.TryParse(value, out address))
            {
                if (address.AddressFamily == AddressFamily.InterNetwork)
                {
                    return true;
                }
            }

            return false;
        }


        private void close_btn_Click(object sender, EventArgs e)
        {
            this.Close();
        }
        private void submit_btn_Click(object sender, EventArgs e)
        {
            if (((IP_textBox.Text == string.Empty && Port_textBox.Text == string.Empty) || (IP_textBox.Text == "0" && Port_textBox.Text == "0")))
            {
                MessageBox.Show("All fields are required to be filled"); return;
            }
            if (IsIPv4(IP_textBox.Text) == false || CheckIPValid(IP_textBox.Text) == false)
            {
                MessageBox.Show("Enter Valid IP Address"); return;
            }
            try
            {
                if (Convert.ToInt32(Port_textBox.Text) < 1)
                {
                    MessageBox.Show("Enter Valid Port Number"); return;
                }
            }
            catch
            {

                MessageBox.Show("Enter Valid Port Number");
                return;
            }
            try
            {
                string FileName = "VersatileApp.exe.config";
                string path = Path.GetDirectoryName(Application.ExecutablePath);
                string text = File.ReadAllText(path + "\\" + FileName);
                text = text.Replace(oldIp, "$" + IP_textBox.Text + "$");
                text = text.Replace(oldPort, "$" + Port_textBox.Text + "$");
                File.WriteAllText(FileName, text);
                MessageBox.Show("Successfully Updated. Restat the PC");
                this.Close();
            }
            catch (Exception error)
            {
                MessageBox.Show("Error Message:" + "\r\n" + error.Message + "\r\n\r\n" + "Excepiton Error:" + "\r\n" + error.StackTrace);// + "\r\n" + error.ToString());
            }

        }
    }
}
