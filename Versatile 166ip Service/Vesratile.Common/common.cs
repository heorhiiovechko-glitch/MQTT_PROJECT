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
using System.Configuration;
using System.IO;
using System.Security.Cryptography;

namespace Versatile.Common
{
    public class common
    {
        //public static string MySql_MasterDB_Connection_String = "SERVER=localhost;DATABASE=va_master;username=vscada;password=vscada600038";


        /*public static string sqlserver = string.Empty;
        public static string sqldb = string.Empty;
        public static string username = string.Empty;
        public static string password = string.Empty;
        public static string sqlport = string.Empty;*/

        /*public static string smsservername = string.Empty;
        public static string smshttplink = string.Empty;
        public static string smsapikey = string.Empty;
        public static string smsclientid = string.Empty;
        public static string smsmobilekey = string.Empty;
        public static string smsmsgkey = string.Empty;
        public static string smssid = string.Empty;
        public static string smspass = string.Empty;
        public static string smsfkey = string.Empty;*/


        public static string sqlserver = Decrypt(ReadUserSettingDefault("sqlserver").ToString());
        public static string sqlport = Decrypt(ReadUserSettingDefault("sqlport").ToString());
        public static string username = Decrypt(ReadUserSettingDefault("sqluser").ToString());
        public static string password = Decrypt(ReadUserSettingDefault("sqlpass").ToString());
        public static string sqldb = Decrypt(ReadUserSettingDefault("sqldb").ToString());
        public static string smsservername = ReadUserSettingDefault("smsservername").ToString();
        public static string smsapikey = ReadUserSettingDefault("smsapikey").ToString();
        public static string smsclientid = ReadUserSettingDefault("smsclientid").ToString();
        public static string smshttplink = ReadUserSettingDefault("smshttplink").ToString();
        public static string smsmobilekey = ReadUserSettingDefault("smsmobilekey").ToString();
        public static string smssid = ReadUserSettingDefault("smssid").ToString();
        public static string smspass = ReadUserSettingDefault("smspass").ToString();
        public static string smsmsgkey = ReadUserSettingDefault("smsmsgkey").ToString();
        public static string smsfkey = ReadUserSettingDefault("smsfkey").ToString();

        //public static MySqlDatabase mysql = new MySqlDatabase();
        //public static SqlDatabase mssql = new SqlDatabase();
        public static string MySql_MasterDB_Connection_String = Getsqlcreditials();
        public static string IpTable_Filed = "IMEI, IP_Address, Date_Of_Listener, Date_Stamp_IP, Date_Stamp_Data, Valid_Pkt, Error_Pkt";
        public static string Device_Field = "Device_Index, Device_Index as UID,IMEI, Account_ID, Parent_ID,Format_Type, HTSC_No, Device_Name, LOC_No, WEG_No, Connect_Feeder, Pocket_Length, Device_Order, SF_No,Site_Location,  State, db_name,Phone_No_1,Phone_No_2,Phone_No_3,Phone_No_4,Phone_No_5,Phone_No_6,Phone_No_7,Region";

        /*public common()
        {

            GetSqlserverConfigure();
            GetSmsserverConfigure();

        }*/
        public static string LocalIPAddress()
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
        /*public static string GetSmsserverConfigure()
        {
            /* MySql_MasterDB_Connection_String = "SERVER=" + sqlserver + ";PORT=" + sqlport + ";DATABASE=va_master;username=vscada;password=vscada600038";

             string Query = "Select * From sms_alert";


             DataTable dt = mysql.MySql_GetDataTAble(Query, null, "COMMON", common.MySql_MasterDB_Connection_String);
             if (dt == null || dt.Rows.Count < 1)
             {

                 common.smsservername = ReadUserSettingDefault("smsservername").ToString();
                 common.smsapikey = ReadUserSettingDefault("smsapikey").ToString();
                 common.smsclientid = ReadUserSettingDefault("smsclientid").ToString();
                 common.smshttplink = ReadUserSettingDefault("smshttplink").ToString();
                 common.smsmobilekey = ReadUserSettingDefault("smsmobilekey").ToString();
                 common.smssid = ReadUserSettingDefault("smssid").ToString();
                 common.smspass = ReadUserSettingDefault("smspass").ToString();
                 common.smsmsgkey = ReadUserSettingDefault("smsmsgkey").ToString();
                 common.smsfkey = ReadUserSettingDefault("smsfkey").ToString();
              //   ActionLog_db.Log("", EventLog_db.LoadInDatabase, "gete " + common.smsservername + common.smsapikey + common.smsclientid + common.smshttplink + common.smssid + common.smspass + common.smsmsgkey + common.smsmobilekey + common.smsfkey, "ER", "COMMON");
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
             string smsmobilekey = dr["smsmobilekey"].ToString().Trim();
             //if (smsenable != 1) return "";

             common.smsservername = smsservername;
             common.smsapikey= smsapikey;
             common.smsclientid = smsclientid;
             common.smshttplink = smshttplink;
             common.smssid = smssid;
             common.smspass = smspass;
             common.smsmsgkey = smsmsg;
             common.smsmobilekey = smsmobilekey;
             common.smsfkey = smsfkey;
             //ActionLog_db.Log("", EventLog_db.LoadInDatabase, "getcre " + common.smsservername+common.smsapikey+common.smsclientid+common.smshttplink+common.smssid+common.smspass+common.smsmsgkey+common.smsmobilekey+common.smsfkey, "ER", "COMMON");*/
           /* common.smsservername = ReadUserSettingDefault("smsservername").ToString();
            common.smsapikey = ReadUserSettingDefault("smsapikey").ToString();
            common.smsclientid = ReadUserSettingDefault("smsclientid").ToString();
            common.smshttplink = ReadUserSettingDefault("smshttplink").ToString();
            common.smsmobilekey = ReadUserSettingDefault("smsmobilekey").ToString();
            common.smssid = ReadUserSettingDefault("smssid").ToString();
            common.smspass = ReadUserSettingDefault("smspass").ToString();
            common.smsmsgkey = ReadUserSettingDefault("smsmsgkey").ToString();
            common.smsfkey = ReadUserSettingDefault("smsfkey").ToString();
            return "";
        }*/

        /*public static string GetSqlserverConfigure()
        {
            /*MySql_MasterDB_Connection_String = "SERVER=" + common.sqlserver + ";PORT=" + common.sqlport + ";DATABASE=va_master;username=vscada;password=vscada600038";

            string Query = "Select * From sqlaccount";


            DataTable dt = mysql.MySql_GetDataTAble(Query, null, "COMMON", common.MySql_MasterDB_Connection_String);
            if (dt == null || dt.Rows.Count < 1)
            {
                common.sqlserver = ReadUserSettingDefault("sqlserver").ToString();
                common.sqlport = ReadUserSettingDefault("sqlport").ToString();
                common.username = ReadUserSettingDefault("sqluser").ToString();
                common.password = ReadUserSettingDefault("sqlpass").ToString();
                common.sqldb = ReadUserSettingDefault("sqldb").ToString();

               // ActionLog_db.Log("", EventLog_db.LoadInDatabase, "get " + common.sqlserver+common.sqlport+common.username+common.password+common.sqldb, "ER", "COMMON");
                return "";
            }
            DataRow dr = dt.Rows[0];

            string sqlserverip = dr["sqlserverip"].ToString().Trim();
            string sqlport = dr["sqlport"].ToString().Trim();
            string sqluser = dr["sqluser"].ToString().Trim();
            string sqlpass = dr["sqlpass"].ToString().Trim();
            string sqldb = dr["sqldb"].ToString().Trim();

            common.sqlserver = sqlserverip;
            common.sqlport = sqlport;
            common.username = sqluser;
            common.password = sqlpass;
            common.sqldb = sqldb;
            //ActionLog_db.Log("", EventLog_db.LoadInDatabase, "get++ " + common.sqlserver + common.sqlport + common.username + common.password + common.sqldb, "ER", "COMMON");
            return "";*/

          /*  common.sqlserver = Decrypt(ReadUserSettingDefault("sqlserver").ToString());
            common.sqlport = Decrypt(ReadUserSettingDefault("sqlport").ToString());
            common.username = Decrypt(ReadUserSettingDefault("sqluser").ToString());
            common.password = Decrypt(ReadUserSettingDefault("sqlpass").ToString());
            common.sqldb = Decrypt(ReadUserSettingDefault("sqldb").ToString());

            return "";
        }*/
        public static string ReadConfigValue(string name)
        {
            string value = ReadUserSettingDefault(name).ToString();
            if (string.IsNullOrEmpty(value) || value == "$IPADDRESS$")
                return value;
            try
            {
                string decrypted = Decrypt(value);
                if (!string.IsNullOrEmpty(decrypted))
                    return decrypted;
            }
            catch
            {
            }
            return value;
        }

        public static object ReadUserSettingDefault(string Name)
        {
            var configLocation = new ExeConfigurationFileMap();
            configLocation.ExeConfigFilename = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VersatileApp.exe.config");
            var exeConfig = ConfigurationManager.OpenMappedExeConfiguration(configLocation, ConfigurationUserLevel.None);

            ConfigurationSectionGroup userSettings = exeConfig.SectionGroups["userSettings"];
            try
            {
                var settingsSection = userSettings.Sections["VersatileApp.Properties.Settings"] as ClientSettingsSection;
                return settingsSection.Settings.Get(Name).Value.ValueXml.InnerText;
            }
            catch (Exception ex)
            {
               //@@ActionLog.Log(configLocation.ExeConfigFilename, EventLog_db.LoadInDatabase, "rea " + ex.ToString(), "ER", "COMMON");
                return "";
            }

        }

        public static void SaveUserSettingDefault(string settingName, object settingValue)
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
        }
        public static string Getsqlcreditials()
        {
            string creditials = "SERVER=" + sqlserver + ";DATABASE=" + sqldb + ";username=" + username + ";password=" + password;
            // ActionLog_db.Log("", EventLog_db.LoadInDatabase, "getcre "+creditials, "ER", "COMMON");
            return creditials;
        }

        public static string encrypt(string encryptString)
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

        public static string Decrypt(string cipherText)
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
        }
        
    }
}
