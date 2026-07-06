using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Management;
using Microsoft.VisualBasic;
using System.IO;
using System.Net.Mail;
using System.Net;
using System.Text.RegularExpressions;


namespace VersatileApp
{
    public partial class Requesting : Form
    {
        cpuIDClass cidc = new cpuIDClass();

        public Requesting()
        {
            InitializeComponent();
        }
        private void Requesting_Load(object sender, EventArgs e)
        {
            string[] SplitVal = cidc.getPCMACKADDRESS().Split('-');
            txtIC1.Text = SplitVal[0];
            txtIC2.Text = SplitVal[1];
            txtIC3.Text = SplitVal[2];
            txtIC4.Text = SplitVal[3];
        }
        private void button2_Click(object sender, EventArgs e)
        {

            if (txtIC1.Text != "" && txtIC2.Text != "" && txtIC3.Text != "" && txtIC4.Text != "")
            {

                StreamWriter MyStream = null;
                string MyString = txtIC1.Text + "~" + txtIC2.Text + "~" + txtIC3.Text + "~" + txtIC4.Text;
                try
                {
                    folderBrowserDialog1.ShowDialog();
                    string path = folderBrowserDialog1.SelectedPath;
                    try
                    {
                        MyStream = File.CreateText(path + "\\SystemIdentityKey.vlic");
                        File.SetAttributes(path + "\\SystemIdentityKey.vlic", FileAttributes.ReadOnly);
                        MyStream.Write(MyString);
                    }
                    catch (Exception er)
                    {
                        MessageBox.Show(er.Message.ToString(), "", MessageBoxButtons.OK);
                    }
                    finally
                    {
                        if (MyStream != null)
                            MyStream.Close();
                    }

                }
                catch (Exception er)
                {
                    MessageBox.Show(er.ToString(), "", MessageBoxButtons.OK);
                }
            }
        }

    }
}
