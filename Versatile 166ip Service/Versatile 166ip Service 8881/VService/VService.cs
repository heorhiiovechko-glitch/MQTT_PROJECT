using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.IO;
using Versatile.Common;


namespace VersatileWD2
{
    public partial class VersatileWD2 : ServiceBase
    {

        string PathDirectory = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath);
        System.Timers.Timer Otimer = null;
        System.Timers.Timer Otimer_EmailAlert = null;
        System.Timers.Timer Otimer_MySQlConnectionWatchDog = null;
        double interval = 60000;
        DateTime Currentdate;
        DateTime LastSendEMailDate;
        DateTime LastEmailAlert;
        TimeSpan timeout = TimeSpan.FromMilliseconds(1500);
        MySqlDatabase mysql = new MySqlDatabase();
        //Versatile.Database.GetDatabaseInformation db = new Versatile.Database.GetDatabaseInformation();
        private int connType = 0;
        List<string> list;
        int EmailAleert = 0; 
        public DataTable DTemail;

        public VersatileWD2()
        {
            InitializeComponent();
            //SendEmailAlert();

           //@@ActionLog.Log_Test(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, "WD Service Initialized ", "OK", "SERVICE");
            intialiseTimer();
            //try
            //{
            //    string str = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath) + "\\VSTrayIcon.exe";
            //    Process _process = new Process();
            //    _process.StartInfo.FileName = str;
            //    _process.Start();
            //}
            //catch { }

            //connType = GetDatabaseInformation.GetDatabaseType();

            
        }
        //online.versatile@gmail.com
        void intialiseTimer()
        {
            Otimer = new System.Timers.Timer(interval);
            Otimer.AutoReset = true;
            Otimer.Enabled = true;
            Otimer.Elapsed += new System.Timers.ElapsedEventHandler(Otimer_Elapsed);
           //@@ActionLog.Log_Test(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, "WD Service Timer 1 Initialized", "OK", "SERVICE");

            Otimer_EmailAlert = new System.Timers.Timer(interval);
            Otimer_EmailAlert.AutoReset = true;
            Otimer_EmailAlert.Enabled = true;
            Otimer_EmailAlert.Elapsed += new System.Timers.ElapsedEventHandler(Otimer_EmailAlert_Elapsed);
            //@@ActionLog.Log_Test(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, "WD Service Timer 2 Initialized", "OK", "SERVICE");


            Otimer_MySQlConnectionWatchDog = new System.Timers.Timer(interval);
            Otimer_MySQlConnectionWatchDog.AutoReset = true;
            Otimer_MySQlConnectionWatchDog.Enabled = true;
            Otimer_MySQlConnectionWatchDog.Elapsed += new System.Timers.ElapsedEventHandler(Otimer_MySQlConnectionWatchDog_Elapsed);


            DateTime IntialCurrentDate = DateTime.Now;
            Currentdate = IntialCurrentDate;
            LastSendEMailDate = IntialCurrentDate;
            LastEmailAlert = IntialCurrentDate;
            //Loop();
        }

        void Otimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {

            CheckVersatileWD();

        }

        void Otimer_EmailAlert_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            
           // SendEmailAlert();

            

        }

        bool lastScanningStatus = false;
        void Otimer_MySQlConnectionWatchDog_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            try
            {
                // SendEmailAlert();
                if (lastScanningStatus == false)
                {
                    lastScanningStatus = true;
                    string connectionString = "Server=localhost;Uid=root;Pwd=vempra#@!600038;"; //Server=localhost;Database=myDataBase;Uid=myUsername;Pwd=myPassword;";
                    new MySqlDatabase().KillSleepingConnections(connectionString);
                    lastScanningStatus = false;
                }
                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, "Scanning Completed", "OK", "MySqlWatchDog");//
            }
            catch(Exception ER) { lastScanningStatus = false; ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, ER.Message, "ER", "MySqlWatchDog"); }



        }

        public static string getHtml(DataTable dataSet)
        {
            try
            {
                string messageBody = "<font>Device Alert : </font><br><br>";

                if (dataSet.Rows.Count == 0)
                    return messageBody;
                string htmlTableStart = "<table style=\"border-collapse:collapse; text-align:left;\" >";
                string htmlTableEnd = "</table>";
                string htmlHeaderRowStart = "<tr style =\"background-color:#6FA1D2; color:#ffffff;\">";
                string htmlHeaderRowEnd = "</tr>";
                string htmlTrStart = "<tr style =\"color:#555555;\">";
                string htmlTrEnd = "</tr>";
                string htmlTdStart = "<td style=\" border-color:#5c87b2; border-style:solid; border-width:thin; padding: 5px;\">";
                string htmlTdEnd = "</td>";
                string htmlhreflinstart = "<a href='";
                string htmlhreflincontent = "'>";
                string htmlhreflinEnd = "</a>";

                messageBody += htmlTableStart;
                messageBody += htmlHeaderRowStart;

                messageBody += htmlTdStart + "S.No " + htmlTdEnd;
                messageBody += htmlTdStart + "Device Name " + htmlTdEnd;
                messageBody += htmlTdStart + "IMEI " + htmlTdEnd;
                messageBody += htmlTdStart + "Last Recieved Date " + htmlTdEnd;
                //messageBody += htmlTdStart + "DataLink " + htmlTdEnd;

                messageBody += htmlHeaderRowEnd;

                foreach (DataRow Row in dataSet.Rows)
                {
                    messageBody = messageBody + htmlTrStart;
                    for (int i = 0; i < dataSet.Columns.Count - 1; i++)
                    {
                        if (i == 2)
                        {
                            messageBody = messageBody + htmlTdStart + htmlhreflinstart + Row[4] + htmlhreflincontent  + Row[i] + htmlhreflinEnd+ htmlTdEnd;
                        
                        }
                        else
                        {
                            messageBody = messageBody + htmlTdStart + Row[i] + htmlTdEnd;
                        }
                    }
                    messageBody = messageBody + htmlTrEnd;
                }
                messageBody = messageBody + htmlTableEnd;


                return messageBody;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        private bool CheckMAchineStatus()
        {
            //List<string NoDatarecived> 
            try
            {
                string MySql_MasterDB_Connection_String = common.MySql_MasterDB_Connection_String;
                string MySql_CustomerDB_Connection_String = string.Empty;
                string DatabaseName = string.Empty;
                string Database_Username = string.Empty;
                string Database_password = string.Empty;
                string IMEI = string.Empty;
                string Device_Name = string.Empty;
                list = new List<string>();
                //list = null;
                bool status = false;

                DataTable table = new DataTable();
                table.Columns.Add("S.No", typeof(int));
                table.Columns.Add("Device Name", typeof(string));
                table.Columns.Add("IMEI", typeof(string));
                table.Columns.Add("Last Record Recieved Date", typeof(string));
                table.Columns.Add("Data Link", typeof(string));

                
                if (connType == 0)
                {
                    MySql_CustomerDB_Connection_String = string.Empty;
                    //string SelectData = "evice_Name,  LOC_No, WEG_No, Connect_Feeder, Pocket_Length, Device_Order,  SF_No, Site_Location,  Capacity, Contract_Status,  Y1, Y2, Y3, Y4, State, Multiplication_Factor, db_name";
                    string Query = "SELECT Device_Index, IMEI, SIM_No, Account_ID, Parent_ID, Status, Format_Type, HTSC_No, Device_Name,db_name FROM device_register;";
                    DataTable dt = mysql.MySql_GetDataTAble(Query, null, "COMMON", MySql_MasterDB_Connection_String);
                    if (dt == null)
                        return false;

                    for (int i = 0; i < dt.Rows.Count; i++)
                    {
                        DataRow dr = dt.Rows[i];

                        DatabaseName = dr["db_name"].ToString().Trim();
                        IMEI = dr["IMEI"].ToString().Trim();
                        Device_Name = dr["Device_Name"].ToString().Trim();
                        Database_Username = common.username;
                        Database_password = common.password;
                        if (string.IsNullOrEmpty(DatabaseName) == true || string.IsNullOrEmpty(Database_Username) == true || string.IsNullOrEmpty(Database_password) == true)
                        {
                            status = false;
                        }
                        else
                        {
                            MySql_CustomerDB_Connection_String = "SERVER=localhost;DATABASE=" + DatabaseName + ";username=" + Database_Username + ";password=" + Database_password + ";";
                            //Index_ID, IMEI, IP_Address, Date_Of_Listener, Date_Stamp_IP, Date_Stamp_Data
                            string Field = common.IpTable_Filed;
                            Query = "Select Date_Stamp_Data From ip_table where IMEI = '" + IMEI + "'";
                            string LastDataRecieved = mysql.MySql_GetSingleData(Query, LicenseValidity.LocalIPAddress(), "COMMON", MySql_CustomerDB_Connection_String);
                            if (LastDataRecieved != "-1")
                            {
                                //<a href='http://www.xxx.com'></a>

                                if (LastDataRecieved != string.Empty && LastDataRecieved != null)
                                {
                                    DateTime d1 = Convert.ToDateTime(LastDataRecieved);
                                    DateTime d2 = DateTime.Now;
                                    double totalDiffHours = (d2 - d1).TotalHours;
                                    string link = string.Empty; ;
                                    if (totalDiffHours > 1)
                                    {
                                        try
                                        {
                                            string Date = DateTime.Now.ToString("dd_MM_yyyy");
                                            string ipaddrs = LicenseValidity.LocalIPAddress().ToString().Trim();
                                            link = "http://"+ ipaddrs +":90/EventLog/" + Date + "/" + IMEI + ".txt";
                                            table.Rows.Add(i + 1, Device_Name, IMEI, d1.ToString("dd/MM/yyyy HH:mm:ss"),link);
                                            list.Add("Device Name: " + Device_Name + " ;   IMEI: " + IMEI + " Last Received @ " + d1 + "; ");

                                        }
                                        catch 
                                        {
                                            table.Rows.Add(i + 1, string.Empty, IMEI, d1.ToString());
                                            list.Add("IMEI: " + IMEI + " ; Last Received @ " + d1 + "; "); 
                                        }
                                        status = true;
                                    }
                                }
                            }

                        }
                    }

                }
                else
                {
                    status = false;
                }
                DTemail = table;
                return status;
            }
            catch(Exception Er)
            {
                ErrorLog.Log_Exception(Er, "CheckMAchineStatus()");
                return false;
            }

            
        }

        private void SendEmailAlert()
        {
            //Index_ID, Host_Address, Port, User_ID, Password, SSL_Authentication, To_Email, CC_Email, Status, Email_Time, Admin_Customer_Email
            try
            {
                EmailSettings email = new EmailSettings();
                string SenderEmail; string Password; int port; string hostAddress; bool slllStatus; string subject; string ToMailAddress; string CCmail; string BodyContent;
                string MySql_MasterDB_Connection_String = common.MySql_MasterDB_Connection_String;

                string Query = "Select * From email_alert";

                DataTable dt = mysql.MySql_GetDataTAble(Query, null, "COMMON", MySql_MasterDB_Connection_String);
                if (dt != null)
                {
                    for (int i = 0; i < dt.Rows.Count; i++)
                    {
                        try
                        {
                            DataRow dr = dt.Rows[0];

                            if (dr["Status"].ToString().Trim() == "Yes")
                            {

                                SenderEmail = dr["User_ID"].ToString();//"scada@versatileautomatio.in";
                                Password = dr["Password"].ToString();//"versatile@123";

                                hostAddress = dr["Host_Address"].ToString();//"mail.versatileautomation.in";
                                port = Convert.ToInt32(dr["Port"].ToString());

                                slllStatus = (dr["SSL_Authentication"].ToString().Trim() == "1" ? true : false);

                                subject = "Daily Alert From the Server: " + LicenseValidity.LocalIPAddress();

                                ToMailAddress = dr["To_Email"].ToString();
                                CCmail = dr["CC_Email"].ToString();

                                ///Daily Alert
                                if (LastSendEMailDate.Date == DateTime.Now.Date)
                                {
                                    BodyContent = "Service is active and running successfully";

                                    if(email.SendEmail(SenderEmail, Password, port, hostAddress, slllStatus, subject, ToMailAddress, CCmail, BodyContent) == true)
                                       ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.EmailStatus, "1 Alert Email Send ", "OK", "COMMON");
                                    else
                                       ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.EmailStatus, "1 Alert Email Not Send ", "ER", "COMMON");
                                }
                                DateTime d1 = Convert.ToDateTime(LastEmailAlert);
                                DateTime d2 = DateTime.Now;
                                //double totalDiffHours = (d2 - d1).TotalHours;
                                if (EmailAleert == 0)
                                {
                                    if (CheckMAchineStatus() == true)
                                    {
                                        //CheckDatabase
                                        subject = "Device Alert From the Server: " + LicenseValidity.LocalIPAddress();

                                        BodyContent = getHtml(DTemail);

                                        if (email.SendEmail(SenderEmail, Password, port, hostAddress, slllStatus, subject, ToMailAddress, CCmail, BodyContent) == true)
                                           ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.EmailStatus, "2 Alert Email Send ", "OK", "COMMON");
                                        else
                                           ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.EmailStatus, "2 Alert Email Not Send ", "ER", "COMMON");
                                    }
                                    LastEmailAlert = LastEmailAlert.AddHours(1);
                                    EmailAleert++;
                                }

                                if (EmailAleert < 60)
                                    EmailAleert++;
                                else
                                    EmailAleert = 0;
                            }
                        }
                        catch (Exception e)
                        {
                           //@@ActionLog.Log_Test(LicenseValidity.LocalIPAddress(), EventLog_VS.EmailStatus, "1: " + e.Message + ":" + e.StackTrace, "ER", "SERVICE");
                        }
                    }

                }
            }
            catch (Exception e)
            {
               //@@ActionLog.Log_Test(LicenseValidity.LocalIPAddress(), EventLog_VS.ServiceError, "2: " + e.Message + ":" + e.StackTrace, "ER", "SERVICE");
            }

        }

        private void CheckVersatileWD()
        {
            ServiceController sc = new ServiceController("VersatileGPRSScadaTest");
            if (LicenseValidity.CheckLicense() == true)
            {

                if (sc.Status != ServiceControllerStatus.Running)
                {
                   //@@ActionLog.Log_Test(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, "Found Service is not running @ " + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss"), "OK", "SERVICE");
                    try
                    {
                        sc.Start();
                        sc.WaitForStatus(ServiceControllerStatus.Running, timeout);
                       //@@ActionLog.Log_Test(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, "Service Again Statred @ " + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss"), "OK", "SERVICE");
                    }
                    catch (Exception e)
                    {

                       //@@ActionLog.Log_Test(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, "1: " + e.Message + ":" + e.StackTrace, "ER", "SERVICE");
                    }

                }

                if (LastSendEMailDate.Date == DateTime.Now.Date)
                {
                    try
                    {
                        if (sc.Status != ServiceControllerStatus.Stopped)
                        {
                            sc.Stop();
                            sc.WaitForStatus(ServiceControllerStatus.Stopped, timeout);
                        }
                        sc.Start();
                        sc.WaitForStatus(ServiceControllerStatus.Running, timeout);
                        LastSendEMailDate = LastSendEMailDate.AddDays(1);
                       //@@ActionLog.Log_Test(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, "Service Restarted", "OK", "SERVICE");
                        LicenseValidity.popunitifier("Versatile Service ReStarted", "Versatile watchdog");
                    }
                    catch (Exception e)
                    {

                       //@@ActionLog.Log_Test(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, "2: " + e.Message + ":" + e.StackTrace, "ER", "SERVICE");
                    }



                }
            }
            else
            {
                if (sc.Status != ServiceControllerStatus.Stopped)
                {
                    sc.Stop();
                    sc.WaitForStatus(ServiceControllerStatus.Stopped, timeout);
                }
            }

        }
        
        protected override void OnStart(string[] args)
        {

            LastSendEMailDate = LastSendEMailDate.AddDays(1);
            Otimer.Enabled = true;
            Otimer.Start();
            Otimer_EmailAlert.Enabled = true;
            Otimer_EmailAlert.Start();
            Otimer_MySQlConnectionWatchDog.Enabled = true;
            Otimer_MySQlConnectionWatchDog.Start();
            //@@ActionLog.Log_Test(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, "WD Service started", "OK", "SERVICE");
            LicenseValidity.popunitifier("Service Started", "Versatile watchdog");
        }

        protected override void OnStop()
        {
            Otimer.Stop();
            Otimer_EmailAlert.Stop();
           //@@ActionLog.Log_Test(LicenseValidity.LocalIPAddress(), EventLog_VS.LocalEndpoint, "WD Service stopped", "OK", "SERVICE");
            LicenseValidity.popunitifier("Service Stopped", "Versatile watchdog");
        }
    }
}
