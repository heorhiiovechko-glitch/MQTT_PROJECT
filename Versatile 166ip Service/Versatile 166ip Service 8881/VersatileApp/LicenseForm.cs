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

namespace VersatileApp
{
    public partial class LicenseForm : Form
    {
       
        cpuIDClass cidc = new cpuIDClass();
        public static string str;
        public string customername; public string companyname; public string address;public string emailid;

        public LicenseForm(string customername1, string companyname1, string address1, string emailid1)//string nam,string companyname,string stringaddress,string emailid)
        {
            customername = customername1;
            companyname = companyname1;
            address = address1;
            emailid = emailid1;
            InitializeComponent();
        }

        public LicenseForm()//string customername1, string companyname1, string address1, string emailid1)//string nam,string companyname,string stringaddress,string emailid)
        {
            InitializeComponent();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void btnActivate_Click(object sender, EventArgs e)
        {
            
        }

        private void LicenseForm_Load(object sender, EventArgs e)
        {
            
        }

        private void btnQuit_Click(object sender, EventArgs e)
        {
            this.Close();
           
        }


   

        private void txtAC1_TextChanged(object sender, EventArgs e)
        {
            if (txtAC1.Text.Length < 4)
            {
                txtAC1.Focus();
            }
            else
            {
                txtAC2.Focus();
            }
        }

        private void txtAC2_TextChanged(object sender, EventArgs e)
        {
            if (txtAC2.Text.Length < 4)
            {
                txtAC2.Focus();
            }
            else
            {
                txtAC3.Focus();
            }
        }

        private void txtAC3_TextChanged(object sender, EventArgs e)
        {
            if (txtAC3.Text.Length < 4)
            {
                txtAC3.Focus();
            }
            else
            {
                textBox2.Focus();
            }
        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {
            if (textBox2.Text.Length < 4)
            {
                textBox2.Focus();
            }
            else
            {
                txtAC4.Focus();
            }
        }

        private void txtAC4_TextChanged(object sender, EventArgs e)
        {
            if (txtAC4.Text.Length < 4)
            {
                txtAC4.Focus();
            }
            else
            {
                btnActivate.Focus();
            }
        }

        private void label13_Click(object sender, EventArgs e)
        {

        }

        private void label8_Click(object sender, EventArgs e)
        {

        }

        private void label9_Click(object sender, EventArgs e)
        {

        }

        private void label10_Click(object sender, EventArgs e)
        {

        }
    }
}
