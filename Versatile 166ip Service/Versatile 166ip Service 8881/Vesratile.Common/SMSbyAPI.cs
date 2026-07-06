using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Net;
using Microsoft.VisualBasic;
using System.Collections;
using System.Diagnostics;
using System.IO;
using Versatile.Common;

namespace Versatile.Common
{
    public class SMSbyAPI
    {
        MySqlDatabase mysql = new MySqlDatabase();

        /*public string SendSMS(string Message,string MobileNumbers)
        {

            HttpWebRequest objWebRequest = null;
            HttpWebResponse objWebResponse = null;
            StreamWriter objStreamWriter = null;
            StreamReader objStreamReader = null;

            string Query = "Select * From sms_alert";

            DataTable dt = mysql.MySql_GetDataTAble(Query, null, "COMMON", common.MySql_MasterDB_Connection_String);
            if (dt == null)
            {

                return "";
            }
            DataRow dr = dt.Rows[0];

            int smscounter = Convert.ToInt32(dr["smscounter"].ToString().Trim());
            string authenticationkey = dr["authenticationkey"].ToString().Trim();
            string senderid = dr["senderid"].ToString().Trim();
            string pass= dr["password"].ToString().Trim();


            string strURL = string.Empty;
            // strURL = "http://chennaicompany.in/SendSMS/sendmsg.php?uname=versatileauto&pass=x(6Hj!0R&send=Alerts&dest=" + MobileNumbers + "&msg="+ Message;
            // strURL = "https://global.datagenit.com/API/sms-api.php?auth="+authenticationkey+"&msisdn="+MobileNumbers+"&senderid="+senderid+"&message="+Message;
            strURL = "https://sms.nettyfish.com/vendorsms/pushsms.aspx?apikey=3e069060-d35e-4366-9360-33181d78f7cd&clientId=4efd4bb7-7195-4cf7-ac0e-7fb6a2608193&msisdn=" + MobileNumbers + "&sid=" + senderid + "&msg=" + Message + "&fl=0&gwid=2";
            //////////////http://chennaicompany.in/SendSMS/sendmsg.php?uname=versatileauto&pass=x(6Hj!0R&send=Alerts&dest=9840307883&msg=TestVA
           //@@ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.SMS, strURL, "OK", "SMS");
           try
           {
                string stringResult = null;

                objWebRequest = (HttpWebRequest)WebRequest.Create(strURL);


                objWebRequest.Method = "POST";


                objWebResponse = (HttpWebResponse)objWebRequest.GetResponse();


                objWebResponse = (HttpWebResponse)objWebRequest.GetResponse();

                objStreamReader = new StreamReader(objWebResponse.GetResponseStream());
                stringResult = objStreamReader.ReadToEnd();
                objStreamReader.Close();

               //@@ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.SMS, stringResult+strURL+MobileNumbers, "OK", "SMS");
            //    if(MobileNumbers.IndexOf('+')!=-1)
                smscounter = smscounter + 1;
              
                //UPDATE `sms_alert` SET `smscounter`= '' WHERE 1
                Query = "UPDATE `sms_alert` SET `smscounter`='" + smscounter.ToString() + "' WHERE 1";
              // //@@ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.SMS, Query, "OK", "SMS");
                if (mysql.MySql_insertData(Query, common.MySql_MasterDB_Connection_String) == false)
                {
                    //  ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "ER", "COMMON");
                }
                return (stringResult);
            }
            catch (Exception ex)
            {
               //@@ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.SMS, ex.Message, "ER", "SMS");
                return (ex.ToString());

            }
            finally
            {
                if ((objStreamWriter != null))
                {
                    objStreamWriter.Close();
                }
                if ((objStreamReader != null))
                {
                    objStreamReader.Close();
  
                }
                objWebRequest = null;
                objWebResponse = null;

            }
        }*/

        public bool ComparePreviousAndCurrentStatus(string pstatus, string cstataus)
        {
            try
            {
                string PathDir = System.IO.Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath);
                string FileName = PathDir + @"\CompareList.txt";
                if (!System.IO.File.Exists(FileName))
                {
                    return false;
                }
                string ReadedText = System.IO.File.ReadAllText(FileName);

                if (string.IsNullOrEmpty(ReadedText))
                {
                    return false;
                }

                string[] comparelists = ReadedText.Split(',');
                if (comparelists.Length <= 0)
                {
                    return false;
                }
                string tobecompare = (pstatus + "==" + cstataus);

                foreach (string comparelist in comparelists)
                {
                    if (comparelist.ToLower().Trim() == tobecompare.ToLower().Trim())
                        return true;
                    else if (comparelist.ToUpper().Trim() == tobecompare.ToUpper().Trim())
                        return true;
                    else if (comparelist.Trim() == tobecompare.Trim())
                        return true;
                }


            }
            catch { }

            return false;
        }
        public string SendSMS(string imei, string devicename, string[] ddata, string pstatus, string cstatus, string MobileNumbers, int toggle)
        {
            string[] NeglectList = new string[] { "SwitchtoG2","FreeWheeling","Startingin0s","ManualStopped","Readytostart","Startingin32s","CutInG2","FreeWheelingG1","Startingin53s","Lowwindspeed","Startingin21s","SwitchtoG1","Startingin52s","Startingin56s","Startingin17s","Startingin25s","istorfailedcutin","FreeWheelingG2","CutInG1","ReleaseDiscBrake", "CUT-IN G1-G2","FREE-WHEELING G1","CUT-IN G1","CUT-OUT G2","CUT-IN G2","FREE-WHEELING G2-G2","FREE-WHEELING G2","YAW 0? _>G","CUT-OUT G1","RESETTING FREQ. CONV","RUNNING FILTER MOTOR" , "Server-Stop", "Server-Pause", "Server-Reset", "Server-Start","M/C :Running","Power In","Pause  : Checking wind direction","Uploading Parameters to Top","Uploading Parameters to Grid","STARTING   SPD CTRL RUN 1400RPM","OPERATING   TURN GEN","STARTING   CUT IN WITH TCM","STARTING   CUT IN WI","OPERATING   TURN GEN OFF TO IDLE","WAIT FOR RE-CUT IN","CUT-IN G2","CUT-IN G1","FREE-WHEELING G2-G2","FREE-WHEELING G1-G1","Key Released","FreeWheelingG1","FreeWheelingG2","SwitchtoG2","SwitchtoG1"
 };

            string pstatus1 = pstatus.Trim().ToLower();
            string cstatus1 = cstatus.Trim().ToLower();

            if (string.IsNullOrEmpty(pstatus) || string.IsNullOrEmpty(cstatus))
                return "";

            if (toggle == 0 || pstatus1 == cstatus1)
                return "";

            if (cstatus.Contains("START IN") || pstatus.Contains("START IN") || pstatus1.Contains("startingin") || cstatus1.Contains("startingin") || pstatus1.Contains("key pressed") || cstatus1.Contains("key pressed") || pstatus1.Contains("server") || cstatus1.Contains("server") || pstatus1.Contains("free") || cstatus1.Contains("free"))
            {
                return "";
            }

            if (pstatus1.Contains("server") == true || cstatus1.Contains("server") == true)
                return "";

            if (pstatus1.Contains("run") == true && cstatus1.Contains("run") == true)
                return "";

            if (NeglectList.Contains(cstatus) == true)
                return "";

            string SMSNeglectQuery = "SELECT ID FROM tblnegletsmslist Where NeglectName = '" + cstatus + "'; ";

            try
            {
                DataTable NegletResult = mysql.MySql_GetDataTAble(SMSNeglectQuery, null, "SMSList", common.MySql_MasterDB_Connection_String);

                if (NegletResult != null && NegletResult.Rows.Count > 0)
                {
                    return "";
                }
            }
            catch (Exception er) { ErrorLog.Log_Exception(er, "SMSError"); }

            //ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.SMS, pstatus + "->" + cstatus, "OK", "SMSDEBUG");

            if (ComparePreviousAndCurrentStatus(pstatus, cstatus) == true)
                return "";

            HttpWebRequest objWebRequest = null;
            HttpWebResponse objWebResponse = null;
            StreamWriter objStreamWriter = null;
            StreamReader objStreamReader = null;
            string Message;
            string Lmessage;

            string Query = "Select * From sms_alert";


            DataTable dt = mysql.MySql_GetDataTAble(Query, null, "COMMON", common.MySql_MasterDB_Connection_String);
            if (dt == null)
                return "";

            DataRow dr = dt.Rows[0];

            string smsservername = dr["smsservername"].ToString().Trim();
            string smshttplink = dr["smshttplink"].ToString().Trim();
            int smsenable = Convert.ToInt32(dr["smsenable"].ToString().Trim());
            string smsapikey = dr["smsapikey"].ToString().Trim();
            string smsclientid = dr["smsclientid"].ToString().Trim();
            string smsfkey = dr["smsfkey"].ToString().Trim();
            int smscounter = Convert.ToInt32(dr["smscounter"].ToString().Trim());
            string smssid = dr["smssid"].ToString().Trim();
            string smspass = dr["smspass"].ToString().Trim();
            string smsmsg = dr["smsmsgkey"].ToString().Trim();
            string smsmobilekey = dr["smsmobilekey"].ToString().Trim();

            if (smsenable != 1) return "";


            //if (toggle == 1)
            //{
            // "Run" , "run" , "RUN", " RUN"," R   un     "
            Message = "VERSATILE Alert " + ddata[2] + " " + ddata[3] + " Device : " + devicename + " Status Changed from " + pstatus + " to " + cstatus;
            Lmessage = "VERSATILE Alert " + ddata[2] + " " + ddata[3] + " Device : " + devicename + " Status Changed from " + pstatus + " to " + cstatus;
            //}
            //else
            //{
            //    return;
            //  //  Message = "VERSATILE Alert " + ddata[2] + " " + ddata[3] + " Device : " + devicename + " Status Changed: " + cstatus;
            //   // Lmessage = "VERSATILE Alert " + ddata[2] + " " + ddata[3] + " Device : " + devicename + " Status Changed: " + cstatus;
            //}
            // //https://sms.nettyfish.com/api/v2/SendSMS?SenderId=VERTIL&Message=your_encoded_message&MobileNumbers=9840823023&PrincipleEntityId=1701161735307028283&TemplateId=1707161968194906310&ApiKey=3e069060-d35e-4366-9360-33181d78f7cd&ClientId=4efd4bb7-7195-4cf7-ac0e-7fb6a2608193
            string strURL = string.Empty;
            // strURL = "http://chennaicompany.in/SendSMS/sendmsg.php?uname=versatileauto&pass=x(6Hj!0R&send=Alerts&dest=" + MobileNumbers + "&msg="+ Message;
            // strURL = "https://global.datagenit.com/API/sms-api.php?auth="+authenticationkey+"&msisdn="+MobileNumbers+"&senderid="+senderid+"&message="+Message;
            // strURL = smshttplink + smsapikey + smsclientid + smsmobilekey + MobileNumbers + smssid + smspass + smsmsg + Message + smsfkey;
            strURL = smshttplink + smssid + smsmsg + Message + smsmobilekey + MobileNumbers + smspass + smsapikey + smsclientid;
            // OLD strURL = smshttplink + smsapikey + smsmobilekey + MobileNumbers + smsclientid + smsmsg + Message + smssid + smspass + smsfkey;
            //strURL = smshttplink+smsapikey+smsmobilekey+MobileNumbers+smsclientid+smsmsg+Message+smssid+smspass+smsfkey;
            //strURL = common.smshttplink + common.smsapikey + common.smsclientid + mobilekey + MobileNumbers + senderid + pass + messagekey + Message + footerkey;
            //strURL = smshttplink + smsapikey + smsclientid + smsmsg + MobileNumbers + smssid + smspass + Message + smsfkey;
            //smsservername, smshttplink, smsenable, smsapikey, smsclientid, smsmobilekey, smssid, smsmsgkey, smscounter,
            //smspass,smsfkey
            //'Nettyfish', 'https://sms.nettyfish.com/api/v2/SendSMS?', 1, '&ApiKey=3e069060-d35e-4366-9360-33181d78f7cd', '&ClientId=4efd4bb7-7195-4cf7-ac0e-7fb6a2608193', '&MobileNumbers=', 'SenderId=VERTIL', '&Message=', 3761880, '&PrincipleEntityId=1701161735307028283&TemplateId=1707161847411865878', ''
           //@@ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.SMS, strURL, "OK", "SMS");
            objWebRequest = (HttpWebRequest)WebRequest.Create(strURL);
            //[http://api2.authkey.io/request.php?authkey=1f2d14a4cbc4b9ed&mobile=6382272523&country_code=91&sms=VERSATILE Alert 2023-09-22 23:45:14 Device : Lucky 1 Status Changed from Server-Start to M/C Running&sender=VERTIL&pe_id=1701161735307028283]	[22.09.2023 23:45:18 ]	 [166.62.35.48]	 [10]	 [OK]

            // objWebRequest.Method = "POST";
            objWebRequest.MaximumAutomaticRedirections = 4;
            objWebRequest.Credentials = CredentialCache.DefaultCredentials;

            try
            {
                string stringResult = null;



                objWebResponse = (HttpWebResponse)objWebRequest.GetResponse();



                objStreamReader = new StreamReader(objWebResponse.GetResponseStream(), Encoding.UTF8);
                stringResult = objStreamReader.ReadToEnd();
                objStreamReader.Close();
                objStreamReader.Dispose();
               //@@ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.SMS, MobileNumbers, Lmessage.ToString(), "SMSLOG_" + imei);
                objWebResponse.Close();
                //    if(MobileNumbers.IndexOf('+')!=-1)
                smscounter = smscounter + 1;
                //string smsvalue = "'" + imei + "','" + devicename + "','" + servername + "','" + senderid + "','" + MobileNumbers + "','" + Message + "','" + stringResult + "'";
                //string smsQuery = "insert into smshistory(imei,devicename,servername,senderid,mobilenumber,message,response ) VALUES ("+smsvalue+")";
                //ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.SMS, smsvalue, "ER", "SMS");
                //UPDATE `sms_alert` SET `smscounter`= '' WHERE 1
                Query = "UPDATE `sms_alert` SET `smscounter`='" + smscounter.ToString() + "' WHERE smsservername='" + smsservername + "'";
                /*if (mysql.MySql_insertData(smsQuery, common.MySql_MasterDB_Connection_String) == false)
                {
                    //  ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "ER", "COMMON");
                }*/
                // //@@ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.SMS, Query, "OK", "SMS");
                if (mysql.MySql_insertData(Query, common.MySql_MasterDB_Connection_String) == false)
                {
                    //  ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "ER", "COMMON");
                }

                return (stringResult);
            }
            catch (Exception ex)
            {
               //@@ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.SMS, ex.Message, "ER", "SMS");
                return (ex.ToString());

            }
            finally
            {
                if ((objStreamWriter != null))
                {
                    objStreamWriter.Close();
                }
                if ((objStreamReader != null))
                {
                    objStreamReader.Close();

                }
                objWebRequest = null;
                objWebResponse = null;

            }
        }
    }
}
