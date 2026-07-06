using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Text;
using System.IO;
using System.Data;
using MySql.Data.MySqlClient;
using System.Data.Sql;
using System.Data.SqlClient;
using Versatile.Common;


namespace VersatileGPRSScada
{
    /// <summary>
    /// Summary description for TCPSocketListener.
    /// </summary>
    public class TCPSocketListener
    {
        GetDatabaseInformation db = new GetDatabaseInformation();
        MySqlDatabase mysql = new MySqlDatabase();
        SqlDatabase sql = new SqlDatabase();

        private int connType = GetDatabaseType();

        public string Sql_MasterDB_Connection_String = "Data Source=INDOWIND;Initial Catalog=versatile_scada;User ID=versatile;Password=Versa@123";

        public string MySql_MasterDB_Connection_String = GetDatabaseInformation.MySql_MasterDB_Connection_String;
        //public string MySql_MasterDB_Connection_String = "SERVER=localhost;DATABASE=windmaster;username=windwheel;password=windwheel#123;";
        public string MySql_CustomerDB_Connection_String;

        public enum STATE { FILE_NAME_READ, DATA_READ, FILE_CLOSED }

        /// <summary>
        /// Variables that are accessed by other classes indirectly.
        /// </summary>
        private Socket m_clientSocket = null;
        private bool m_stopClient = false;
        private Thread m_clientListenerThread = null;
        private bool m_markedForDeletion = false;

        /// <summary>
        /// Working Variables.
        /// </summary>
        /// 


        static public int GetDatabaseType()
        {
            int DBType = 0;
            try
            {
                // C:\Program Files (x86)\Versatile Automation\VersatileScada\VesatileApp.exe.config
                string path = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath);
                string FileName = path + "\\" + "VersatileApp.exe.config";
                string text = File.ReadAllText(FileName);
                string[] s3 = text.Split('$');
                if (s3[7] != "$MysqlDbName$")
                {
                    if (s3[7] == "SQL")
                        DBType = 1;
                    else
                        DBType = 0;
                }
                else
                {
                    DBType = 2;
                }

            }
            catch (Exception dber)
            {
                DBType = 0;
            }
            return DBType;
        }

        private StringBuilder m_oneLineBuf = new StringBuilder();

        private DateTime m_lastReceiveDateTime;
        private DateTime m_currentReceiveDateTime;

        public TCPSocketListener(Socket clientSocket)
        {
            m_clientSocket = clientSocket;
        }

        /// <summary>
        /// Client SocketListener Destructor.
        /// </summary>
        ~TCPSocketListener()
        {
            StopSocketListener();
        }

        /// <summary>
        /// Method that starts SocketListener Thread.
        /// </summary>
        public void StartSocketListener()
        {
            if (m_clientSocket != null)
            {
                m_clientListenerThread =
                    new Thread(new ThreadStart(SocketListenerThreadStart));

                m_clientListenerThread.Start();
            }
        }


        private void SocketListenerThreadStart()
        {
            try
            {
                int size = 0;
                Byte[] byteBuffer = new Byte[1024];

                m_lastReceiveDateTime = DateTime.Now;
                m_currentReceiveDateTime = DateTime.Now;

                Timer t = new Timer(new TimerCallback(CheckClientCommInterval), null, 15000, 15000);
                string Remote_IpAddress = IPAddress.Parse(((IPEndPoint)m_clientSocket.RemoteEndPoint).Address.ToString()).ToString();
                while (!m_stopClient)
                {

                    try
                    {
                        size = m_clientSocket.Receive(byteBuffer);
                        if (size > 1)
                        {
                            //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteEndpoint, "Length:" + size, "OK", "COMMON");
                            m_currentReceiveDateTime = DateTime.Now;
                            ParseReceiveBuffer(byteBuffer, size);
                        }
                    }
                    catch (SocketException se)
                    {
                        m_stopClient = true;
                        m_markedForDeletion = true;
                        //if (se.Message != "An established connection was aborted by the software in your host machine")
                        //    ErrorLog.Log_Exception(se, "Remote_IpAddress()");

                        //ErrorLog.Log_Exception(se, Remote_IpAddress);

                    }
                }
                t.Change(Timeout.Infinite, Timeout.Infinite);
                t = null;
            }
            catch (Exception ec)
            {
                //    ErrorLog.Log_Exception(ec, "SocketListenerThreadStart()");
            }
        }

        public void StopSocketListener()
        {
            try
            {
                if (m_clientSocket != null)
                {
                    m_stopClient = true;
                    m_clientSocket.Close();

                    // Wait for one second for the the thread to stop.
                    m_clientListenerThread.Join(1000);

                    // If still alive; Get rid of the thread.
                    if (m_clientListenerThread.IsAlive)
                    {
                        m_clientListenerThread.Abort();
                    }
                    m_clientListenerThread = null;
                    m_clientSocket = null;
                    m_markedForDeletion = true;
                }
            }
            catch (Exception ec)
            {
                //ErrorLog.Log_Exception(ec, "StopSocketListener()");
            }
        }


        public bool IsMarkedForDeletion()
        {
            return m_markedForDeletion;
        }


        private void ParseReceiveBuffer(Byte[] byteBuffer, int size)
        {
            try
            {
                if (size > 1)
                {
                    char[] s = "\r\n".ToCharArray();

                    string data = string.Empty;
                    string Remote_IpAddress = IPAddress.Parse(((IPEndPoint)m_clientSocket.RemoteEndPoint).Address.ToString()).ToString();
                    try
                    {
                        data = Encoding.ASCII.GetString(byteBuffer, 0, size).Split(s)[0].Trim();
                    }
                    catch { data = string.Empty; }
                    //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, data, "Ok", "RawData");
                    if (data != string.Empty)
                    {
                        string[] spliVal = data.Split(',');


                        try
                        {
                            string IMEI = spliVal[1].Trim().ToString();
                            if (IMEI.Length == 15)
                            {
                                if (spliVal[0] == "$WTWMD")
                                {
                                    ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, data, "Ok", IMEI);
                                    if (spliVal.Length <= 1)
                                    {
                                        return;
                                    }
                                    if (connType < 2)
                                    {
                                        InsertinDB(data, Remote_IpAddress, IMEI);
                                    }
                                }
                                else
                                {
                                    ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, data, "Ok", IMEI + "_OTHERS");
                                }


                            }
                        }
                        catch { }

                    }
                }

            }
            catch (Exception ec)
            {
                //ErrorLog.Log_Exception(ec, "ParseReceiveBuffer1()");
            }

        }

        private void CheckClientCommInterval(object o)
        {
            try
            {
                if (m_lastReceiveDateTime.Equals(m_currentReceiveDateTime))
                {
                    this.StopSocketListener();
                }
                else
                {
                    m_lastReceiveDateTime = m_currentReceiveDateTime;
                }
            }
            catch (Exception ec)
            {
                // ErrorLog.Log_Exception(ec, "ParseReCheckClientCommIntervalceiveBuffer1()");
            }
        }

        private string getMobileNumbers(string Remote_IpAddress, string IMEI, string MySql_MasterDB_Connection_String)
        {
            string StrMobileNumebrs = string.Empty;
            //try
            //{
            //    string Query = "Select Index_ID, IMEI, Status, Project_Version, Device_Name, Phone_No_1, Phone_No_2, Phone_No_3, Phone_No_4, Phone_No_5, Phone_No_6, Phone_No_7, Phone_No_8, Phone_No_9, Phone_No_10  From errordata_table where IMEI = '" + IMEI + "'";
            //    DataTable dtMObile = mysql.MySql_GetDataTAble(Query, Remote_IpAddress, IMEI, MySql_MasterDB_Connection_String);

            //    if (dtMObile == null || dtMObile.Rows.Count < 1)
            //    {
            //        for (int m = 0; m < dtMObile.Rows.Count; m++)
            //        {
            //            DataRow Drmobile = dtMObile.Rows[m];
            //            for (int n = 1; n <= 10; n++)
            //            {
            //                if (n == 10)
            //                {
            //                    StrMobileNumebrs = StrMobileNumebrs + Drmobile["Phone_No_" + (n).ToString()];
            //                }
            //                else0
            //                {
            //                    StrMobileNumebrs = StrMobileNumebrs + Drmobile["Phone_No_" + (n).ToString()] + ",";
            //                }
            //            }
            //        }

            //    }
            //    else
            //    {
            //        StrMobileNumebrs = string.Empty;
            //    }
            //}
            //catch
            //{
            //    StrMobileNumebrs = string.Empty;
            //}
            return StrMobileNumebrs;
        }

        private bool Send_SMS(string Remote_IpAddress, string DatabaseName, string StrMobileNumebrs, string[] splitFilteredDevicedata, string MachineName)
        {
            try
            {
                if (DatabaseName.Trim() == "va_shakthimurugan" || DatabaseName.Trim() == "va_kvs" || DatabaseName.Trim() == "va_newvision" || DatabaseName.Trim() == "va_demo")
                {
                    string MobileNumbers = "9840307883,9791040815,9791040814";
                    if (StrMobileNumebrs != string.Empty)
                    {
                        MobileNumbers = StrMobileNumebrs;
                    }


                    string Message = string.Empty;
                    string Result = string.Empty;
                    Result = "\t" + "Date: " + splitFilteredDevicedata[2] + "\t" + "Time: " + splitFilteredDevicedata[3] + "\t" + "Status: " + splitFilteredDevicedata[6];
                    Message = "Your " + MachineName + "," + Result;
                    //SMSbyAPI.SendSMS(Message, MobileNumbers);
                    ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.SMS, DatabaseName + ";" + Message + ";" + MobileNumbers, "SM", "SMS");

                }
                return true;
            }
            catch (Exception Errordata)
            {
                ErrorLog.Log_Exception(Errordata, "SMS ERROR 1");

                return false;
            }
        }
        private void InsertinDB(string Devicedata, string Remote_IpAddress, string IMEI)
        {
            string[] DeviceDataReuslt;
            string DatabaseName = string.Empty;
            string Database_Username = string.Empty;
            string Database_password = string.Empty;
            string Query = string.Empty;
            string MachineName = string.Empty;
            int formatType = 0;
            int Devicetype = 0;
            string StrMobileNumebrs = string.Empty;
            MySql_CustomerDB_Connection_String = string.Empty;
            if (connType == 1)
            {
                return;
            }
            else if (connType == 0)
            {
                try
                {
                    Query = "Select " + GetDatabaseInformation.Device_Field + " From device_register where IMEI = '" + IMEI + "'";
                    DataTable dt = mysql.MySql_GetDataTAble(Query, Remote_IpAddress, IMEI, MySql_MasterDB_Connection_String);

                    if (dt == null || dt.Rows.Count < 1)
                    {
                        ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, IMEI + " Device is not registered", "ER", "COMMON");
                        return;
                    }

                    DataRow dr = dt.Rows[0];

                    Devicetype = Convert.ToInt32(dr["Format_Type"].ToString().Trim());
                    DatabaseName = dr["db_name"].ToString().Trim();
                    MachineName = dr["Device_Name"].ToString().Trim();
                    Database_Username = GetDatabaseInformation.username;
                    Database_password = GetDatabaseInformation.password;
                    formatType = Convert.ToInt32(dr["Format_Type"].ToString().Trim());

                    //Get Mobile Numbers
                    StrMobileNumebrs = getMobileNumbers(Remote_IpAddress, IMEI, MySql_MasterDB_Connection_String);
                    /////


                    if (string.IsNullOrEmpty(DatabaseName) == true || string.IsNullOrEmpty(Database_Username) == true || string.IsNullOrEmpty(Database_password) == true)
                    {
                        ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, Query, "ER", "COMMON");
                        return;
                    }

                    MySql_CustomerDB_Connection_String = "SERVER=localhost;DATABASE=" + DatabaseName + ";username=" + Database_Username + ";password=" + Database_password + ";";
                }
                catch (Exception ec)
                {
                    ErrorLog.Log_Exception(ec, "Database Connection Line 305");
                    MySql_CustomerDB_Connection_String = string.Empty;
                    Query = string.Empty;
                    return;
                }
            }
            if (MySql_CustomerDB_Connection_String == string.Empty)
            {
                return;
            }


            string[] SplitFiledType1 = db.FieldType1.Split(',');
            string[] SplitFiledType2 = db.FieldType2.Split(',');
            string[] SplitFiledType3 = db.FieldType3.Split(',');
            string[] SplitFiledType4 = db.FieldType4.Split(',');
            string[] SplitFiledType5 = db.FieldType5.Split(',');
            string[] SplitFiledType6 = db.FieldType6.Split(',');
            string[] SplitFiledType7 = db.FieldType7.Split(',');
            string[] SplitFiledType8 = db.FieldType8.Split(',');
            //string[] SplitFiledType9 = db.FieldType9.Split(',');
            string[] SplitFiledType10 = db.FieldType10.Split(',');
            bool isDeviceData = true;
            try
            {
                string[] SplitDevicedata = Devicedata.Split('$', '#');//Filter $ and #
                if (SplitDevicedata.Length == 4)
                {
                    for (int j = 0; j < SplitDevicedata.Length; j++)
                    {
                        if (SplitDevicedata[j] != "" && SplitDevicedata[j].Trim().Length > 1)
                        {
                            string FilteredDevicedata = SplitDevicedata[j]; //
                            string[] splitFilteredDevicedata = FilteredDevicedata.Split(',');
                            int packetLength = splitFilteredDevicedata.Length;
                            //IMEI = splitFilteredDevicedata[1];

                            if (splitFilteredDevicedata[0] == "WTWMD" && splitFilteredDevicedata[1].Length == 15)
                            {

                                try
                                {

                                    if (packetLength >= 7 && packetLength <= 10)
                                    {
                                        DeviceDataReuslt = db.ErrorDataResult_ByDataType(splitFilteredDevicedata, Devicetype);
                                        //SMS Error packets
                                        try
                                        {
                                            if (splitFilteredDevicedata[5].Contains("00002") || splitFilteredDevicedata[5].Contains("00003"))
                                            {

                                                ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, splitFilteredDevicedata[5] + ";" + splitFilteredDevicedata[6], "P2", "COMMON");
                                                if (DeviceDataReuslt != null)
                                                {
                                                    Send_SMS(Remote_IpAddress.ToString(), DatabaseName, StrMobileNumebrs, splitFilteredDevicedata, MachineName);
                                                }
                                            }
                                            else if (splitFilteredDevicedata[5].Contains("00001"))
                                            {
                                                DataTable LastValidData = mysql.MySql_GetDataTAble("Select Date_S,Time_S From devicedata_table where IMEI = '" + IMEI + "' and Date_S is NOT Null", Remote_IpAddress, "COMMON", MySql_MasterDB_Connection_String);
                                                DataTable LastErrorData = mysql.MySql_GetDataTAble("Select Date_S,Time_S From errordata_table where IMEI = '" + IMEI + "'  and Date_S is NOT Null", Remote_IpAddress, "COMMON", MySql_MasterDB_Connection_String);

                                                DateTime ValidDataDateTime = DateTime.Now;
                                                DateTime ErrorDataDateTime = DateTime.Now;
                                                //                                                int project_version = Convert.ToInt

                                                


                                                string ErrorTablename = GetDatabaseInformation.GetErrorTableName(Convert.ToInt32(Devicetype));
                                                Query = "Select * From " + ErrorTablename + " where IMEI = '" + IMEI + "' and Status is NOT Null order by Record_Index desc limit 1 ";
                                                DataTable dtERR = mysql.MySql_GetDataTAble(Query, Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);
                                                if (dtERR != null && dtERR.Rows.Count > 0)
                                                {
                                                    DataRow drERR = dtERR.Rows[0];

                                                    if (Convert.ToInt32(drERR["Project_version"].ToString().Trim()) != 1)
                                                    {
                                                        ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, splitFilteredDevicedata[5] + ";" + splitFilteredDevicedata[6], "P1", "COMMON");
                                                        if (DeviceDataReuslt != null)
                                                        {
                                                            Send_SMS(Remote_IpAddress.ToString(), DatabaseName, StrMobileNumebrs, splitFilteredDevicedata, MachineName);
                                                        }
                                                    }
                                                    else if (drERR["Status"].ToString().Trim() != splitFilteredDevicedata[6].Trim())
                                                    {
                                                        ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, splitFilteredDevicedata[5] + ";" + splitFilteredDevicedata[6], "P2", "COMMON");
                                                        if (DeviceDataReuslt != null)
                                                        {
                                                            Send_SMS(Remote_IpAddress.ToString(), DatabaseName, StrMobileNumebrs, splitFilteredDevicedata, MachineName);
                                                        }
                                                    }
                                                    else
                                                    {
                                                        ErrorLog.Log("Condition Fail", splitFilteredDevicedata[3].Trim());
                                                        DeviceDataReuslt = null;
                                                    }
                                                    //else
                                                    //{
                                                    //    bool DateCheck = false;
                                                    //    ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, splitFilteredDevicedata[5] + ";" + splitFilteredDevicedata[6], "P3", IMEI);
                                                    //    if (LastValidData != null && LastValidData.Rows.Count > 0)
                                                    //    {
                                                    //        DataRow dr = LastValidData.Rows[0];

                                                    //        string Date_F_latest = dr["Date_S"].ToString().Split(' ')[0] + " " + dr["Time_S"].ToString();
                                                    //        try
                                                    //        {
                                                    //            //Date_F_latest = Convert.ToDateTime(Date_F_latest).ToString("yyyy-MM-dd HH:mm:sss");
                                                    //            ValidDataDateTime = Convert.ToDateTime(Date_F_latest);
                                                    //            ValidDataDateTime = ConvertToDate_Time(Date_F_latest);
                                                    //            DateCheck = true;
                                                    //        }
                                                    //        catch
                                                    //        {
                                                    //            DateCheck = false;
                                                    //            ActionLog.Log("000.000.000.000", EventLog_VS.LoadInDatabase, "ConvertToDate_Time " + Date_F_latest, "ER", "COMMON");
                                                    //        }

                                                    //        //ValidDataDateTime = ConvertToDate_Time(Date_F_latest);
                                                    //    }
               
                                                    //    if (LastErrorData != null && LastErrorData.Rows.Count > 0)
                                                    //    {
                                                    //        DataRow dr = LastErrorData.Rows[0];
                                                    //        string Date_F_latest = dr["Date_S"].ToString().Split(' ')[0] + " " + dr["Time_S"].ToString();
                                                    //        try
                                                    //        {
                                                    //            //Date_F_latest = Convert.ToDateTime(Date_F_latest).ToString("yyyy-MM-dd HH:mm:sss");
                                                    //            ErrorDataDateTime = Convert.ToDateTime(Date_F_latest);
                                                    //            //ErrorDataDateTime = ConvertToDate_Time(Date_F_latest);
                                                    //            DateCheck = true;
                                                    //        }
                                                    //        catch
                                                    //        {
                                                    //            DateCheck = false;
                                                    //            ActionLog.Log("000.000.000.000", EventLog_VS.LoadInDatabase, "ConvertToDate_Time " + Date_F_latest, "ER", "COMMON");
                                                    //        }
                                                    //        //ErrorDataDateTime = ConvertToDate_Time(Date_F_latest);
                                                    //    }
                                                    //    if (DateCheck == true)
                                                    //    {
                                                    //        TimeSpan ts = ValidDataDateTime - ErrorDataDateTime;
                                                    //        ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, ValidDataDateTime + "-" + ErrorDataDateTime + "=" + ts.TotalSeconds, "P6", "COMMON");
                                                    //        if (ts.TotalSeconds < 0)
                                                    //        {
                                                    //            ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, splitFilteredDevicedata[5] + ";" + splitFilteredDevicedata[6], "P4", "COMMON");
                                                    //            if (DeviceDataReuslt != null)
                                                    //            {
                                                    //                Send_SMS(Remote_IpAddress.ToString(), DatabaseName, StrMobileNumebrs, splitFilteredDevicedata, MachineName);
                                                    //            }
                                                    //        }
                                                    //        else
                                                    //        {
                                                    //            ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, splitFilteredDevicedata[5] + ";" + splitFilteredDevicedata[6], "P5", "COMMON");
                                                    //            DeviceDataReuslt = null;
                                                    //        }
                                                    //    }
                                                    //}


                                                }
                                                else
                                                {
                                                    ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, splitFilteredDevicedata[5] + ";" + splitFilteredDevicedata[6], "P4", IMEI);
                                                    if (DeviceDataReuslt != null)
                                                    {
                                                        Send_SMS(Remote_IpAddress.ToString(), DatabaseName, StrMobileNumebrs, splitFilteredDevicedata, MachineName);
                                                    }
                                                }
                                            }
                                            //else
                                            //{
                                            //    ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, splitFilteredDevicedata[5] + ";" + splitFilteredDevicedata[6], "P3", IMEI);
                                            //    if (DeviceDataReuslt != null)
                                            //    {
                                            //        Send_SMS(Remote_IpAddress.ToString(), DatabaseName, StrMobileNumebrs, splitFilteredDevicedata, MachineName);
                                            //    }
                                            //}
                                        }
                                        catch (Exception Errordata)
                                        {
                                            ErrorLog.Log_Exception(Errordata, "DBProcess");
                                            DeviceDataReuslt = null;
                                        }
                                        isDeviceData = false;
                                    }
                                    else if (packetLength > 10)
                                    {
                                        DeviceDataReuslt = db.ValidDataResult_ByDataType(splitFilteredDevicedata, Devicetype);
                                        isDeviceData = true;
                                    }
                                    else
                                    {
                                        DeviceDataReuslt = null;

                                    }



                                    if (DeviceDataReuslt == null || DeviceDataReuslt[0] == null && DeviceDataReuslt[1] == null && DeviceDataReuslt[2] == null)
                                    {
                                        ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, Devicedata, "NL", IMEI + "_ERROR_DATA");
                                    }
                                    else if (DeviceDataReuslt != null && DeviceDataReuslt.Length == 3 && DeviceDataReuslt[0] != "" && DeviceDataReuslt[1] != "" && DeviceDataReuslt[2] != "")
                                    {
                                        Query = DeviceDataReuslt[0];
                                        string[] FieldName = DeviceDataReuslt[1].Split(',');
                                        string[] FieldValue = DeviceDataReuslt[2].Split(',');

                                        if (connType == 0 && MySql_CustomerDB_Connection_String != string.Empty)
                                        {
                                            if (Query != string.Empty && FieldName.Length == FieldValue.Length)
                                            {
                                                if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                                                {
                                                    ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, Query, "ER", "COMMON");
                                                }
                                                else
                                                {
                                                    updateIpTable(IMEI, Remote_IpAddress, true);
                                                    loadLatestdata(IMEI, isDeviceData, formatType, MySql_CustomerDB_Connection_String, Remote_IpAddress);
                                                }
                                            }
                                            else
                                            {
                                                if (Query != string.Empty || FieldName.Length == FieldValue.Length)
                                                    ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, "Field Length: " + FieldName.Length + ";FieldValue Length: " + FieldValue.Length + ";Query: " + Query, "ER", "COMMON");

                                            }

                                        }
                                    }
                                    else
                                    {
                                        try
                                        {
                                            ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, DeviceDataReuslt[0] + ";" + DeviceDataReuslt[1] + ";" + DeviceDataReuslt[2], "NL", "COMMON");
                                        }
                                        catch
                                        {
                                            ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, "DeviceDataReuslt", "ER", "COMMON");
                                        }
                                    }



                                }
                                catch (Exception ec)
                                {
                                    ErrorLog.Log_Exception(ec, IMEI + ";InsertinDB(string Devicedata, string Remote_IpAddress) 1");
                                }
                            }

                        }
                    }
                }
                else
                {
                    ActionLog.Log(Remote_IpAddress, EventLog_VS.DeviceData, "Length : " + SplitDevicedata.Length.ToString() + " ; Data: " + SplitDevicedata[1].ToString(), "ER", "COMMON");
                }
            }
            catch (Exception ec)
            {
                ErrorLog.Log_Exception(ec, IMEI + ";InsertinDB(string Devicedata, string Remote_IpAddress)2");
            }

        }
        private void loadLatestdata(string IMEI, bool isDeviceTable, int format, string MySql_CustomerDB_Connection_String, string Remote_IpAddress)
        {
            //devicedata_table
            try
            {
                string Query = string.Empty;
                string TableName = string.Empty;
                string queryVal = "'";

                if (isDeviceTable == true)
                {

                    Query = GetDatabaseInformation.GetLatestDeviceData(format, IMEI);

                    DataTable dt = mysql.MySql_GetDataTAble(Query, Remote_IpAddress, IMEI, MySql_CustomerDB_Connection_String);
                    if (dt == null || dt.Rows.Count < 1)
                    {
                        ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, IMEI + " No records to load - Query: " + Query, "ER", "COMMON");
                        return;
                    }

                    DataRow dr = dt.Rows[0];
                    string IMEI_latest = dr["IMEI"].ToString();
                    string Date_F_latest = dr["Date_F"].ToString();
                    Date_F_latest = ConvertToDate(Date_F_latest);
                    string Time_F_latest = dr["Time_F"].ToString();
                    string Power_latest = dr["Power"].ToString();
                    string WindSpeed_latest = dr["WindSpeed"].ToString();
                    string Status_latest = dr["Status"].ToString();
                    string G1_Max_latest = dr["G1_Max"].ToString();
                    string G1_Min_latest = dr["G1_Min"].ToString();
                    string G2_Max_latest = dr["G2_Max"].ToString();
                    string G2_Min_latest = dr["G2_Min"].ToString();
                    string Date_S_latest = dr["Date_S"].ToString();
                    Date_S_latest = ConvertToDate(Date_S_latest);
                    string Time_S_latest = dr["Time_S"].ToString();

                    Query = "update devicedata_table Set Date_F = '" + Date_F_latest + "', Time_F = '" + Time_F_latest + "', Power = '" + Power_latest + "', WindSpeed= '" + WindSpeed_latest + "', Status= '" + Status_latest + "', G1_Max= '" + G1_Max_latest + "', G1_Min= '" + G1_Min_latest + "', G2_Max= '" + G2_Max_latest + "', G2_Min= '" + G2_Min_latest + "', Date_S= '" + Date_S_latest + "', Time_S= '" + Time_S_latest + "' Where IMEI = '" + IMEI + "'";

                    // Query  = "insert into devicedata_table ( " + GetDatabaseInformation.LatestDeviceData + ") VALUES (" + queryVal + ")";

                    if (mysql.MySql_insertData(Query, GetDatabaseInformation.MySql_MasterDB_Connection_String) == false)
                    {
                        ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, "Latest Data " + Query, "ER", "COMMON");
                    }

                }
                else
                {
                    Query = GetDatabaseInformation.GetLatestErrorData(format, IMEI);

                    DataTable dt = mysql.MySql_GetDataTAble(Query, Remote_IpAddress, IMEI, MySql_CustomerDB_Connection_String);
                    if (dt == null || dt.Rows.Count < 1)
                    {
                        ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, IMEI + " No records to load", "ER", "COMMON");
                        return;
                    }

                    DataRow dr = dt.Rows[0];
                    string IMEI_latest = dr["IMEI"].ToString();
                    string Date_F_latest = dr["Date_F"].ToString();
                    Date_F_latest = ConvertToDate(Date_F_latest);
                    string Time_F_latest = dr["Time_F"].ToString();

                    string Project_Version_latest = dr["Project_Version"].ToString();
                    string Status_latest = dr["Status"].ToString();
                    
                    string Date_S_latest = dr["Date_S"].ToString();
                    Date_S_latest = ConvertToDate(Date_S_latest);
                    string Time_S_latest = dr["Time_S"].ToString();

                    Query = "update errordata_table Set Date_F = '" + Date_F_latest + "', Time_F = '" + Time_F_latest + "', Status = '" + Status_latest + "', Project_Version = '" + Project_Version_latest + "', Date_S= '" + Date_S_latest + "', Time_S= '" + Time_S_latest + "' Where IMEI = '" + IMEI + "'";
                    //IMEI, Date_F, Time_F, Status, Project_Version, Date_S, Time_S
                    //Query = "insert into errordata_table ( " + GetDatabaseInformation.LatestDeviceData + ") VALUES (" + queryVal + ")";

                    if (mysql.MySql_insertData(Query, GetDatabaseInformation.MySql_MasterDB_Connection_String) == false)
                    {
                        ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, "Latest Error Data " + Query, "ER", "COMMON");
                    }
                }
            }
            catch (Exception ec)
            {
                ErrorLog.Log_Exception(ec, "loadLatestdata()");
            }
        }

        private DateTime ConvertToDate_Time(string Date_Time)
        {
            string RowValue = Date_Time;
            try
            {
                RowValue = Convert.ToDateTime(RowValue).ToString("yyyy-MM-dd HH:mm:sss");
            }
            catch
            {
                RowValue = DateTime.Now.ToString("yyyy-MM-dd HH:mm:sss");
                ActionLog.Log("000.000.000.000", EventLog_VS.LoadInDatabase, "ConvertToDate_Time " + Date_Time, "ER", "COMMON");
            }
            DateTime Dt = DateTime.ParseExact(RowValue, "yyyy-MM-dd HH:mm:sss", System.Globalization.CultureInfo.InvariantCulture);
            return Convert.ToDateTime(Dt);
        }

        private string ConvertToDate(string Date_Time)
        {
            string RowValue = Date_Time;
            try
            {
                RowValue = Convert.ToDateTime(RowValue.Split(' ')[0]).ToString("yyyy-MM-dd");
            }
            catch
            {
                RowValue = DateTime.Now.ToString("yyyy-MM-dd");

            }
            return RowValue;
        }
        private void updateIpTable(string IMEI, string Remote_IpAddress, bool Newdatarival)
        {
            try
            {

                string Field = db.IpTable_Filed;
                string Query = "Select IP_Address From ip_table where IMEI = " + IMEI;
                string queryVal;
                //"IMEI, IP_Address, Date_Of_Listener, Date_Stamp_IP, Date_Stamp_Data";
                string IP_Address = mysql.MySql_GetSingleData(Query, Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);
                // DateTime dtNow = DateTime.Now.ToString("yy/MM/dd HH:mm:ss");
                if (IP_Address != "-1")
                {
                    if (IP_Address == string.Empty || IP_Address == null)
                    {
                        //IMEI, IP_Address, Date_Of_Listener, Date_Stamp_IP, Date_Stamp_Data
                        //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query + " + nullVal", "OK", "COMMON"); //spliVal[1].Trim().ToString());
                        queryVal = "'" + IMEI + "','" + Remote_IpAddress + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'";
                        Query = "insert into ip_table( " + Field + ") VALUES (" + queryVal + ")";

                        if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                            ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());

                    }
                    else if (IP_Address != Remote_IpAddress)
                    {
                        queryVal = "IP_Address = " + "'" + Remote_IpAddress + "'," + "Date_Stamp_IP = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'," + "Date_Stamp_Data = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'";
                        Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + IMEI + "'";

                        if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                            ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                    }
                    else if (Newdatarival == true)
                    {
                        queryVal = "Date_Stamp_Data = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'";
                        Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + IMEI + "'";

                        if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                            ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                    }
                }

            }
            catch (Exception ec)
            {
                ErrorLog.Log_Exception(ec, "updateIpTable(string IMEI, string Remote_IpAddress)");
                return;
            }
        }


    }




}
