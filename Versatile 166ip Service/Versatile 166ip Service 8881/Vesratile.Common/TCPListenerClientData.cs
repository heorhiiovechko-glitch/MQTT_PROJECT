using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;

namespace Versatile.Common
{
    public class TCPListenerClientData
    {
        void ClientData(string Devicedata, string Remote_IpAddress)
        {
            //string[] spliVal = data.Split(',');
            char[] s = "$".ToCharArray();
            string[] SplitDevicedata = Devicedata.Split(s, StringSplitOptions.RemoveEmptyEntries);//Filter $ and #
            if (SplitDevicedata.Length > 0)
            {
                for (int j = 0; j < SplitDevicedata.Length; j++)
                {
                    if (SplitDevicedata[j] != "")
                    {
                        try
                        {
                            string[] spliVal = SplitDevicedata[j].Split(',');

                            string IMEI = spliVal[1].Trim().ToString();
                            string ResultData = SplitDevicedata[j].ToString();
                            //int count = ResultData.TakeWhile(c => c == '#').Count();
                            int count = CountStringOccurrences(ResultData, "#");
                            if (spliVal[0].Contains("WTWMD") == true && count == 2)
                            {
                               ////@@ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + SplitDevicedata[j], "Ok", IMEI);
                                TypeIdentification gd = new TypeIdentification();
                                gd.DatabaseProcess(SplitDevicedata[0], Remote_IpAddress, IMEI);
                            }
                            else if (count != 2)
                            {
                               //@@ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + SplitDevicedata[j], "OK", IMEI + "_UNKNOWN");
                            }
                            else
                            {
                               //@@ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + SplitDevicedata[j], "Ok", IMEI + "_OTHERS");
                            }
                        }
                        catch { }
                    }
                }
            }
            else
            {
               //@@ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, Devicedata, "OK", "UNKNOWN");
            }

        }

        public static int CountStringOccurrences(string text, string pattern)
        {
            // Loop through all instances of the string 'text'.
            int count = 0;
            int i = 0;
            while ((i = text.IndexOf(pattern, i)) != -1)
            {
                i += pattern.Length;
                count++;
            }
            return count;
        }

        public string ClientDataReturn(string Devicedata, string Remote_IpAddress)
        {
            //string[] spliVal = data.Split(',');
            string IMEI = string.Empty;
            char[] s = "$".ToCharArray();
            string[] SplitDevicedata = Devicedata.Split(s, StringSplitOptions.RemoveEmptyEntries);//Filter $ and #
            if (SplitDevicedata.Length > 0)
            {
                for (int j = 0; j < SplitDevicedata.Length; j++)
                {
                    if (SplitDevicedata[j] != "")
                    {
                        try
                        {
                            string[] spliVal = SplitDevicedata[j].Split(',');

                            IMEI = spliVal[1].Trim().ToString();
                            string ResultData = SplitDevicedata[j].ToString();
                            //int count = ResultData.TakeWhile(c => c == '#').Count();
                            int count = CountStringOccurrences(ResultData, "#");
                            
                            if (spliVal[0].Contains("WTWMD") == true && count > 1)
                            {
                               //ActionLog.Log_Test(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + SplitDevicedata[j], "Ok", IMEI);
                                TypeIdentification gd = new TypeIdentification();
                                gd.DatabaseProcess(SplitDevicedata[0], Remote_IpAddress, IMEI);
                            }
                            else if (count != 2)
                            {
                                //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + SplitDevicedata[j] + "#", "Ok", IMEI);
                                ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + SplitDevicedata[j] + "#", "OK", IMEI + "_UNKNOWN");
                                ////@@ActionLog.Log_Test(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + SplitDevicedata[j], "OK",
                                // );
                                string Query = string.Empty;
                                try
                                {
                                    Query = "Select " + common.Device_Field + " From device_register where IMEI = '" + IMEI + "'";
                                    DataTable dt = new MySqlDatabase().MySql_GetDataTAble(Query, Remote_IpAddress, IMEI, common.MySql_MasterDB_Connection_String);

                                    if (dt != null && dt.Rows.Count > 0)
                                    {
                                        string Field = common.IpTable_Filed;
                                        DataRow dr = dt.Rows[0];
                                        int Devicetype = Convert.ToInt32(dr["Format_Type"].ToString().Trim());
                                        string DatabaseName = dr["db_name"].ToString().Trim();
                                        string MySql_CustomerDB_Connection_String = "SERVER=" + common.sqlserver + ";DATABASE=" + DatabaseName + ";PORT=" + common.sqlport + ";username=" + common.username + ";password=" + common.password + ";";

                                        Query = "Select IP_Address From ip_table where IMEI = " + IMEI;
                                        string queryVal;
                                        string IP_Address = new MySqlDatabase().MySql_GetSingleData(Query, Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);

                                        if (IP_Address == string.Empty || IP_Address == null)
                                        {
                                            queryVal = "'" + IMEI + "','" + Remote_IpAddress + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + 1 + "','" + 0 + "'";
                                            Query = "insert into ip_table( " + Field + ") VALUES (" + queryVal + ")";
                                            if (new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                                               ActionLog.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", IMEI + "_" + DateTime.Now.ToString("ddMMyyyy"));


                                        }
                                        else if (IP_Address != Remote_IpAddress)
                                        {
                                            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                                            queryVal = "IP_Address = " + "'" + Remote_IpAddress + "', Date_Stamp_IP = '" + now + "', Date_Stamp_Data = '" + now + "'";

                                            Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + IMEI + "'";
                                            if (new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                                               ActionLog.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", IMEI + "_" + DateTime.Now.ToString("ddMMyyyy"));

                                        }
                                        else
                                        {
                                            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                                            queryVal = "IP_Address = " + "'" + Remote_IpAddress + "', Date_Stamp_IP = '" + now + "', Date_Stamp_Data = '" + now + "'";
                                            Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + IMEI + "'";
                                            if (new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                                               ActionLog.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", IMEI + "_" + DateTime.Now.ToString("ddMMyyyy"));

                                        }
                                        Query = "Update device_register set date_f=curdate(), time_f=curtime(), date_s=curdate(), time_s=curtime() where IMEI='" + IMEI + "'";
                                        new MySqlDatabase().MySql_insertData(Query, common.MySql_MasterDB_Connection_String);
                                        string devStatus = dr["status"].ToString().Trim().Replace("'", "''");
                                        Query = "insert into current_status(IMEI, date_f, time_f, date_s, time_s, date, time, status, type) VALUES ('" + IMEI + "',curdate(),curtime(),curdate(),curtime(),curdate(),curtime(),'" + devStatus + "','11')";
                                        new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                                    }
                                }
                                catch (Exception er)
                                {
                                   //@@ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, " Exception :" + er.Message, "ER", IMEI + "_" + DateTime.Now.ToString("ddMMyyyy"));
                                }
                            }
                            else
                            {
                               //@@ActionLog.Log_Test(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + SplitDevicedata[j], "Ok", IMEI + "_OTHERS");
                            }
                        }
                        catch { }
                    }
                }
            }
            else
            {
               //@@ActionLog.Log_Test(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, Devicedata, "OK", "UNKNOWN");
            }

            return IMEI;

        }


        string ClientPingReturn(string Devicedata, string Remote_IpAddress)
        {
            //string[] spliVal = data.Split(',');
            string RevertData = string.Empty;

            string IMEI = string.Empty;
            char[] s = "$".ToCharArray();
            string[] SplitDevicedata = Devicedata.Split(s, StringSplitOptions.RemoveEmptyEntries);//Filter $ and #
            if (SplitDevicedata.Length > 0)
            {
                for (int j = 0; j < SplitDevicedata.Length; j++)
                {
                    if (SplitDevicedata[j] != "")
                    {
                        try
                        {
                            string[] spliVal = SplitDevicedata[j].Split(',');

                            IMEI = spliVal[1].Trim().ToString();

                           ////@@ActionLog.Log_Test(IMEI, EventLog_VS.LocalEndpoint, "CustomCommand Step 1: " + IMEI, "OK", "Thread");
                            if (!string.IsNullOrEmpty(IMEI))
                            {
                             //  //@@ActionLog.Log_Test(IMEI, EventLog_VS.LocalEndpoint, "CustomCommand Step 2 : " + IMEI, "OK", "Thread");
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
                                        dt = new MySqlDatabase().MySql_GetDataTAble(Query, IMEI, IMEI, MySql_CustomerDB_Connection_String);
                                        if (dt != null && dt.Rows.Count > 0)
                                        {
                                            DataRow dr1 = dt.Rows[0];
                                            //Record_Index, IMEI, machine_state, machine_state_Z, Timestamp
                                            string M_state = dr1["machine_state"].ToString();
                                            string M_state1 = dr1["machine_state_Z"].ToString();
                                            if (M_state == "0" && M_state == M_state1)
                                            {
                                                RevertData = ("$CFG<Start>");

                                                //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 3 : " + IMEI + " $CFG<Start>", "OK", "Thread");
                                                Query = "Update device_status Set machine_state = '0' , machine_state_Z = '-1'  where IMEI = '" + IMEI + "'";
                                                new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                                            }
                                            else if (M_state == "1" && M_state == M_state1)
                                            {
                                                RevertData = ("$CFG<Pause>");

                                                //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 3 : " + IMEI + " $CFG<Start>", "OK", "Thread");
                                                Query = "Update device_status Set machine_state = '1' , machine_state_Z = '-1'  where IMEI = '" + IMEI + "'";
                                                new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                                            }
                                            else if (M_state == "2" && M_state == M_state1)
                                            {
                                                RevertData = ("$CFG<Quick>");

                                                //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 3 : " + IMEI + " $CFG<Start>", "OK", "Thread");
                                                Query = "Update device_status Set machine_state = '2' , machine_state_Z = '-1'  where IMEI = '" + IMEI + "'";
                                                new MySqlDatabase().MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                                            }
                                            else
                                            {
                                                RevertData = ("$CFG<NIL>");
                                            }

                                        }
                                        else
                                        {
                                            RevertData = ("$CFG<INVALID INFO>");
                                        }
                                    }
                                    else
                                    {
                                        RevertData = ("$CFG<IMEI NOT ADDED>");
                                    }
                                }
                                catch (Exception er)
                                {
                                    RevertData = (er.Message);
                                    ErrorLog.Log_Exception(er, "SocketListenerThreadStart() - > " + Query);
                                    //ActionLog.Log_Test(Remote_IpAddress, EventLog_VS.LocalEndpoint, "CustomCommand Step 4 : " + IMEI + " Exception :" + er.Message, "OK",
                                    //);
                                }
                            }
                            else
                            {
                                RevertData = ("$CFG<INVALID IMEI>");
                            }
                        }
                        catch(Exception ERROR)
                        {
                            RevertData = ("$CFG<Exception "+ ERROR.Message +">");
                        }

                    }
                    else
                    {
                        RevertData = ("$CFG<INVALID DATA>");
                    }

                }
            }
            else
            {
                RevertData = ("$CFG<INVALID DATA>");
            }

            return RevertData;

        }

   

    }
}
