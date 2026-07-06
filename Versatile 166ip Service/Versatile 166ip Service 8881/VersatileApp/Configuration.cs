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
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Configuration;
using System.Xml;
using Versatile.Common;
using System.Security.Cryptography;
using System.Deployment.Application;
//using System.ServiceProcess;

namespace VersatileApp
{
    public partial class Configuration : Form
    {
        cpuIDClass cidc = new cpuIDClass();
        License lic = new License();
        string intialSetupId;
        string oldIp;
        int oldPort;
        string macaddress;
        string oldMySqlDatabaseName;
        string oldUsername;
        string oldpassword;
        string sqldb;
        string sqlip;
        string sqlport;
        string sqluser;
        string sqlpass;
        string PathDirectory = Path.GetDirectoryName(Application.ExecutablePath);
        int tabselectesindex = 0;
        MySqlDatabase mysql = new MySqlDatabase();
        SqlDatabase mssql = new SqlDatabase();
        string MySql_MasterDB_Connection_String = string.Empty;

        public Configuration()
        {
            InitializeComponent();
            this.TabControl.SelectedIndexChanged += tabControl_SelectedIndexChanged;
            oldIp = common.Decrypt(common.ReadUserSettingDefault("IpAddress").ToString());
            oldPort = Convert.ToInt32(common.Decrypt(common.ReadUserSettingDefault("PortNum").ToString()));
            intialSetupId = Properties.Settings.Default.instialSetup;
            oldMySqlDatabaseName = Properties.Settings.Default.DatabaseName;
            oldUsername = Properties.Settings.Default.DB_UN;
            oldpassword = Properties.Settings.Default.DB_PWD;
            loadPAnel();
            LoadAppSettings();
            TabControl.TabPages.Remove(sql);
            // TabControl.TabPages.Remove(License);
        }
        private void loadPAnel()
        {
            //panel_aboutsUs.Visible = false;
            //panel_commonSettings.Visible = false;
            //panel_registration.Visible = false;
            //panelsmssettings.Visible = false;
            ///panelsqlsettings.Visible = false;
        }
        private void LoadAppSettings()
        {
            IP_textBox.Text = common.Decrypt(common.ReadUserSettingDefault("IpAddress").ToString());
            Port_textBox.Text = common.Decrypt(common.ReadUserSettingDefault("PortNum").ToString());
            /*  txtsqlserver.Text = Decrypt(ReadUserSettingDefault("sqlserver").ToString());
              txtsqluser.Text = Decrypt(ReadUserSettingDefault("sqluser").ToString());
              txtsqlpass.Text = Decrypt(ReadUserSettingDefault("sqlpass").ToString());
              txtsqldb.Text = Decrypt(ReadUserSettingDefault("sqldb").ToString());
              txtsqlport.Text = Decrypt(ReadUserSettingDefault("sqlport").ToString());*/

              sqlip = common.Decrypt(common.ReadUserSettingDefault("sqlserver").ToString());
              sqluser = common.Decrypt(common.ReadUserSettingDefault("sqluser").ToString());
              sqlpass = common.Decrypt(common.ReadUserSettingDefault("sqlpass").ToString());
              sqldb = common.Decrypt(common.ReadUserSettingDefault("sqldb").ToString());
              sqlport = common.Decrypt(common.ReadUserSettingDefault("sqlport").ToString());
              macaddress= common.Decrypt(common.ReadUserSettingDefault("macid").ToString());
            /*txtsmsservername.Text = ReadUserSettingDefault("smsservername").ToString();
            txtsmsapikey.Text = ReadUserSettingDefault("smsapikey").ToString();
            txtsmsclientid.Text = ReadUserSettingDefault("smsclientid").ToString();
            txtsmshttplink.Text = ReadUserSettingDefault("smshttplink").ToString(); ;
            txtsmsmobilekey.Text = ReadUserSettingDefault("smsmobilekey").ToString();
            txtsmssenderid.Text = ReadUserSettingDefault("smssid").ToString();
            txtsmspassword.Text = ReadUserSettingDefault("smspass").ToString();
            txtsmsmsgkey.Text = ReadUserSettingDefault("smsmsgkey").ToString();
            txtsmsfooterkey.Text = ReadUserSettingDefault("smsfkey").ToString();*/
            //GetSqlserverConfigure();
            GetSmsserverConfigure();


        }
        private string GetSmsserverConfigure()
        {
            MySql_MasterDB_Connection_String = "SERVER="+sqlip+";PORT="+sqlport+";DATABASE="+sqldb+";username="+sqluser+";password="+sqlpass+";";

            string Query = "Select * From sms_alert";


            DataTable dt = mysql.MySql_GetDataTAble(Query, null, "COMMON", common.MySql_MasterDB_Connection_String);
            if (dt == null || dt.Rows.Count < 1)
            {
                txtsmsservername.Text = common.ReadUserSettingDefault("smsservername").ToString();
                txtsmsapikey.Text = common.ReadUserSettingDefault("smsapikey").ToString();
                txtsmsclientid.Text = common.ReadUserSettingDefault("smsclientid").ToString();
                txtsmshttplink.Text = common.ReadUserSettingDefault("smshttplink").ToString();
                txtsmsmobilekey.Text = common.ReadUserSettingDefault("smsmobilekey").ToString();
                txtsmssenderid.Text = common.ReadUserSettingDefault("smssid").ToString();
                txtsmspassword.Text = common.ReadUserSettingDefault("smspass").ToString();
                txtsmsmsgkey.Text = common.ReadUserSettingDefault("smsmsgkey").ToString();
                txtsmsfooterkey.Text = common.ReadUserSettingDefault("smsfkey").ToString();

                return "";
            }
            DataRow dr = dt.Rows[0];

            string smsservername = dr["smsservername"].ToString().Trim();
            string smshttplink = dr["smshttplink"].ToString().Trim();
            int smsenable = Convert.ToInt32(dr["smsenable"].ToString().Trim());
            string smsapikey = dr["smsapikey"].ToString().Trim();
            string smsclientid = dr["smsclientid"].ToString().Trim();
            string smsfkey = dr["smsfkey"].ToString().Trim();
            string smssid = dr["smssid"].ToString().Trim();
            string smspass = dr["smspass"].ToString().Trim();
            string smsmsg = dr["smsmsgkey"].ToString().Trim();
            string smsmobilekey= dr["smsmobilekey"].ToString().Trim();
            //if (smsenable != 1) return "";

            txtsmsservername.Text = smsservername;
            txtsmsapikey.Text = smsapikey;
            txtsmsclientid.Text = smsclientid;
            txtsmshttplink.Text = smshttplink;
            txtsmssenderid.Text = smssid;
            txtsmspassword.Text = smspass;
            txtsmsmsgkey.Text = smsmsg;
            txtsmsmobilekey.Text = smsmobilekey;
            txtsmsfooterkey.Text = smsfkey;


            /*txtsmsservername.Text = ReadUserSettingDefault("smsservername").ToString();
            txtsmsapikey.Text = ReadUserSettingDefault("smsapikey").ToString();
            txtsmsclientid.Text = ReadUserSettingDefault("smsclientid").ToString();
            txtsmshttplink.Text = ReadUserSettingDefault("smshttplink").ToString();
            txtsmsmobilekey.Text = ReadUserSettingDefault("smsmobilekey").ToString();
            txtsmssenderid.Text = ReadUserSettingDefault("smssid").ToString();
            txtsmspassword.Text = ReadUserSettingDefault("smspass").ToString();
            txtsmsmsgkey.Text = ReadUserSettingDefault("smsmsgkey").ToString();
            txtsmsfooterkey.Text = ReadUserSettingDefault("smsfkey").ToString();*/
            return "";
        }

        private string GetSqlserverConfigure()
        {
            MySql_MasterDB_Connection_String = "SERVER=" + txtsqlserver.Text + ";PORT=" + txtsqlport.Text + ";DATABASE=va_master;username=vscada;password=vscada600038";

            string Query = "Select * From sqlaccount";


            DataTable dt = mysql.MySql_GetDataTAble(Query, null, "COMMON", common.MySql_MasterDB_Connection_String);
            if (dt == null || dt.Rows.Count < 1)
            {
                txtsqlserver.Text = common.ReadUserSettingDefault("sqlserver").ToString();
                txtsqlport.Text = common.ReadUserSettingDefault("sqlport").ToString();
                txtsqluser.Text = common.ReadUserSettingDefault("sqluser").ToString();
                txtsqlpass.Text = common.ReadUserSettingDefault("sqlpass").ToString();
                txtsqldb.Text = common.ReadUserSettingDefault("sqldb").ToString();


                return "";
            }
            DataRow dr = dt.Rows[0];

            string sqlserverip = dr["sqlserverip"].ToString().Trim();
            string sqlport = dr["sqlport"].ToString().Trim();
            string sqluser = dr["sqluser"].ToString().Trim();
            string sqlpass = dr["sqlpass"].ToString().Trim();
            string sqldb = dr["sqldb"].ToString().Trim();

            txtsqlserver.Text = sqlserverip;
            txtsqlport.Text = sqlport;
            txtsqluser.Text = sqluser;
            txtsqlpass.Text = sqlpass;
            txtsqldb.Text = sqldb;
            return "";
        }

        private string SetSmsserverConfigure()
        {
            string SmsQuery = string.Empty;
            string SmsColumns = "smsservername, smshttplink, smsenable, smsapikey, smsclientid,smsmobilekey, smssid,smspass,smsmsgkey, smsfkey";
            //MySql_MasterDB_Connection_String = "SERVER=" + txtsqlserver.Text + ";PORT=" + txtsqlport.Text + ";DATABASE=va_master;username=vscada;password=vscada600038";
            MySql_MasterDB_Connection_String = "SERVER=" + sqlip + ";PORT=" + sqlport + ";DATABASE=" + sqldb + ";username=" + sqluser + ";password=" + sqlpass + ";";

            string Query = "Select * From sms_alert";


            DataTable dt = mysql.MySql_GetDataTAble(Query, null, "COMMON", common.MySql_MasterDB_Connection_String);
            if (dt == null || dt.Rows.Count < 1)
            {
                SmsQuery= "insert into sms_alert(" + SmsColumns + ") VALUES ('"+txtsmsservername.Text+"','"+txtsmshttplink.Text + "','1','"+txtsmsapikey.Text + "','"+txtsmsclientid.Text + "','"+txtsmsmobilekey.Text+"','"+txtsmssenderid.Text + "','"+txtsmspassword.Text + "','"+txtsmsmsgkey.Text + "','"+txtsmsfooterkey.Text +"')";
            }
            else
            {
                SmsQuery = "update sms_alert set smsservername='" + txtsmsservername.Text + "',smshttplink='" + txtsmshttplink.Text + "',smsenable='1',smsapikey='" + txtsmsapikey.Text + "',smsclientid='" + txtsmsclientid.Text + "',smsmobilekey='"+txtsmsmobilekey.Text+"',smssid='" + txtsmssenderid.Text + "',smspass='" + txtsmspassword.Text + "',smsmsgkey='" + txtsmsmsgkey.Text + "',smsfkey='" + txtsmsfooterkey.Text + "'"; 
                    }

            if (mysql.MySql_insertData(SmsQuery, MySql_MasterDB_Connection_String) == false)
            {
                //ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "ER", "COMMON");
            }
            return "";


        }
        private string SetsqlserverConfigure()
        {
            string SqlQuery = string.Empty;
            string SqlColumns = "sqlserverip, sqlport, sqluser, sqlpass, sqldb";
            MySql_MasterDB_Connection_String = "SERVER=" + txtsqlserver.Text + ";PORT=" + txtsqlport.Text + ";DATABASE=va_master;username=vscada;password=vscada600038";

            string Query = "Select * From sqlaccount";


            DataTable dt = mysql.MySql_GetDataTAble(Query, null, "COMMON", common.MySql_MasterDB_Connection_String);
            if (dt == null || dt.Rows.Count < 1)
            {
                SqlQuery = "insert into sqlaccount(" + SqlColumns + ") VALUES ('" + txtsqlserver.Text + "','" + txtsqlport.Text + "','" + txtsqluser.Text + "','" + txtsqlpass.Text + "','" + txtsqldb.Text + "')";
            }
            else
            {
                SqlQuery = "update sqlaccount set sqlserverip='" + txtsqlserver.Text + "',sqlport='" + txtsqlport.Text + "',sqluser='" + txtsqluser.Text + "',sqlpass='" + txtsqlpass.Text + "',sqldb='" + txtsqldb.Text + "'";
            }

            if (mysql.MySql_insertData(SqlQuery, MySql_MasterDB_Connection_String) == false)
            {
                //ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "ER", "COMMON");
            }
            return "";


        }
        private void checkPreviousLicense()
        {

            try
            {
                if (intialSetupId == "$1$")
                {
                    String FilePath = PathDirectory + @"\License.vlic";
                    if (System.IO.File.Exists(FilePath))
                    {
                        System.IO.File.Delete(FilePath);
                    }
                    string FileName = "VersatileApp.exe.config";
                    string path = Path.GetDirectoryName(Application.ExecutablePath);
                    string text = File.ReadAllText(path + "\\" + FileName);
                    text = text.Replace(intialSetupId, "$0$");
                    File.WriteAllText(FileName, text);
                    intialSetupId = Properties.Settings.Default.instialSetup;
                }
            }
            catch (Exception error)
            {
                // MessageBox.Show("Error Message:" + "\r\n" + error.Message + "\r\n\r\n" + "Excepiton Error:" + "\r\n" + error.StackTrace);// + "\r\n" + error.ToString());
            }
        }
        private void Configuration_Load(object sender, EventArgs e)
        {
            checkPreviousLicense();
           // lbl_machine.Text = "License Not updated";
            lbl_Valdity.Text = "License Not updated";
            lbl_licensedate.Text = "License Not updated";
            String FilePath = PathDirectory + @"\License.vlic";
            if (System.IO.File.Exists(FilePath))
            {

                setupDetails();
            }
            else
            {
                LicenseValidity.popunitifier("License not upload", "Versatile Software - License");
            }
            //panel_commonSettings.Parent = this;
            //panelsmssettings.Parent = this;
            //panelsqlsettings.Parent = this;
            btnnext.Parent = this;
            btnback.Parent = this;
            submit_btn.Parent = this;
            loadPAnel();
            panel_aboutsUs.Visible = true;
            panel_aboutsUs.BringToFront();


            loadPAnel();
            //        panel_commonSettings.Visible = true;
            //      panel_commonSettings.BringToFront();

            btnback.Visible = true;
            btnnext.Visible = true;

            IP_textBox.Text = oldIp;


            Port_textBox.Text = oldPort.ToString();
            if (oldMySqlDatabaseName == "$MysqlDbName$")
            {
                Sql_radioButton1.Checked = false;
                MySql_radioButton2.Checked = false;
            }
            else
            {
                string DBtype = oldMySqlDatabaseName.Split('$')[1];
                if (DBtype == "MYSQL")
                {
                    Sql_radioButton1.Checked = false;
                    MySql_radioButton2.Checked = true;
                }
                else if (DBtype == "SQL")
                {
                    Sql_radioButton1.Checked = true;
                    MySql_radioButton2.Checked = false;
                }
            }
            //if (oldMySqlDatabaseName == "$MysqlDbName$" || oldMySqlDatabaseName == "$#EMPTY#$")
            //{
            //    txt_MysqlDatabaseName.Text = "";
            //}
            //else
            //{
            //    txt_MysqlDatabaseName.Text = oldMySqlDatabaseName.Split('$')[1]; ;
            //}
            if (oldUsername == "$UN$")
            {
                Username_textBox1.Text = "";
            }
            else
            {
                Username_textBox1.Text = oldUsername.Split('$')[1]; ;
            }

            if (oldpassword == "$PWD$")
            {
                Password_textBox2.Text = "";
            }
            else
            {
                Password_textBox2.Text = oldpassword.Split('$')[1]; ;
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


        private void tsp_systemid_Click(object sender, EventArgs e)
        {
            loadPAnel();
            lbl_systemID.Text = cidc.getPCMACKADDRESS();
            lbl_systemID.Text = cidc.getallPCMACKADDRESS(macaddress);
            //panel_registration.Visible = true;
            //panel_registration.BringToFront();

            String FilePath = PathDirectory + @"\License.vlic";
            if (System.IO.File.Exists(FilePath))
            {
                setupDetails();
            }
            else
            {

               // lbl_machine.Text = "License Not updated";
                lbl_Valdity.Text = "License Not updated";
                lbl_licensedate.Text = "License Not updated";
                txtAC1.Text = "License Not updated";
            }


        }

        private bool ValidateLicense(string strActivationKey)
        {
            if (strActivationKey == "")
            {
                MessageBox.Show("Please Enter Your Activation Code", "Error", MessageBoxButtons.OK);
                return false;
            }



            string[] ik = lbl_systemID.Text.Split('-');
            string ikSt1 = ik[0];
            string ikSt2 = ik[1];
            string ikSt3 = ik[2];
            string ikSt4 = ik[3];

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

            string txtAC1_Text = acStr.Substring(0, 4).ToUpper();
            string txtAC2_Text = acStr.Substring(4, 4).ToUpper();
            string txtAC3_Text = acStr.Substring(8, 4).ToUpper();
            string txtAC4_Text = acStr.Substring(12, 4).ToUpper();

            string[] splitACTK = strActivationKey.Split('-');
            if (splitACTK.Count() == 6)
            {
                if (txtAC1_Text == splitACTK[0] && txtAC2_Text == splitACTK[1] && txtAC3_Text == splitACTK[2] && txtAC4_Text == splitACTK[3])
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
            else
            {
                return false;
            }
        }

        private void btnActivate_Click(object sender, EventArgs e)
        {
            txtAC1.Text = "";
            OpenFileDialog openFileDialog1 = new OpenFileDialog();
            openFileDialog1.Filter = "Activation Key[versatile scada] (*.vlkey) |*.vlkey";


            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                string filename = openFileDialog1.FileName;
                txtAC1.Text = filename;
                string ext = Path.GetExtension(filename);
                if (ext == ".vlkey")
                {
                    XMLEncryptor enc = new XMLEncryptor("Versa", "Versa");
                    DataSet ds1 = enc.ReadEncryptedXML(filename);
                    DataRow dr1 = ds1.Tables[0].Rows[0];
                    string strActivationKey = dr1[3].ToString();
                    int machineCount = Convert.ToInt32(dr1[4].ToString());
                    bool test = ValidateLicense(strActivationKey);
                    if (ValidateLicense(strActivationKey) == true && dr1[2].ToString().Trim() == lbl_systemID.Text.Trim())
                    {
                        string licensefilename = openFileDialog1.SafeFileName;
                        String FilePath = PathDirectory + @"\License.vlic";
                        if (!System.IO.File.Exists(FilePath))
                        {
                            lic.CreateLicesne(PathDirectory, strActivationKey, lbl_systemID.Text, DateTime.Now, licensefilename);
                            MessageBox.Show("License Updated");
                            setupDetails();
                            strActivationKey = "";
                        }
                        else
                        {
                            //setupDetails();
                            DataSet ds = new DataSet();
                            ds = enc.ReadEncryptedXML(FilePath);//
                            DataRow dr = ds.Tables[0].Rows[0];

                            string OldLicenseName = dr["LicenseFileName"].ToString();
                            if (OldLicenseName != licensefilename)
                            {

                                DateTime InstalledDate = Convert.ToDateTime(dr["DOI"]);
                                DateTime ModifiedDate;
                                try
                                {
                                    ModifiedDate = Convert.ToDateTime(dr["DOM"]);
                                }
                                catch
                                {
                                    ModifiedDate = InstalledDate;
                                }

                                int OldValidityDate = Convert.ToInt32(dr["Validity"]);
                                int OldTotalMachines = Convert.ToInt32(dr["TotalMachine"]);
                                DateTime ExpireDate;
                                if (InstalledDate.Date == ModifiedDate.Date)
                                {
                                    ExpireDate = InstalledDate.AddDays(Convert.ToInt32(dr["Validity"]));
                                }
                                else
                                {
                                    ExpireDate = ModifiedDate.AddDays(Convert.ToInt32(dr["Validity"]));
                                }

                                double Diff = (ExpireDate.Date - DateTime.Now.Date).TotalDays;

                                if (dr["ActivationKey"].ToString().Trim() != strActivationKey.Trim())
                                {
                                    string[] splitOld = (dr["ActivationKey"].ToString().Trim()).Split('-');
                                    string[] splitNew = (strActivationKey.Trim()).Split('-');

                                }
                                if (machineCount < OldTotalMachines)
                                {
                                    DialogResult dg = MessageBox.Show("Preivious License machine count is lesser than the new licesne machine count", "", MessageBoxButtons.OKCancel);
                                    if (dg == DialogResult.Cancel)
                                    {
                                        txtAC1.Text = "";
                                        return;

                                    }

                                }
                                lic.UpdateLicense(PathDirectory, strActivationKey, lbl_systemID.Text, InstalledDate, DateTime.Now, Convert.ToInt32(Diff), licensefilename);
                                MessageBox.Show("License Updated");
                                setupDetails();
                                strActivationKey = "";


                            }
                            else
                            {
                                MessageBox.Show("License key already exist");
                                txtAC1.Text = "";
                            }
                        }
                    }
                }
                else
                {
                    MessageBox.Show("Invalid License key");
                }
            }
        }
        private void setupDetails()
        {
           // lbl_machine.Text = "License Not updated";
            lbl_Valdity.Text = "License Not updated";
            lbl_licensedate.Text = "License Not updated";
            txtAC1.Text = "License Not updated";
            try
            {
                DataSet ds = new DataSet();
                string FilePath = PathDirectory + @"\License.vlic";
                XMLEncryptor enc = new XMLEncryptor("Versa", "Versa");
                // ds = enc.ReadEncryptedXML(openFileDialog1.FileName);
                ds = enc.ReadEncryptedXML(FilePath);//
                DataRow dr = ds.Tables[0].Rows[0];
                DateTime InstalledDate = Convert.ToDateTime(dr["DOI"]);
                DateTime ModifiedDate;
                try
                {
                    ModifiedDate = Convert.ToDateTime(dr["DOM"]);
                }
                catch
                {
                    ModifiedDate = InstalledDate;
                }
                DateTime ExpireDate;
                if (InstalledDate.Date == ModifiedDate.Date)
                {
                    lbl_licensedate.Text = InstalledDate.Date.ToString("dd-MM-yyyy");
                    ExpireDate = InstalledDate.AddDays(Convert.ToInt32(dr["Validity"]));
                }
                else
                {
                    lbl_licensedate.Text = ModifiedDate.Date.ToString("dd-MM-yyyy");
                    ExpireDate = ModifiedDate.AddDays(Convert.ToInt32(dr["Validity"]));
                }

                double Diff = (ExpireDate.Date - DateTime.Now.Date).TotalDays;
                if (Diff <= Convert.ToInt32(dr["Validity"]))
                {
                   // lbl_machine.Text = dr["TotalMachine"].ToString();
                    if (Diff > 0)
                    {
                        lbl_Valdity.Text = "Expired in " + Diff + " days";// +dr["Validity"].ToString();
                        if (Diff <= 30)
                        {
                            LicenseValidity.popunitifier(lbl_Valdity.Text, "Versatile Software - License");
                        }
                    }
                    else
                    {
                        lbl_Valdity.Text = "License Expired";
                        LicenseValidity.popunitifier(lbl_Valdity.Text, "Versatile Software - License");
                    }
                    txtAC1.Text = dr["LicenseFileName"].ToString();
                }
                else
                {
                    MessageBox.Show("Software will be close due to mismatch date");
                    LicenseValidity.popunitifier("Software will be close due to mismatch date", "Versatile Software - License");
                    Application.Exit();
                }

            }
            catch { }
        }
        private void tsp_about_Click(object sender, EventArgs e)
        {

            loadPAnel();

            panel_aboutsUs.Visible = true;
            panel_aboutsUs.BringToFront();

            lbl_systemID.Text = cidc.getPCMACKADDRESS();
            lbl_systemID.Text = cidc.getallPCMACKADDRESS(macaddress);

        }

        /// <summary>
        /// Configurat Settings Ip And Server Port
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void tsp_settings_Click(object sender, EventArgs e)
        {
            if (LicenseValidity.CheckLicense() == true)
            {
                loadPAnel();
                //        panel_commonSettings.Visible = true;
                //      panel_commonSettings.BringToFront();

                btnback.Visible = true;
                btnnext.Visible = true;

                IP_textBox.Text = oldIp;


                Port_textBox.Text = oldPort.ToString();
                if (oldMySqlDatabaseName == "$MysqlDbName$")
                {
                    Sql_radioButton1.Checked = false;
                    MySql_radioButton2.Checked = false;
                }
                else
                {
                    string DBtype = oldMySqlDatabaseName.Split('$')[1];
                    if (DBtype == "MYSQL")
                    {
                        Sql_radioButton1.Checked = false;
                        MySql_radioButton2.Checked = true;
                    }
                    else if (DBtype == "SQL")
                    {
                        Sql_radioButton1.Checked = true;
                        MySql_radioButton2.Checked = false;
                    }
                }
                //if (oldMySqlDatabaseName == "$MysqlDbName$" || oldMySqlDatabaseName == "$#EMPTY#$")
                //{
                //    txt_MysqlDatabaseName.Text = "";
                //}
                //else
                //{
                //    txt_MysqlDatabaseName.Text = oldMySqlDatabaseName.Split('$')[1]; ;
                //}
                if (oldUsername == "$UN$")
                {
                    Username_textBox1.Text = "";
                }
                else
                {
                    Username_textBox1.Text = oldUsername.Split('$')[1]; ;
                }

                if (oldpassword == "$PWD$")
                {
                    Password_textBox2.Text = "";
                }
                else
                {
                    Password_textBox2.Text = oldpassword.Split('$')[1]; ;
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
        }
        private void submit_btn_Click(object sender, EventArgs e)
        {
            //$MysqlDbName$
            if (LicenseValidity.CheckLicense() == true)
            {
                if ((IP_textBox.Text == string.Empty || Port_textBox.Text == string.Empty) || (IP_textBox.Text == "0" || Port_textBox.Text == "0"))
                {
                    MessageBox.Show("All fields are required to be filled"); return;
                }
                if (txt_MysqlDatabaseName.Text.Trim() == string.Empty || txt_MysqlDatabaseName.Text.Trim() == "")
                {
                    //MessageBox.Show("Fill MySql Databse name in the textbox"); 

                    //return;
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

                    string DbType = (Sql_radioButton1.Checked == true ? "SQL" : "MYSQL");
                    string username = (Username_textBox1.Text == string.Empty ? "$UN$" : Username_textBox1.Text);
                    string Password = (Password_textBox2.Text == string.Empty ? "$PWD$" : Password_textBox2.Text);

                    common.SaveUserSettingDefault("IpAddress",common.encrypt(IP_textBox.Text));
                    common.SaveUserSettingDefault("PortNum", common.encrypt(Port_textBox.Text));
                    /*SaveUserSettingDefault("sqlserver", encrypt(txtsqlserver.Text));
                    SaveUserSettingDefault("sqluser", encrypt(txtsqluser.Text));
                    SaveUserSettingDefault("sqlpass", encrypt(txtsqlpass.Text));
                    SaveUserSettingDefault("sqldb", encrypt(txtsqldb.Text));
                    SaveUserSettingDefault("sqlport", encrypt(txtsqlport.Text));*/
                    /*SaveUserSettingDefault("smsservername", txtsmsservername.Text);
                    SaveUserSettingDefault("smshttplink", txtsmshttplink.Text);
                    SaveUserSettingDefault("smsapikey", txtsmsapikey.Text);
                    SaveUserSettingDefault("smsclientid", txtsmsclientid.Text);
                    SaveUserSettingDefault("smsmobilekey", txtsmsmobilekey.Text);
                    SaveUserSettingDefault("smssid", txtsmssenderid.Text);
                    SaveUserSettingDefault("smspass", txtsmspassword.Text);
                    SaveUserSettingDefault("smsmsgkey", txtsmsmsgkey.Text);
                    SaveUserSettingDefault("smsfkey", txtsmsfooterkey.Text);*/

                    // SetsqlserverConfigure();
                     SetSmsserverConfigure();
                    /*VersatileGPRSScada.Properties.Settings.Default.IpAddress = IP_textBox.Text;
                    VersatileGPRSScada.Properties.Settings.Default.PortNum = Convert.ToInt32(Port_textBox.Text);
                    VersatileGPRSScada.Properties.Settings.Default.sqlserver = txtsqlserver.Text;
                    VersatileGPRSScada.Properties.Settings.Default.sqluser = txtsqluser.Text;
                    VersatileGPRSScada.Properties.Settings.Default.sqlpass = txtsqlpass.Text;
                    VersatileGPRSScada.Properties.Settings.Default.sqldb = txtsqldb.Text;
                    VersatileGPRSScada.Properties.Settings.Default.sqlport = Convert.ToInt32(txtsqlport.Text);
                    VersatileGPRSScada.Properties.Settings.Default.smsservername = txtsmsservername.Text;
                    VersatileGPRSScada.Properties.Settings.Default.smshttplink = txtsmshttplink.Text;
                    VersatileGPRSScada.Properties.Settings.Default.smsapikey = txtsmsapikey.Text;
                    VersatileGPRSScada.Properties.Settings.Default.smsclientid = txtsmsclientid.Text;
                    VersatileGPRSScada.Properties.Settings.Default.smssid = txtsmssenderid.Text;
                    VersatileGPRSScada.Properties.Settings.Default.smspass = txtsmspassword.Text;
                    VersatileGPRSScada.Properties.Settings.Default.smsmsg = txtsmsmsgheader.Text;
                    VersatileGPRSScada.Properties.Settings.Default.smsfkey = txtsmsfooterkey.Text;
                    VersatileGPRSScada.Properties.Settings.Default.Save();*/


                    /*text = text.Replace(oldIp, "$" + IP_textBox.Text + "$");
                    text = text.Replace(oldPort, "$" + Port_textBox.Text + "$");
                    if (smsserver != "$SMSSERVER$")
                    {
                        text = text.Replace(oldsmsserver, "$" + smsserver + "$");
                    }*/

                    if (Sql_radioButton1.Checked == true || MySql_radioButton2.Checked == true)
                    {

                        text = text.Replace(oldMySqlDatabaseName, "$" + DbType + "$");
                        if (username != "$UN$")
                        {
                            text = text.Replace(oldUsername, "$" + username + "$");
                        }
                        if (Password != "$PWD$")
                        {
                            text = text.Replace(oldpassword, "$" + Password + "$");
                        }
                    }
                    else
                    {
                        text = text.Replace(oldMySqlDatabaseName, "$" + "MysqlDbName" + "$");
                        if (username != "$UN$")
                        {
                            text = text.Replace(oldUsername, "$" + username + "$");
                        }
                        if (Password != "$PWD$")
                        {
                            text = text.Replace(oldpassword, "$" + Password + "$");
                        }
                    }

                    //   StartService();
                    //File.WriteAllText(FileName, text);
                    MessageBox.Show("Successfully Updated. Restart the PC");
                    this.Close();
                }
                catch (Exception error)
                {
                    MessageBox.Show("Error Message:" + "\r\n" + error.Message + "\r\n\r\n" + "Excepiton Error:" + "\r\n" + error.StackTrace);// + "\r\n" + error.ToString());
                }
            }
            else
            {
                MessageBox.Show("License error. Please contact the administrator");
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

        private void label22_Click(object sender, EventArgs e)
        {

        }
        public string Left(string str, int length)
        {
            if (str == null)
                return str;
            return str.Substring(0, Math.Min(Math.Max(0, length), str.Length));
        }
        public string Left(string str)
        {
            if (str == null)
                return str;
            return str.Substring(0, Math.Min(Math.Max(0, 20), str.Length));
        }
        private void btnback_Click(object sender, EventArgs e)
        {
            // loadPAnel();
            if (tabselectesindex == 0)
                tabselectesindex = 1;
            tabselectesindex--;
            TabControl.SelectedIndex = tabselectesindex;
            //  MessageBox.Show(Left("Pause : Untwisting  test".Trim()));
         /*   try
            {
                string datestr = "13-11-19";
                if (datestr.IndexOf('-') != -1)
                {
                    datestr = "20" + datestr.Trim().Split('-')[2] + "-" + datestr.Trim().Split('-')[1] + "-" + datestr.Trim().Split('-')[0];
                }
                else
                {
                    if (datestr != "")
                    {
                       // datestr = datestr.Split('-')[2].Trim() + "-" + datestr.Split('-')[1].Trim() + "-" + datestr.Split('-')[0].Trim();
                        MessageBox.Show(datestr.ToString());
                        datestr = Convert.ToDateTime(datestr.Trim()).ToString("yyyy-MM-dd");
                    }
                }
                MessageBox.Show(datestr.ToString());
            }
            catch(Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }*/
            /*  string exeFileName = System.Reflection.Assembly.GetExecutingAssembly().Location;
              var configFile = ConfigurationManager.OpenExeConfiguration(exeFileName);*/

            //  MessageBox.Show(configFile.GetSectionGroup("userSettings").Sections.Get(0).ToString());
            //var customConfigSection = (customConfigSection)configFile.GetSection("test1");
            //var oldValue = customConfigSection.Key1;

            //  customConfigSection.Key1 = "newValue";
            //configFile.Save();

            //MessageBox.Show(exeFileName);
            /*System.Configuration.Configuration objConfig;
            objConfig = ConfigurationManager.OpenExeConfiguration(System.Configuration.ConfigurationUserLevel.PerUserRoamingAndLocal);
            string sFolderPath = objConfig.FilePath;

            MessageBox.Show(sFolderPath);*/

        }
        /*object ReadUserSettingDefault(string Name)
        {
            var configLocation = new ExeConfigurationFileMap();
            configLocation.ExeConfigFilename = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VersatileApp.exe.config");
            var exeConfig = ConfigurationManager.OpenMappedExeConfiguration(configLocation, ConfigurationUserLevel.None);

            ConfigurationSectionGroup userSettings = exeConfig.SectionGroups[@"userSettings"];
            var settingsSection = userSettings.Sections["VersatileApp.Properties.Settings"] as ClientSettingsSection;
            return settingsSection.Settings.Get(Name).Value.ValueXml.InnerText;
        }

        void SaveUserSettingDefault(string settingName, object settingValue)
        {
            var configLocation = new ExeConfigurationFileMap();
            configLocation.ExeConfigFilename = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VersatileApp.exe.config");
            System.Configuration.Configuration config = ConfigurationManager.OpenMappedExeConfiguration(configLocation, ConfigurationUserLevel.None);

            // find section group
            ConfigurationSectionGroup group = config.SectionGroups[@"userSettings"];
            if (group == null) return;

            // find client section
            ClientSettingsSection clientSection = group.Sections["VersatileApp.Properties.Settings"] as ClientSettingsSection;
            if (clientSection == null) return;

            // find setting element
            SettingElement settingElement = null;
            foreach (SettingElement s in clientSection.Settings)
            {
                if (s.Name == settingName)
                {
                    settingElement = s;
                    break;
                }
            }
            if (settingElement == null) return;

            // remove the current value
            clientSection.Settings.Remove(settingElement);

            // change the value
            settingElement.Value.ValueXml.InnerText = settingValue.ToString();

            // add the setting
            clientSection.Settings.Add(settingElement);

            // save changes
            config.Save(ConfigurationSaveMode.Full);
        }*/

        private void btnnext_Click(object sender, EventArgs e)
        {
            //loadPAnel();
            tabselectesindex++;
            if (tabselectesindex >= 3)
                tabselectesindex = 3;
            TabControl.SelectedIndex = tabselectesindex;

            // SaveUserSettingDefault("sqlpass",Decrypt(ReadUserSettingDefault("sqlpass").ToString()));

        }
        private void btnnext2_Click(object sender, EventArgs e)
        {
            loadPAnel();

        }

        private void btnback3_Click(object sender, EventArgs e)
        {
            loadPAnel();

        }

        private void btnback2_Click(object sender, EventArgs e)
        {
            loadPAnel();

        }

        private void tabControl_SelectedIndexChanged(Object sender, EventArgs e)
        {

            // MessageBox.Show("You are in the TabControl.SelectedIndexChanged event.");
            if (TabControl.SelectedIndex == 3)
            {
                loadPAnel();
                lbl_systemID.Text = cidc.getPCMACKADDRESS();
                lbl_systemID.Text = cidc.getallPCMACKADDRESS(macaddress);
                
                //panel_registration.Visible = true;
                //panel_registration.BringToFront();

                String FilePath = PathDirectory + @"\License.vlic";
                if (System.IO.File.Exists(FilePath))
                {
                    setupDetails();
                }
                else
                {

                   // lbl_machine.Text = "License Not updated";
                    lbl_Valdity.Text = "License Not updated";
                    lbl_licensedate.Text = "License Not updated";
                    txtAC1.Text = "License Not updated";
                }

            }
        }

       /* public string encrypt(string encryptString)
        {
            string EncryptionKey = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            byte[] clearBytes = Encoding.Unicode.GetBytes(encryptString);
            using (Aes encryptor = Aes.Create())
            {
                Rfc2898DeriveBytes pdb = new Rfc2898DeriveBytes(EncryptionKey, new byte[] {
            0x49, 0x76, 0x61, 0x6e, 0x20, 0x4d, 0x65, 0x64, 0x76, 0x65, 0x64, 0x65, 0x76
        });
                encryptor.Key = pdb.GetBytes(32);
                encryptor.IV = pdb.GetBytes(16);
                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(ms, encryptor.CreateEncryptor(), CryptoStreamMode.Write))
                    {
                        cs.Write(clearBytes, 0, clearBytes.Length);
                        cs.Close();
                    }
                    encryptString = Convert.ToBase64String(ms.ToArray());
                }
            }
            return encryptString;
        }

        public string Decrypt(string cipherText)
        {
            string EncryptionKey = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            cipherText = cipherText.Replace(" ", "+");
            byte[] cipherBytes = Convert.FromBase64String(cipherText);
            using (Aes encryptor = Aes.Create())
            {
                Rfc2898DeriveBytes pdb = new Rfc2898DeriveBytes(EncryptionKey, new byte[] {
            0x49, 0x76, 0x61, 0x6e, 0x20, 0x4d, 0x65, 0x64, 0x76, 0x65, 0x64, 0x65, 0x76
        });
                encryptor.Key = pdb.GetBytes(32);
                encryptor.IV = pdb.GetBytes(16);
                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(ms, encryptor.CreateDecryptor(), CryptoStreamMode.Write))
                    {
                        cs.Write(cipherBytes, 0, cipherBytes.Length);
                        cs.Close();
                    }
                    cipherText = Encoding.Unicode.GetString(ms.ToArray());
                }
            }
            return cipherText;
        }*/

        /*private void StartService()
        {
            ServiceController sc = new ServiceController("VersatileGPRSScada");
            if (LicenseValidity.CheckLicense() == true)
            {

                if (sc.Status != ServiceControllerStatus.Running)
                {
                   //@@ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, "Found Initial Service is not running @ " + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss"), "OK", "SERVICE");
                    try
                    {
                        sc.Start();
                        sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromMilliseconds(5000));
                       //@@ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, "Inital Service Again Started @ " + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss"), "OK", "SERVICE");
                    }
                    catch (Exception e)
                    {

                       //@@ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, "1: " + e.Message + ":" + e.StackTrace, "ER", "SERVICE");
                    }

                }               
            }
            else
            {
                if (sc.Status != ServiceControllerStatus.Stopped)
                {
                    sc.Stop();
                    sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromMilliseconds(1500));
                }
            }

        }*/


    }
}
