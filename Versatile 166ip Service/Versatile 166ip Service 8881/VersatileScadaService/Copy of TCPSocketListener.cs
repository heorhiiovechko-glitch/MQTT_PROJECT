using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Text;
using System.IO;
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
        public static String DEFAULT_FILE_STORE_LOC = "C:\\VersatileGPRSScada\\";
        private int connType = 0;
        public static string MySqldbName = "";
        public string SQL_Connection_String = "Data Source=INDOWIND;Initial Catalog=versatile_scada;User ID=versatile;Password=Versa@123";
        public string MySql_Connection_String = GetMySqlDatabaseName();//"SERVER=localhost;DATABASE=pioneerscada;username=windmill;password=WIND#123;";

        //public string MySql_Connection_String = "SERVER=localhost;DATABASE=test;username=root;password=root";
        //public string MySql_Connection_String_old = "SERVER=localhost;DATABASE=pioneerscada;username=root;password=pioneer@123";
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

        static public string GetMySqlDatabaseName()
        {
            string ConnectionString = "";
            try
            {
                // C:\Program Files (x86)\Versatile Automation\VersatileScada\VesatileApp.exe.config
                string path = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath);
                string FileName = path + "\\" + "VersatileApp.exe.config";
                string text = File.ReadAllText(FileName);
                string[] s3 = text.Split('$');
                MySqldbName = s3[7];
                ConnectionString = "SERVER=localhost;DATABASE=" + MySqldbName + ";username=windmill;password=WIND#123;";
                //ActionLog.Log("LocalDatabase", EventLog_VS.RemoteEndpoint, "SERVER=localhost;DATABASE=" + MySqldbName + ";username=windmill;", "OK", "COMMON");
            }
            catch (Exception dber)
            {
                ActionLog.Log("LocalDatabase", EventLog_VS.RemoteEndpoint, dber.Message, "ER", "COMMON");
                ErrorLog.Log_Exception(dber, dber.Message);
                ConnectionString = "SERVER=localhost;DATABASE=versatile;username=windmill;password=WIND#123;";
            }
            return ConnectionString;
            //"SERVER=localhost;DATABASE=pioneerscada;username=windmill;password=WIND#123;";
            //return ip;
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

                Timer t = new Timer(new TimerCallback(CheckClientCommInterval),
                    null, 15000, 15000);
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
                        if (se.Message != "An established connection was aborted by the software in your host machine")
                            ErrorLog.Log_Exception(se, "Remote_IpAddress()");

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
                ErrorLog.Log_Exception(ec, "StopSocketListener()");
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
                    try
                    {
                        data = Encoding.ASCII.GetString(byteBuffer, 0, size).Split(s)[0];
                    }
                    catch { data = string.Empty; }
                    if (data != string.Empty)
                    {
                        string[] spliVal = data.Split(',');
                        string Remote_IpAddress = IPAddress.Parse(((IPEndPoint)m_clientSocket.RemoteEndPoint).Address.ToString()).ToString();
                        string IMEI = spliVal[1].Trim().ToString();
                        if (IMEI.Length == 15)
                        {
                            ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, data, "Ok", IMEI);
                            if (spliVal.Length >= 1)
                            {
                                if (MySqldbName != "" && MySqldbName != "#EMPTY#")
                                {
                                    if (connType == 0)
                                    {
                                        insertinDB_Mysql(data, 1);
                                    }
                                    else
                                    {
                                        insertinDB_SQL(data, 2);
                                    }
                                }
                            }

                        }
                    }
                }

            }
            catch (Exception ec)
            {
                ErrorLog.Log_Exception(ec, "ParseReceiveBuffer1()");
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

        ////



        /// <summary>
        /// PIONEER MySQL DATABASE method
        /// </summary>
        private void insertinDB_Mysql(string val, int type)
        {
           
            string queryVal = "'";
            string Query = string.Empty;
            string Field = string.Empty;
            string IMEI = string.Empty;
            try
            {

                string[] spliVal = null;
                int packetLength = 0;
                string Remote_IpAddress = IPAddress.Parse(((IPEndPoint)m_clientSocket.RemoteEndPoint).Address.ToString()).ToString();

                //check the type by IMEI
                int deviceType = 0;

                string[] ReturnValue = val.Split('$', '#');

                for (int j = 0; j < ReturnValue.Length; j++)
                {
                    if (ReturnValue[j] != "")
                    {
                        queryVal = "'";
                        Query = string.Empty;
                        Field = string.Empty;
                        try
                        {
                            string _Val = ReturnValue[j];
                            spliVal = _Val.Split(',');
                            packetLength = spliVal.Length;
                            IMEI = spliVal[1];
                        }
                        catch { IMEI = string.Empty; }
                        try
                        {
                            if (IMEI != string.Empty && IMEI.Length == 15)
                            {

                                //// Here am Updating IP address for exisiting IMEI if Last ippaddress is changed
                                try
                                {
                                    string CheckName;
                                    try
                                    {
                                        CheckName = spliVal[0].Trim().Substring(0, 2);

                                        if (CheckName == "WT")
                                        {
                                            Field = "IMEI,Date,Time,IP_Address";
                                            Query = "Select IP_Address From ip_table where IMEI = " + spliVal[1].Trim().ToString().ToString();
                                            string IP_Address = pioneerscada_SelectQuerry(Query, Remote_IpAddress, spliVal[1].Trim().ToString());
                                            if (IP_Address != "-1")
                                            {
                                                if (IP_Address == string.Empty || IP_Address == null)
                                                {
                                                    //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query + " + nullVal", "OK", "COMMON"); //spliVal[1].Trim().ToString());
                                                    queryVal = "'" + spliVal[1].Trim().ToString() + "','" + DateTime.Now.ToString("yy/MM/dd") + "','" + DateTime.Now.ToString("HH:mm:ss") + "','" + Remote_IpAddress + "'";
                                                    Query = "insert into ip_table( " + Field + ") VALUES (" + queryVal + ")";

                                                    if (pioneerscada_insertData(Query) == false)
                                                         ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());

                                                }
                                                else if (IP_Address != Remote_IpAddress)
                                                {
                                                    queryVal = "IP_Address = " + "'" + Remote_IpAddress + "'," + "Date = '" + DateTime.Now.ToString("yy/MM/dd") + "',Time = '" + DateTime.Now.ToString("HH:mm:ss") + "'";
                                                    Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + spliVal[1].Trim().ToString() + "'";

                                                    if (pioneerscada_insertData(Query) == false)
                                                        ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());

                                                }
                                            }
                                        }
                                    }
                                    catch { CheckName = ""; }
                                }
                                catch (Exception ec)
                                {
                                    return;
                                    //ErrorLog.Log_Exception(ec, "IPTableUpdtae: " + Query);

                                }

                                /////Here am updating Valid value from the IMEI
                                queryVal = "'";
                                Query = string.Empty;
                                Field = string.Empty;
                                if (IMEI != string.Empty && spliVal[0] == "WTWMD" && (spliVal[4] == "WTP" || spliVal[4] == "WTD"))
                                {

                                    ////Validatin the Type by Packets Length.
                                    if (spliVal.Length >= packetLength)
                                    {

                                        if (packetLength == 31) //tYPE2
                                        {
                                            for (int k = 0; k < packetLength; k++)
                                            {

                                                string addVal = spliVal[k].Trim();

                                                if (addVal == "")
                                                    addVal = "0";

                                                queryVal = queryVal + addVal;


                                                if (k < packetLength - 1)
                                                    queryVal = queryVal + "','";
                                                else
                                                    queryVal = queryVal + "'";
                                            }
                                            Field = "Message_ID,IMEI,Date_F,Time_F,Project_Version,ID_Number,Power,WindSpeed,GRPM,RRPM,G1_Temp,G2_Temp,G3_Temp,G4_Temp,G5_Temp,G6_Temp,Rphase_Volt,Yphase_Volt,Bphase_Volt, Rphase_Current,Yphase_Current,Bphase_Current,Power_factor,G1_Kwh,G2_Kwh,IMport_Kwh,G1_Hours,G2_Hours,Date,Time,Status";
                                            Query = "insert into device_data_f2( " + Field + ") VALUES (" + queryVal + ")";
                                        }
                                        else if (packetLength == 33)//Type4
                                        {
                                            for (int k = 0; k < packetLength; k++)
                                            {
                                                if (k != 30)
                                                {
                                                    string addVal = spliVal[k].Trim();

                                                    if (addVal == "")
                                                        addVal = "0";

                                                    queryVal = queryVal + addVal;


                                                    if (k < packetLength - 1)
                                                        queryVal = queryVal + "','";
                                                    else
                                                        queryVal = queryVal + "'";
                                                }
                                            }
                                            Field = "Message_ID,IMEI,Date_F,Time_F,P1,P2,P3,P4,P5,P6,P7,P8,P9,P10,P11,P12,P13,P15,P16,P17,P18,P19,P20,P21,P22,P23,P24,P25,P26,P27,P28,P29";
                                            Query = "insert into device_data_f4( " + Field + ") VALUES (" + queryVal + ")";
                                        }
                                        else if (packetLength == 66)//Type7
                                        {
                                            for (int k = 0; k < packetLength; k++)
                                            {
                                                string addVal = spliVal[k].Split('k')[0].Trim();
                                                if (k == 2)
                                                {
                                                    string[] splitVal = spliVal[k].Split('.');
                                                    addVal = splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
                                                }
                                                else if (k == 39)
                                                {
                                                    addVal = spliVal[k].Split('.')[0];
                                                }

                                                if (addVal == "" || addVal == " ")
                                                {
                                                    addVal = "0";
                                                }

                                                queryVal = queryVal + addVal;
                                                if (k < packetLength - 1)
                                                    queryVal = queryVal + "','";
                                                else
                                                    queryVal = queryVal + "'";

                                            }
                                            Field = "Message_ID,IMEI,DATE_F,TIME_F,Project_Version,ID_Number,RRPM,GRPM,Windspeed,Date,Time,Active_Power,Reactive_Power,L_N_Voltage_R,L_N_Voltage_Y,L_N_Voltage_B,L_L_Voltage_RY,L_L_Voltage_YB,L_L_Voltage_BR,Rphase_Current,Yphase_Current,Bphase_Current,	Power_factor,Frequency,Active_Total_Gen_Import,Active_Total_Gen_Export,Reactive_Total_Gen_Import,Reactive_Total_Gen_Export,Active_Gen1_Import,Active_Gen1_Export,Reactive_Gen1_Import,Reactive_Gen1_Export,Active_Gen2_Import,Active_Gen2_Export,Reactive_Gen2_Import,Reactive_Gen2_Export,G1_Connected_Counts,G2_Connected_Counts,Gen_Init_Date,Gen_Init_Time,Status,Control_Panel_Temp,Gear_Bearing1_Temp,Gear_Bearing2_Temp,Gear_Box_Oil_Temp,Gen_Winding1_Temp,Gen_Winding2_Temp,Gen_DE_Bearing_Temp,Gen_DE_NDE_Bearing_Temp,Nacelle_Temp,Main_Bearing_Temp,Transformer_Oil_Temp,Nacelle_Position,Cable_Twist,Tip_Pressure,Kwh_Positive,Kwh_Negative,Kvar_Positive,Kvar_Negative,Total_Hours,Operate_Hours,Grid_Failure_Hours,Stopped_Hours,Min3_Wind_Speed,Min3_Wind_Dir,Min3_Active_Power";
                                            Query = "insert into device_data_f7( " + Field + ") VALUES (" + queryVal + ")";
                                        }
                                        else if (packetLength == 63)//Type8
                                        {
                                            for (int k = 0; k < packetLength; k++)
                                            {
                                                string addVal = spliVal[k].Split('k')[0].Trim();
                                                if (k == 2)
                                                {
                                                    string[] splitVal = spliVal[k].Split('.');
                                                    addVal = splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
                                                }
                                                if (addVal == "" || addVal == " ")
                                                {
                                                    addVal = "0";
                                                }

                                                queryVal = queryVal + addVal;
                                                if (k < packetLength - 1)
                                                    queryVal = queryVal + "','";
                                                else
                                                    queryVal = queryVal + "'";

                                            }
                                            Field = "Message_ID,IMEI,DATE_F,TIME_F,Project_Version,ID_Number,GRPM,RRPM,Windspeed,Date,Time,Active_Power,Reactive_Power,L_N_Voltage_R,L_N_Voltage_Y,L_N_Voltage_B,L_L_Voltage_RY,L_L_Voltage_YB,L_L_Voltage_BR,Rphase_Current,Yphase_Current,Bphase_Current,Power_factor,Frequency,Active_Total_Gen_Import,Active_Total_Gen_Export,Reactive_Total_Gen_Import,Reactive_Total_Gen_Export,Active_Gen1_Import,Active_Gen2_Import,Active_Gen1_Export,Active_Gen2_Export,Reactive_Gen1_Import,Reactive_Gen2_Import,Reactive_Gen1_Export,Reactive_Gen2_Export,G1_Connected_Counts,G2_Connected_Counts,Gen_Init_Date,Gen_Init_Time,Status,Control_Panel_Temp,Gear_Bearing1_Temp,Gear_Bearing2_Temp,Gear_Box_Oil_Temp,Gen_Winding1_Temp,Gen_Winding2_Temp,Gen_DE_Bearing_Temp,Gen_DE_NDE_Bearing_Temp,Nacelle_Temp,Nacelle_Position,Cable_Twist,Kwh_Positive,Kwh_Negative,Kvar_Positive,Kvar_Negative,Total_Hours,Operate_Hours,Grid_Failure_Hours,Stopped_Hours,Min3_Wind_Speed,Min3_Wind_Dir,Min3_Active_Power";
                                            Query = "insert into device_data_f8( " + Field + ") VALUES (" + queryVal + ")";
                                        }
                                        else if (packetLength == 7 || packetLength == 8)
                                        {

                                            try
                                            {
                                                Query = "Select Format_type From device_register where IMEI = '" + spliVal[1].Trim().ToString() + "'";
                                                deviceType = Convert.ToInt32(pioneerscada_SelectQuerry(Query, Remote_IpAddress, spliVal[1].Trim().ToString()));
                                                //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "OK", spliVal[1].Trim().ToString());
                                                Query = "";
                                                queryVal = "'" + spliVal[1].Trim().ToString() + "',";
                                                queryVal = queryVal + "'" + spliVal[2].Trim().ToString() + "',";
                                                queryVal = queryVal + "'" + spliVal[3].Trim().ToString() + "',";
                                                queryVal = queryVal + "'" + spliVal[6].Trim().ToString() + "'";
                                                if (deviceType == 2)
                                                {
                                                    Field = "IMEI,Date_F,Time_F,Error";
                                                    Query = "insert into error_data_f2( " + Field + ") VALUES (" + queryVal + ")";
                                                }
                                                else if (deviceType == 4)
                                                {
                                                    Field = "IMEI,Date_F,Time_F,Error";
                                                    Query = "insert into error_data_f4( " + Field + ") VALUES (" + queryVal + ")";
                                                }
                                                else if (deviceType == 7)
                                                {
                                                    Field = "IMEI,Date_F,Time_F,Error";
                                                    Query = "insert into error_data_f7( " + Field + ") VALUES (" + queryVal + ")";
                                                }
                                                else if (deviceType == 8)
                                                {
                                                    Field = "IMEI,Date_F,Time_F,Error";
                                                    Query = "insert into error_data_f8( " + Field + ") VALUES (" + queryVal + ")";
                                                }
                                            }
                                            catch (Exception ec)
                                            {
                                                ErrorLog.Log_Exception(ec, "Device Type : " + deviceType + " ;" + Query);
                                            }

                                        }

                                        //string[] querrySplit = queryVal.Split(',');
                                        //string[] FiledSplit = Field.Split(',');

                                        if (Query != "")// && querrySplit.Length == FiledSplit.Length)
                                        {
                                            if (pioneerscada_insertData(Query) == false)
                                            {
                                                ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                                            }
                                        }
                                        else
                                        {
                                            if (Query != "")//&& querrySplit.Length == FiledSplit.Length)
                                            {
                                                ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, "{ " + IMEI + " } " + "; Data: " + queryVal, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                                            }
                                        }
                                    }
                                    else
                                    {
                                        ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, ReturnValue[j], "ER", "COMMON"); //spliVal[1].Trim().ToString());
                                    }
                                }
                            }
                        }
                        catch (Exception ec) { ErrorLog.Log_Exception(ec, IMEI + ": insertinDB_Exception: " + Query); }
                    }
                }
            }
            catch (Exception ec)
            {
                ErrorLog.Log_Exception(ec, IMEI + ": insertinDB_Exception: " + Query);
            }

        }

        private bool pioneerscada_insertData(string Query)
        {
            string DataBaseName = string.Empty;

            try
            {

                MySqlConnection MyConn2 = new MySqlConnection(MySql_Connection_String);
                MySqlCommand MyCommand2 = new MySqlCommand(Query, MyConn2);
                MySqlDataReader MyReader2;
                MyConn2.Open();
                try
                {
                    MyReader2 = MyCommand2.ExecuteReader();
                    MyConn2.Close();
                }
                catch (Exception ec)
                {
                    ErrorLog.Log_Exception(ec, Query + ec.Message + " pioneerscada_insertData_exception1");
                    MyConn2.Close();
                }
                return true;
            }
            catch (Exception ec)
            {

                ErrorLog.Log_Exception(ec, Query + ec.Message + " pioneerscada_insertData_exception2");
                return false;

            }
        }

        private string pioneerscada_SelectQuerry(string Query, string Remote_IpAddress, string FolderName)
        {
            try
            {
                MySqlConnection MyConn2 = new MySqlConnection(MySql_Connection_String);
                MySqlCommand MyCommand2 = new MySqlCommand(Query, MyConn2);

                MyConn2.Open();
                string type = "";
                try
                {

                    MySqlDataReader reader = MyCommand2.ExecuteReader();
                    while (reader.Read())
                    {
                        type = reader[0].ToString();
                    }
                    MyConn2.Close();
                }
                catch (Exception ec)
                {
                    type = "-1";
                    ErrorLog.Log_Exception(ec, Query + ec.Message + " pioneerscada_insertData_exception1");
                    MyConn2.Close();
                }
                //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query + " :" + type, "OK", "COMMON"); //FolderName);
                return type;
            }
            catch (Exception ec)
            {
                //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //FolderName);
                ErrorLog.Log_Exception(ec, Query + ec.Message + " pioneerscada_insertData_exception1");
                return "-1";

            }
        }




        /// <summary>
        /// INDOWIND SQL DATABASE method
        /// </summary>


        private void insertinDB_SQL(string val, int type)
        {
            try
            {
                string queryVal = "'"; string Query = ""; string Field = ""; string[] spliVal = null; int packetLength = 0; decimal x = 0;

                string Remote_IpAddress = IPAddress.Parse(((IPEndPoint)m_clientSocket.RemoteEndPoint).Address.ToString()).ToString();
                int deviceType = 0;


                //Step 1: Split the Vaue

                string[] ReturnValue = val.Split('$', '#');
                for (int j = 0; j < ReturnValue.Length; j++)
                {
                    if (ReturnValue[j] != "")
                    {
                        queryVal = "'";
                        Query = "";
                        Field = "";
                        try
                        {
                            spliVal = ReturnValue[j].Split(',');
                            packetLength = spliVal.Length;
                        }
                        catch { }

                        if (spliVal[1].Length == 15)
                        {
                            try
                            {
                                string CheckName;
                                try
                                {
                                    CheckName = spliVal[0].Trim().Substring(0, 2);
                                }
                                catch { CheckName = ""; }
                                if (CheckName == "WT")
                                {
                                    Field = "IMEI,Date,Time,IP_Address";
                                    Query = "Select IP_Address From [ip_table] where IMEI = " + spliVal[1].Trim().ToString().ToString();
                                    string IP_Address = INDWIND_SQL_SelectQuerry(Query, Remote_IpAddress, spliVal[1].Trim().ToString());
                                    if (IP_Address != "-1")
                                    {
                                        if (IP_Address == "" || IP_Address == null)
                                        {
                                            // ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query + " + nullVal", "OK", "COMMON"); //spliVal[1].Trim().ToString());
                                            queryVal = "'" + spliVal[1].Trim().ToString() + "','" + DateTime.Now.ToString("yy/MM/dd") + "','" + DateTime.Now.ToString("HH:mm:ss") + "','" + Remote_IpAddress + "'";
                                            Query = "insert into [ip_table]( " + Field + ") VALUES (" + queryVal + ")";

                                            if (INDWIND_SQL_insertData(Query) == false)
                                            {
                                                // ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "OK", "COMMON"); //spliVal[1].Trim().ToString());
                                                //else
                                                ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                                            }
                                        }
                                        else if (IP_Address != Remote_IpAddress)
                                        {
                                            queryVal = "IP_Address = " + "'" + Remote_IpAddress + "'," + "Date = '" + DateTime.Now.ToString("yy/MM/dd") + "',Time = '" + DateTime.Now.ToString("HH:mm:ss") + "'";
                                            Query = "Update [ip_table] set " + queryVal + " where IMEI =" + "'" + spliVal[1].Trim().ToString() + "'";

                                            if (INDWIND_SQL_insertData(Query) == false)
                                            {
                                                //    ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "OK", "COMMON"); //spliVal[1].Trim().ToString());
                                                //else
                                                ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                                            }
                                        }
                                    }
                                }
                            }
                            catch (Exception ec)
                            {
                                ErrorLog.Log_Exception(ec, "IPTableUpdtae: " + Query);
                            }

                            queryVal = "'";
                            Query = "";
                            Field = "";

                            if (spliVal[0] == "WTWMD" && (spliVal[4] == "WTN" || spliVal[4] == "WTV" || spliVal[4] == "WTP"))
                            {

                                if (spliVal.Length >= packetLength)
                                {
                                    if (packetLength == 44) //tYPE2
                                    {
                                        for (int k = 0; k < packetLength; k++)
                                        {
                                            queryVal = queryVal + spliVal[k];
                                            if (k < packetLength - 1)
                                                queryVal = queryVal + "','";
                                            else
                                                queryVal = queryVal + "'";
                                        }
                                        Field = "Message_ID,IMEI,Date_F,Time_F,Project_Version,ID_Number,GRPM,RRPM,WindSpeed,Power,G1_Temp,G2_Temp,G3_Temp,G4_Temp,G5_Temp,G6_Temp,Rphase_Volt,Yphase_Volt,Bphase_Volt,Rphase_Current,Yphase_Current,Bphase_Current,Power_factor,G1_Kwh,G2_Kwh,Import_Kwh,G1_Hours,G2_Hours,Date,Time,Yaw_angle,twist_pulse,Status,Cap1,Cap2,Cap3,Cap4,A1,A2,A3,A4,A5,A6,A7";
                                        Query = "insert into [device2b_4] ( " + Field + ") VALUES (" + queryVal + ")";

                                        string[] querrySplit = queryVal.Split(',');
                                        string[] FiledSplit = Field.Split(',');
                                        char[] s = "'".ToCharArray();

                                        for (int k = 23; k <= 27; k++)
                                        {
                                            string[] valu = querrySplit[k].ToString().Split(s);
                                            try
                                            {
                                                x = Convert.ToDecimal(valu[1].ToString());
                                            }
                                            catch (Exception ex)
                                            {
                                                ErrorLog.Log_Exception(ex, spliVal[1] + " : " + k.ToString() + " == " + valu[1].ToString());
                                                ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query + ": " + queryVal, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                                                Query = "-1";
                                                queryVal = querrySplit[k];
                                                break;
                                            }
                                        }

                                    }
                                    else if (packetLength == 41) //tYPE2
                                    {
                                        for (int k = 0; k < packetLength; k++)
                                        {
                                            queryVal = queryVal + spliVal[k];
                                            if (k < packetLength - 1)
                                                queryVal = queryVal + "','";
                                            else
                                                queryVal = queryVal + "'";
                                        }
                                        Field = "Message_ID,IMEI,Date_F,Time_F,Project_Version,ID_Number,GRPM,RRPM,WindSpeed,Pitch,Status,Date,Time,Power,Rphase_Volt,Yphase_Volt,Bphase_Volt,Rphase_Current,Yphase_Current,Bphase_Current,Power_factor,Frequency,PAT_Gen0,PAT_Gen1,PAT_Gen2,PAT_Total,Total_Hours,Line,Line_Ok,Turbine_Ok,Run_hours,Gen1_hours,Gen2_hours,Ambient,GEN1,GEN2,Gear,hydralic,T1,T2,T3";
                                        Query = "insert into [device5_7] ( " + Field + ") VALUES (" + queryVal + ")";


                                        string[] querrySplit = queryVal.Split(',');
                                        string[] FiledSplit = Field.Split(',');
                                        char[] s = "'".ToCharArray();
                                        for (int k = 23; k <= 32; k++)
                                        {
                                            string[] valu = querrySplit[k].ToString().Split(s);
                                            try
                                            {
                                                x = Convert.ToDecimal(valu[1].ToString());
                                            }
                                            catch (Exception ex)
                                            {
                                                ErrorLog.Log_Exception(ex, spliVal[1] + " : " + k.ToString() + " == " + valu[1].ToString());
                                                ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query + ": " + queryVal, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                                                Query = "-1";
                                                queryVal = querrySplit[k];
                                                break;
                                            }
                                        }
                                    }
                                    else if (packetLength == 7)
                                    {
                                        try
                                        {

                                            Query = "";
                                            queryVal = "";
                                            queryVal = "'";//; + spliVal[1].Trim().ToString() + "',";
                                            for (int k = 0; k < packetLength; k++)
                                            {
                                                queryVal = queryVal + spliVal[k];
                                                if (k < packetLength - 1)
                                                    queryVal = queryVal + "','";
                                                else
                                                    queryVal = queryVal + "'";
                                            }
                                            //if (deviceType == 2)
                                            {
                                                Field = "Message_ID,IMEI,Date_F,Time_F,Project_Version,ID_Number,Status";
                                                Query = "insert into [error_table] ( " + Field + ") VALUES (" + queryVal + ")";
                                            }
                                            //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.SelectFromDatabase, "Device Type : " + deviceType + " ;" + Query, "OK", "COMMON"); //spliVal[1].Trim().ToString());
                                        }
                                        catch (Exception ec)
                                        {
                                            ErrorLog.Log_Exception(ec, "Device Type : " + deviceType + " ;" + Query);
                                        }

                                    }

                                    try
                                    {
                                        if (Query != "" && Query != "-1")
                                        {
                                            if (INDWIND_SQL_insertData(Query) == false)
                                            {
                                                //    ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "OK", "COMMON"); //spliVal[1].Trim().ToString());
                                                //else
                                                ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                                            }

                                        }
                                        else if (Query == "-1")
                                        {
                                            ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query + ": " + queryVal, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                                        }
                                    }
                                    catch (Exception ec)
                                    {
                                        ErrorLog.Log_Exception(ec, "ValidationError : " + Query);
                                    }

                                }
                                else
                                {
                                    ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, ReturnValue[j], "ER", "COMMON"); //spliVal[1].Trim().ToString());
                                    //ErrorLog.Log(Query, "insertinDB:Received Bytes less than 31 Bytes" + spliVal.Length);
                                }//

                            }
                        }
                    }
                }
            }
            catch (Exception ec)
            {
                //ErrorLog.Log_Exception(ec, "insertinDB_Exception: " + Query);
            }


        }

        private bool INDWIND_SQL_insertData(string Query)
        {
            try
            {
                SqlConnection MyConn2 = new SqlConnection(SQL_Connection_String);
                SqlCommand MyCommand2 = new SqlCommand(Query, MyConn2);
                SqlDataReader MyReader2;
                MyConn2.Open();
                MyReader2 = MyCommand2.ExecuteReader();
                MyConn2.Close();
                return true;
            }
            catch (Exception ec)
            {
                ErrorLog.Log_Exception(ec, "pioneerscada_SelectQuerry");
                return false;
            }
        }

        private string INDWIND_SQL_SelectQuerry(string Query, string Remote_IpAddress, string FolderName)
        {
            try
            {
                SqlConnection MyConn2 = new SqlConnection(SQL_Connection_String);
                SqlCommand MyCommand2 = new SqlCommand(Query, MyConn2);

                MyConn2.Open();
                string type = "";
                SqlDataReader reader = MyCommand2.ExecuteReader();
                while (reader.Read())
                {
                    type = reader[0].ToString();
                }
                MyConn2.Close();
                //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query + " :" + type, "OK", "COMMON"); //FolderName);
                return type;
            }
            catch (Exception ec)
            {
                ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //FolderName);
                ErrorLog.Log_Exception(ec, "pioneerscada_SelectQuerry");
                return "-1";

            }
        }
    }
}
