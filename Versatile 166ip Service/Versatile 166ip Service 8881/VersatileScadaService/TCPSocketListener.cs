using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Text;
using System.IO;
using System.Data;
//using MySql.Data.MySqlClient;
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
                    new Thread(new ThreadStart(SocketListenerThreadStart_1));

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
                //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "New Thread Started", "OK", "Thread");
                string data = string.Empty;
                int i = 0;
                while (!m_stopClient && i < 3000)
                {
                    try
                    {
                        size = m_clientSocket.Receive(byteBuffer);
                        if (size > 1)
                        {
                            m_currentReceiveDateTime = DateTime.Now;

                            data = ParseReceiveBuffer(byteBuffer, size);

                        }
                    }
                    catch (SocketException er)
                    {
                       //@@ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 5 : " + " Exception :" + er.Message, "OK", "Exception");
                    }

                    i = i + 100;
                }
                
                t.Change(Timeout.Infinite, Timeout.Infinite);
                t = null;


                string IMEI = string.Empty;
                if (!string.IsNullOrEmpty(data))
                {
                    IMEI = new TCPListenerClientData().ClientDataReturn(data, Remote_IpAddress);// ParseReceiveBuffer(byteBuffer, size);
                                                                                                //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint,"CustomCommand Step 1: " + IMEI, "OK", "Thread");
                    if (!string.IsNullOrEmpty(IMEI))
                    {
                        //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 2 : " + IMEI, "OK", "Thread");
                        string Query = string.Empty;
                        try
                        {
                            Query = "Select " + common.Device_Field + " From device_register where IMEI = '" + IMEI + "'";
                            DataTable dt = new MySqlDatabase().MySql_GetDataTAble(Query, Remote_IpAddress, IMEI, common.MySql_MasterDB_Connection_String);

                            if (dt != null && dt.Rows.Count > 0)
                            {
                                DataRow dr = dt.Rows[0];
                                int Devicetype = Convert.ToInt32(dr["Format_Type"].ToString().Trim());
                                string DatabaseName = dr["db_name"].ToString().Trim();
                                string MySql_CustomerDB_Connection_String = "SERVER=" + common.sqlserver + ";DATABASE=" + DatabaseName + ";PORT=" + common.sqlport + ";username=" + common.username + ";password=" + common.password + ";";
                                Query = "Select * From device_status where IMEI = '" + IMEI + "'";
                                dt = new MySqlDatabase().MySql_GetDataTAble(Query, Remote_IpAddress, IMEI, MySql_CustomerDB_Connection_String);
                                if (dt != null && dt.Rows.Count > 0)
                                {
                                    DataRow dr1 = dt.Rows[0];
                                    //Record_Index, IMEI, machine_state, machine_state_Z, Timestamp
                                    string M_state = dr1["machine_state"].ToString();
                                    string M_state1 = dr1["machine_state_Z"].ToString();
                                    if (M_state == "0" && M_state == M_state1)
                                    {
                                        byte[] bytes = Encoding.ASCII.GetBytes("$CFG<Start>");
                                        m_clientSocket.Send(bytes);
                                        ////@@ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 3 : " + IMEI + " $CFG<Start>", "OK", "Thread");
                                        Query = "Update device_status Set machine_state = '0' , machine_state_Z = '-1' , Timestamp = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'  where IMEI = '" + IMEI + "'";
                                        new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                                    }
                                    else if (M_state == "1" && M_state == M_state1)
                                    {
                                        byte[] bytes = Encoding.ASCII.GetBytes("$CFG<Pause>");
                                        m_clientSocket.Send(bytes);
                                        ////@@ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 3 : " + IMEI + " $CFG<Pause>", "OK", "Thread");
                                        Query = "Update device_status Set machine_state = '1' , machine_state_Z = '-1', Timestamp = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'   where IMEI = '" + IMEI + "'";
                                        new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                                    }
                                    else if (M_state == "2" && M_state == M_state1)
                                    {
                                        byte[] bytes = Encoding.ASCII.GetBytes("$CFG<Quick>");
                                        m_clientSocket.Send(bytes);
                                        //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 3 : " + IMEI + " $CFG<Quick>", "OK", "Thread");
                                        Query = "Update device_status Set machine_state = '2' , machine_state_Z = '-1', Timestamp = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'   where IMEI = '" + IMEI + "'";
                                        new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                                    }
                                    else if (M_state == "3" && M_state == M_state1)
                                    {
                                        byte[] bytes = Encoding.ASCII.GetBytes("$CFG<Brake>");
                                        m_clientSocket.Send(bytes);
                                        //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 3 : " + IMEI + " $CFG<Quick>", "OK", "Thread");
                                        Query = "Update device_status Set machine_state = '3' , machine_state_Z = '-1' , Timestamp = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'   where IMEI = '" + IMEI + "'";
                                        new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                                    }
                                    else
                                    {
                                        ////@@ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "Device Command - Null State", "OK", IMEI + "_" + DateTime.Now.ToString("ddMMyyyy"));
                                    }
                                }
                                else
                                {
                                    //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "Device Status - No Records", "OK", IMEI + "_" + DateTime.Now.ToString("ddMMyyyy"));
                                }
                            }
                        }
                        catch (Exception er)
                        {
                            ErrorLog.Log_Exception(er, "SocketListenerThreadStart() - > " + Query);
                           //@@ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "SocketListenerThreadStart Exception : " + IMEI + " Exception :" + er.Message, "OK", IMEI + "_" + DateTime.Now.ToString("ddMMyyyy"));
                        }
                    }
                    else
                    {
                        IMEI = "000000000000001";
                    }
                    //return ;
                }
                else
                {
                    IMEI = "000000000000000";
                }

                m_stopClient = true;
                m_markedForDeletion = true;

               //@@ActionLog.Log(Remote_IpAddress, EventLog_VS.LocalEndpoint, data, "OK", IMEI + "_Testing");
            }
            catch (Exception er)
            {
               //@@ActionLog.Log_Test("Exception", EventLog_VS.LocalEndpoint, "CustomCommand Step 6 : " + " Exception :" + er.Message, "OK", "Exception");
                //    ErrorLog.Log_Exception(ec, "SocketListenerThreadStart()");
            }
        }
        private void SocketListenerThreadStart_1()
        {
            try
            {
                int size = 0;
                Byte[] byteBuffer = new Byte[1024];

                m_lastReceiveDateTime = DateTime.Now;
                m_currentReceiveDateTime = DateTime.Now;
                char[] s = "\r\n".ToCharArray();
                Timer t = new Timer(new TimerCallback(CheckClientCommInterval), null, 15000, 15000);
                string Remote_IpAddress = IPAddress.Parse(((IPEndPoint)m_clientSocket.RemoteEndPoint).Address.ToString()).ToString();
                //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "New Thread Started", "OK", "Thread");
                while (!m_stopClient)
                {
                    try
                    {

                        string IMEI = string.Empty;


                        size = m_clientSocket.Receive(byteBuffer);
                      

                        if (size > 1)
                        {
                            string dataReceived = Encoding.ASCII.GetString(byteBuffer, 0, size).Split(s)[0].Trim();
                            int count = TCPListenerClientData.CountStringOccurrences(dataReceived, "#");
                            if (count > 2)
                            {
                                count = TCPListenerClientData.CountStringOccurrences(dataReceived, "#");
                            }

                            m_currentReceiveDateTime = DateTime.Now;
                            IMEI = ParseReceiveBuffer_1(byteBuffer, size);
                            //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint,"CustomCommand Step 1: " + IMEI, "OK", "Thread");
                            #region web cOMMAND
                            if (!string.IsNullOrEmpty(IMEI))
                            {
                                //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 2 : " + IMEI, "OK", "Thread");
                                string Query = string.Empty;
                                try
                                {
                                    Query = "Select " + common.Device_Field + " From device_register where IMEI = '" + IMEI + "'";
                                    DataTable dt = new MySqlDatabase().MySql_GetDataTAble(Query, Remote_IpAddress, IMEI, common.MySql_MasterDB_Connection_String);

                                    if (dt != null && dt.Rows.Count > 0)
                                    {
                                        DataRow dr = dt.Rows[0];
                                        int Devicetype = Convert.ToInt32(dr["Format_Type"].ToString().Trim());
                                        string DatabaseName = dr["db_name"].ToString().Trim();
                                        string MySql_CustomerDB_Connection_String = "SERVER=" + common.sqlserver + ";DATABASE=" + DatabaseName + ";PORT=" + common.sqlport + ";username=" + common.username + ";password=" + common.password + ";";
                                        Query = "Select * From device_status where IMEI = '" + IMEI + "'";
                                        dt = new MySqlDatabase().MySql_GetDataTAble(Query, Remote_IpAddress, IMEI, MySql_CustomerDB_Connection_String);
                                        if (dt != null && dt.Rows.Count > 0)
                                        {
                                            DataRow dr1 = dt.Rows[0];
                                            //Record_Index, IMEI, machine_state, machine_state_Z, Timestamp
                                            string M_state = dr1["machine_state"].ToString();
                                            string M_state1 = dr1["machine_state_Z"].ToString();
                                            if (M_state == "0" && M_state == M_state1)
                                            {
                                                byte[] bytes = Encoding.ASCII.GetBytes("$CFG<Start>");
                                                m_clientSocket.Send(bytes);
                                                ////@@ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 3 : " + IMEI + " $CFG<Start>", "OK", "Thread");
                                                Query = "Update device_status Set machine_state = '0' , machine_state_Z = '-1' , Timestamp = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'  where IMEI = '" + IMEI + "'";
                                                new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                                            }
                                            else if (M_state == "1" && M_state == M_state1)
                                            {
                                                byte[] bytes = Encoding.ASCII.GetBytes("$CFG<Pause>");
                                                m_clientSocket.Send(bytes);
                                                ////@@ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 3 : " + IMEI + " $CFG<Pause>", "OK", "Thread");
                                                Query = "Update device_status Set machine_state = '1' , machine_state_Z = '-1', Timestamp = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'   where IMEI = '" + IMEI + "'";
                                                new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                                            }
                                            else if (M_state == "2" && M_state == M_state1)
                                            {
                                                byte[] bytes = Encoding.ASCII.GetBytes("$CFG<Quick>");
                                                m_clientSocket.Send(bytes);
                                                //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 3 : " + IMEI + " $CFG<Quick>", "OK", "Thread");
                                                Query = "Update device_status Set machine_state = '2' , machine_state_Z = '-1', Timestamp = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'   where IMEI = '" + IMEI + "'";
                                                new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                                            }
                                            else if (M_state == "3" && M_state == M_state1)
                                            {
                                                byte[] bytes = Encoding.ASCII.GetBytes("$CFG<Brake>");
                                                m_clientSocket.Send(bytes);
                                                //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 3 : " + IMEI + " $CFG<Quick>", "OK", "Thread");
                                                Query = "Update device_status Set machine_state = '3' , machine_state_Z = '-1' , Timestamp = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'   where IMEI = '" + IMEI + "'";
                                                new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                                            }
                                            else if (M_state == "4" && M_state == M_state1)
                                            {
                                                byte[] bytes = Encoding.ASCII.GetBytes("$CFG<Reset>");
                                                m_clientSocket.Send(bytes);
                                                Query = "Update device_status Set machine_state = '4' , machine_state_Z = '-1' , Timestamp = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'   where IMEI = '" + IMEI + "'";
                                                new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                                            }
                                            else
                                            {
                                                ////@@ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "Device Command - Null State", "OK", IMEI + "_" + DateTime.Now.ToString("ddMMyyyy"));
                                            }
                                        }
                                        else
                                        {
                                            //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "Device Status - No Records", "OK", IMEI + "_" + DateTime.Now.ToString("ddMMyyyy"));
                                        }
                                    }


                                }
                                catch (Exception er)
                                {
                                    ErrorLog.Log_Exception(er, "SocketListenerThreadStart() - > " + Query);
                                    //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "SocketListenerThreadStart Exception : " + IMEI + " Exception :" + er.Message, "OK", IMEI + "_" + DateTime.Now.ToString("ddMMyyyy"));
                                }



                                //m_stopClient = true;
                                //m_markedForDeletion = true;
                            }
                            #endregion

                            //Thread.Sleep(100);
                        }
                        // m_stopClient = true;
                        //m_markedForDeletion = true;
                    }
                    catch (SocketException er)
                    {
                        m_stopClient = true;
                        m_markedForDeletion = true;
                       //@@ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 5 : " + " Exception :" + er.Message, "OK", "Exception");
                    }
                }
                //ActionLog.Log(Remote_IpAddress, EventLog_VS.LocalEndpoint, "New Thread Ended", "OK", "Thread");
                t.Change(Timeout.Infinite, Timeout.Infinite);
                t = null;
            }
            catch (Exception er)
            {
               //@@ActionLog.Log_Test("Exception", EventLog_VS.LocalEndpoint, "CustomCommand Step 6 : " + " Exception :" + er.Message, "OK", "Exception");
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
                else
                {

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

        private string ParseReceiveBuffer(Byte[] byteBuffer, int size)
        {

            string data = string.Empty;

            try
            {
                if (size > 1)
                {
                    char[] s = "\r\n".ToCharArray();


                    string Remote_IpAddress = IPAddress.Parse(((IPEndPoint)m_clientSocket.RemoteEndPoint).Address.ToString()).ToString();
                    try
                    {
                        data = Encoding.ASCII.GetString(byteBuffer, 0, size).Split(s)[0].Trim();
                    }
                    catch { data = string.Empty; }
                }
            }
            catch (Exception ec)
            {
                //ErrorLog.Log_Exception(ec, "ParseReceiveBuffer1()");
            }

            return data;
        }

        private string ParseReceiveBuffer_1(Byte[] byteBuffer, int size)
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
                    if (data != string.Empty)
                    {
                        return new TCPListenerClientData().ClientDataReturn(data, Remote_IpAddress);
                    }
                }
            }
            catch (Exception ec)
            {
                //ErrorLog.Log_Exception(ec, "ParseReceiveBuffer1()");
            }

            return string.Empty;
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



    }




}
