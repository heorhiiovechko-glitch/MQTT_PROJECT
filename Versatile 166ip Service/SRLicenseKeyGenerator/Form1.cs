using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.IO;
using System.Reflection;
using System.Net.Mail;
using System.Net;
using Versatile.Common;

namespace SRLicenseKeyGenerator
{
    public partial class Form1 : Form
    {

        keyGeneratorClass kgc = new keyGeneratorClass();
        SqliteCommunication sqlite = new SqliteCommunication();
        int rowId = 0;
        public Form1(int i)
        {
            InitializeComponent();
            this.MaximizeBox = false;
            txtPK1.Focus();
            rowId = i;
            
        }
        private void Load_data()
        {
            //1,Versatile,Versatile Automation,hanifa@Versatile.in,Chennai,1EA0871A92EDB4E1,1F60-87DA-93AD-B5A1-PMH1-VZ1E,12/11/2014 4:36:55 PM +05:30,12/11/2014 4:36:55 PM +05:30,1,System.Windows.Forms.NumericUpDown, Minimum = 30, Maximum = 1000
            string[] ss = sqlite.SelectData("Select * From CustomerLicense Where ID = '" + rowId + "'").Split(',');
            txtCustomername.Text = ss[1];
            txtCompanyName.Text = ss[2];
            txtEmailId.Text = ss[3];
            txtCompanyAddress.Text = ss[4];
            string[] productkey = ss[5].Split('-');
            int i = 0;
            try
            {
                txtIC1.Text = productkey[i]; i++;
                txtIC2.Text = productkey[i]; i++;
                txtIC3.Text = productkey[i]; i++;
                txtIC4.Text = productkey[i];
            }
            catch
            {
                i = 0;
                txtIC1.Text = productkey[i].Substring(0, 4);
                txtIC2.Text = productkey[i].Substring(4, 4);
                txtIC3.Text = productkey[i].Substring(8, 4);
                txtIC4.Text = productkey[i].Substring(12,4);
               
            }

            textBox2.Text = (ss[6]); 
            try
            {
                num_no_mcahine.Value = Convert.ToInt32(ss[9]); 
            }
            catch { }
            try
            {
                num_no_of_days.Value = Convert.ToInt32(ss[10]); 
            }
            catch { }

        }

        private void button1_Click(object sender, EventArgs e)
        {
            string str = kgc.getProductID();
            txtPK1.Text = str.Substring(0, 4);
            txtPK2.Text = str.Substring(4, 4);
            txtPK3.Text = str.Substring(8, 4);
            txtPK4.Text = str.Substring(12, 4);
            button2.Enabled = true;

        }
        public void getAlphaNumeric()
        {
            Random rnd = new Random();
            int rndVal = rnd.Next(36);
            char ch;
            if (rndVal < 10)
                ch = Convert.ToChar(rndVal + '0');
            else
                ch = Convert.ToChar((rndVal - 10) + 'A');
        }


        public string getInstallationID()
        {
            string str3 = txtIC1.Text.ToString() + txtIC2.Text.ToString() + txtIC3.Text.ToString() + txtIC4.Text.ToString();
            return str3;
        }


        private void button2_Click(object sender, EventArgs e)
        {
            textBox2.Text = "";
            if (txtIC1.Text == "" || txtIC2.Text == "" || txtIC3.Text == "" || txtIC4.Text == "")
            {
                MessageBox.Show("Please Enter Customer Product Key");
            }
            else
            {
                try
                {
                    string ik = txtIC1.Text + txtIC2.Text + txtIC3.Text + txtIC4.Text; //ik  == System Product key
                    if (ik.Length != 16)
                    {
                        for (int i = ik.Length; i < 16; i++)
                            ik += '0';
                    }
                    string ikSt1 = ik.Substring(0, 4);
                    string ikSt2 = ik.Substring(4, 4);
                    string ikSt3 = ik.Substring(8, 4);
                    string ikSt4 = ik.Substring(12);
                    string ikStr1 = Convert.ToInt64(ikSt1, 16).ToString();
                    string ikStr2 = Convert.ToInt64(ikSt2, 16).ToString();
                    string ikStr3 = Convert.ToInt64(ikSt3, 16).ToString();
                    string ikStr4 = Convert.ToInt64(ikSt4, 16).ToString();

                    string pkStr1 = "0000";// txtPK1.Text.ToString();
                    string pkStr2 = "0000";//txtPK2.Text.ToString();
                    string pkStr3 = "0000";//txtPK3.Text.ToString();
                    string pkStr4 = "0000";//txtPK4.Text.ToString();
                    string pkst1 = "";
                    string pkst2 = "";
                    string pkst3 = "";
                    string pkst4 = "";
                    int p1 = 0;
                    foreach (char ch in pkStr1)
                    {
                        pkst1 = ((Int64)ch).ToString("d");
                        p1 += Convert.ToInt32(pkst1);
                    }
                    pkst1 = p1.ToString();
                    int p2 = 0;
                    foreach (char ch2 in pkStr2)
                    {
                        pkst2 = ((Int64)ch2).ToString("d");
                        p2 += Convert.ToInt32(pkst2);
                    }
                    pkst2 = p2.ToString();
                    int p3 = 0;
                    foreach (char ch3 in pkStr3)
                    {
                        pkst3 = ((Int64)ch3).ToString("d");
                        p3 += Convert.ToInt32(pkst3);
                    }
                    pkst3 = p3.ToString();
                    int p4 = 0;
                    foreach (char ch4 in pkStr4)
                    {
                        pkst4 = ((Int64)ch4).ToString("d");
                        p4 += Convert.ToInt32(pkst4);

                    }
                    pkst4 = p4.ToString();

                    Int64 pks1 = (Convert.ToInt64(pkst1) + Convert.ToInt64(ikStr1));
                    Int64 pks2 = (Convert.ToInt64(pkst2) + Convert.ToInt64(ikStr2));
                    Int64 pks3 = (Convert.ToInt64(pkst3) + Convert.ToInt64(ikStr3));
                    Int64 pks4 = (Convert.ToInt64(pkst4) + Convert.ToInt64(ikStr4));

                    string acStr = Convert.ToString(pks1, 16) + Convert.ToString(pks2, 16) + Convert.ToString(pks3, 16) + Convert.ToString(pks4, 16);

                    if (acStr.Length > 16)
                    {
                        acStr = acStr.Substring(0, 16);
                    }
                    if (acStr.Length < 16)
                    {
                        for (int i = acStr.Length; i < 16; i++)
                            acStr += '0';

                    }

                    txtAC1.Text = acStr.Substring(0, 4).ToUpper();
                    txtAC2.Text = acStr.Substring(4, 4).ToUpper();
                    txtAC3.Text = acStr.Substring(8, 4).ToUpper();
                    txtAC4.Text = acStr.Substring(12, 4).ToUpper();

                    string count1 = Convert.ToString(num_no_mcahine.Value);
                    string machineCount = Convert.ToString(Convert.ToInt64(count1), 16);
                    string i11 = machineCount;


                    for (int i = i11.Length; i < 4; i++)
                    {
                        if (i == 3)
                            i11 = "P" + i11.ToUpper();
                        else if (i == 2)
                            i11 = "M" + i11.ToUpper();
                        else if (i == 1)
                            i11 = "H" + i11.ToUpper();
                        else
                            i11 = "0" + i11.ToUpper();

                    }


                    txtAC5.Text = i11;

                    string count2 = Convert.ToString(num_no_of_days.Value);
                    string ValidityDays = Convert.ToString(Convert.ToInt64(count2), 16);
                    string i12 = ValidityDays.ToUpper();

                    for (int i = i12.Length; i < 4; i++)
                    {
                        if (i == 3)
                            i12 = "V" + i12.ToUpper();
                        else if (i == 2)
                            i12 = "Z" + i12.ToUpper();
                        else if (i == 1)
                            i12 = "H" + i12.ToUpper();
                        else
                            i12 = "0" + i12.ToUpper();
                    }


                    txtAC6.Text = i12;
                    string finalActKey = txtAC1.Text + "-" + txtAC2.Text + "-" + txtAC3.Text + "-" + txtAC4.Text + "-" + txtAC5.Text + "-" + txtAC6.Text;

                    textBox2.Text = (finalActKey);




                }
                catch (Exception e1)
                {
                    MessageBox.Show("Please Enter The Valid Installation Code", "Installation Code Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
       
        private void button3_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            if (rowId > 0)
            {
                Load_data();
            }
        }


        private void button4_Click(object sender, EventArgs e)
        {
            textBox2.Text = "";
            num_no_mcahine.Value = 1;
            num_no_of_days.Value = 60;
            txtIC1.Text = "";
            txtIC2.Text = "";
            txtIC3.Text = "";
            txtIC4.Text = "";

            txtAC1.Text = "";
            txtAC2.Text = "";
            txtAC3.Text = "";
            txtAC4.Text = "";
            txtAC5.Text = "";
            txtAC6.Text = "";
            txtCompanyAddress.Text = "";
            txtCompanyName.Text = "";
            txtCustomername.Text = "";
            txtEmailId.Text = "";
            txtUploadZipFile.Text = "";

        }

        private void btn_save_Click(object sender, EventArgs e)
        {
            if (rowId == 0)
            {
                if (txtCompanyAddress.Text == string.Empty || txtCompanyName.Text == string.Empty || txtEmailId.Text == string.Empty || txtCompanyAddress.Text == string.Empty)
                {
                    MessageBox.Show("Please Enter Customer Details");
                    return;
                }
                try
                {
                    string ik = txtIC1.Text + "-" + txtIC2.Text + "-" + txtIC3.Text + "-" + txtIC4.Text; //ik  == System Product key
                    string Field = "CustomerName,CompanyName,EmailID,CompanyAddress,SystemProductID,ActivationCode,DOC,DOM,Machines,Validity";
                    string queryVal = "'" + txtCustomername.Text + "','" + txtCompanyName.Text + "','" + txtEmailId.Text + "','" + txtCompanyAddress.Text + "','" + ik + "','" +( textBox2.Text) + "','" + DateTimeOffset.Now + "','" + DateTimeOffset.Now + "','" + num_no_mcahine.Value + "','" + num_no_of_days.Value + "'";
                    string insert_Data = "insert into CustomerLicense ( " + Field + ") VALUES (" + queryVal + ")";
                    sqlite.insertData(insert_Data);
                    this.Close();
                }
                catch (Exception e1)
                {
                    MessageBox.Show(e1.Message);
                }
            }
            else if(rowId > 0)
            {
                if (txtCompanyAddress.Text == string.Empty || txtCompanyName.Text == string.Empty || txtEmailId.Text == string.Empty || txtCompanyAddress.Text == string.Empty)
                {
                    MessageBox.Show("Please Enter Customer Details");
                    return;
                }
                try
                {
                    string ik = txtIC1.Text + "-" + txtIC2.Text + "-" + txtIC3.Text + "-" + txtIC4.Text; //ik  == System Product key
                    string Field = "CustomerName = '" + txtCustomername.Text + "',CompanyName='"+txtCompanyName.Text+"',EmailID = '" + txtEmailId.Text + "',CompanyAddress = '" + txtCompanyAddress.Text + "',SystemProductID='"+ik+"',ActivationCode = '" + (textBox2.Text) + "',DOM = '" + DateTimeOffset.Now + "',Machines = '" + num_no_mcahine.Value + "',Validity = '" + num_no_of_days.Value + "'";
                    string insert_Data = "update CustomerLicense set " + Field + " Where ID = '" + rowId +"'";
                    sqlite.insertData(insert_Data);
                    MessageBox.Show("License updated");
                    this.Close();
                }
                catch (Exception e1)
                {
                    MessageBox.Show(e1.Message);

                }
            }
        }



    }
}


