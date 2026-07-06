using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;

namespace Versatile.Common
{
    class Type1_Vlen
    {
        string FieldType = "Field1,Field2,Field3,Field4,Field5,Field6,Field7,Field8,Field9,Field10,Field11,Field12,Field13,Field14,Field15,Field16,Field17,Field18,Field19,Field20";
        string ErrorData_FieldType = "IMEI, Date_F, Time_F, Status, Phone,Date,Time,Date_S, Time_S, Project_Version";
        MySqlDatabase mysql = new MySqlDatabase();
        SqlDatabase sql = new SqlDatabase();
        string MySql_CustomerDB_Connection_String = string.Empty;


        public void DataType(string[] DeviceData, bool IsError, string Remote_IpAddress, bool pausechk)
        {
            string queryVal = "'";
            string Query = string.Empty;
            int packetLength = DeviceData.Length;
            int IsValidPacket = 0;
            int ErrorPacket = 0;
            string IMEI = string.Empty;
            IMEI = DeviceData[1].Trim();
            Query = "Select " + common.Device_Field + " From device_register where IMEI = '" + IMEI + "'";
            DataTable dt = mysql.MySql_GetDataTAble(Query, Remote_IpAddress, IMEI, common.MySql_MasterDB_Connection_String);

            if (dt == null || dt.Rows.Count < 1)
            {
                ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, IMEI + " Device is not registered", "ER", "COMMON");
                return;
            }

            DataRow dr = dt.Rows[0];

            int Devicetype = Convert.ToInt32(dr["Format_Type"].ToString().Trim());
            string DatabaseName = dr["db_name"].ToString().Trim();
            string MachineName = dr["Device_Name"].ToString().Trim();
            int formatType = Convert.ToInt32(dr["Format_Type"].ToString().Trim());
            int Account_ID = Convert.ToInt32(dr["Account_ID"].ToString().Trim());
            Query = string.Empty;
            //MySql_CustomerDB_Connection_String = "SERVER=localhost;DATABASE=" + DatabaseName + ";username=" + common.username + ";password=" + common.password + ";";
            MySql_CustomerDB_Connection_String = "SERVER=" + common.sqlserver + ";DATABASE=" + DatabaseName + ";PORT=" + common.sqlport + ";username=" + common.username + ";password=" + common.password + ";";
            try
            {

                if (IsError == false && DeviceData[5].Contains("00004"))
                {
                    if (packetLength < 20)
                    {
                        for (int k = 0; k < packetLength; k++)
                        {

                            string addVal = DeviceData[k].Trim();
                            addVal = addVal.Replace(")", "");
                            queryVal = queryVal + addVal;
                            if (k < packetLength - 1)
                                queryVal = queryVal + "','";
                            else
                                queryVal = queryVal + "'";

                        }
                        for (int k = packetLength; k < 20; k++)
                        {
                            queryVal = queryVal + ",''";
                        }

                        Query = "insert into device_data_f1( " + FieldType + ") VALUES (" + queryVal + ")";
                        IsValidPacket = 1;
                    }
                }
                else if (IsError == true)
                {
                    if (DeviceData[5].Contains("00001"))
                    {

                        string currentStatus = string.Empty;

                        string[] Date = DeviceData[2].Trim().Split('.');
                        string ModDate = DeviceData[2].Trim(); //Date[2] + "-" + Date[1] + "-" + Date[0];

                        queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + ModDate.Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";

                        if (DeviceData.Length == 7 || DeviceData.Length == 8)
                        {
                            queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";
                            currentStatus = DeviceData[6].Trim().ToString();
                        }



                        queryVal = queryVal + "'','','',curdate(),curtime(),'1'"; // Phone 

                        if (ConditionForVersion1(IMEI, Remote_IpAddress, currentStatus) == false)
                            return;

                        Query = "insert into  error_data ( " + ErrorData_FieldType + ") VALUES (" + queryVal + ")";
                        ErrorPacket = 1;
                    }
                    else if (DeviceData[5].Contains("00002"))
                    {
                        string[] Date = DeviceData[2].Trim().Split('.');
                        string ModDate = DeviceData[2].Trim(); //Date[2] + "-" + Date[1] + "-" + Date[0];
                        if (pausechk == false)
                        {
                            queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                            queryVal = queryVal + "'" + ModDate.Trim().ToString() + "',";
                            queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                            queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                            if (DeviceData.Length == 9)
                                queryVal = queryVal + "'','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "',";  // Phone 
                            else
                                queryVal = queryVal + "'','','',"; // Phone 

                            queryVal = queryVal + "curdate(),curtime(),'2'"; // Phone 
                        }
                        else
                        {
                            queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                            queryVal = queryVal + "'" + ModDate.Trim().ToString() + "',";
                            queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                            queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                            if (DeviceData.Length == 9)
                                queryVal = queryVal + "'','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "','" + DeviceData[9].Trim().ToString() + "','" + DeviceData[10].Trim().ToString() + "',";  // Phone 
                            else if (DeviceData.Length == 10)
                                queryVal = queryVal + "'','" + DeviceData[8].Trim().ToString() + "','" + DeviceData[9].Trim().ToString() + "','" + DeviceData[10].Trim().ToString() + "','" + DeviceData[11].Trim().ToString() + "',";  // pause:untwisting
                            else
                                queryVal = queryVal + "'','','','','',"; // Phone 

                            queryVal = queryVal + "curdate(),curtime(),'2'"; // Phone 
                        }

                        Query = "insert into  error_data ( " + ErrorData_FieldType + ") VALUES (" + queryVal + ")";
                        ErrorPacket = 1;
                    }
                    else if (DeviceData[5].Contains("00003"))
                    {
                        string[] Date = DeviceData[2].Trim().Split('.');
                        string ModDate = DeviceData[2].Trim(); //Date[2] + "-" + Date[1] + "-" + Date[0];

                        queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + ModDate.Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                        if (DeviceData.Length == 8)
                            queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "','" + DeviceData[6].Trim().ToString() + "','',";
                        else
                            queryVal = queryVal + "'','','',"; // Phone

                        queryVal = queryVal + "curdate(),curtime(),'3'"; // Phone 
                        Query = "insert into  error_data ( " + ErrorData_FieldType + ") VALUES (" + queryVal + ")";
                        ErrorPacket = 1;
                    }
                    else
                    {
                        ErrorLog_db.Log("Empty", "GequerryforerrorPackets: IsError =  " + IsError.ToString() + "; Version = " + DeviceData[5].Trim().ToString() + " ; Count = " + DeviceData.Count());
                    }

                    ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "OK", "COMMON_ER");

                }

                if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                {
                    ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "ER", "COMMON");
                }
                else
                {
                    ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "OK", "COMMON_OK");
                    updateIpTable(IMEI, Remote_IpAddress, true, IsValidPacket, ErrorPacket);
                }
            }
            catch (Exception ec)
            {
                ErrorLog_db.Log_Exception(ec, "Type1 Error");
            }
        }

        private void updateIpTable(string IMEI, string Remote_IpAddress, bool Newdatarival, int IsValidPacket, int ErrorPacket)
        {
            try
            {
                //Index_ID, IMEI, IP_Address, Date_Of_Listener, Date_Stamp_IP, Date_Stamp_Data, Valid_Pkt, Error_Pkt
                if (IsValidPacket == 0 && ErrorPacket == 0)
                {
                    IsValidPacket = 2;
                    ErrorPacket = 2;
                }
                string Field = common.IpTable_Filed;

                string Query = "Select IP_Address From ip_table where IMEI = " + IMEI;
                string queryVal;
                string IP_Address = mysql.MySql_GetSingleData(Query, Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);

                if (IP_Address != "-1" && IsValidPacket == 2)
                {
                    if (IP_Address == string.Empty || IP_Address == null)
                    {
                        queryVal = "'" + IMEI + "','" + Remote_IpAddress + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + 0 + "','" + 0 + "'";
                        Query = "insert into ip_table( " + Field + ") VALUES (" + queryVal + ")";

                        if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                            ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());

                    }
                    else if (IP_Address != Remote_IpAddress)
                    {
                        queryVal = "IP_Address = " + "'" + Remote_IpAddress + "'," + "Date_Stamp_IP = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'," + "Date_Stamp_Data = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'";
                        Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + IMEI + "'";

                        if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                            ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                    }
                    else if (Newdatarival == true)
                    {
                        queryVal = "Date_Stamp_Data = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'";
                        Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + IMEI + "'";

                        if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                            ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                    }
                }
                else if (IP_Address != "-1" && IsValidPacket != 2)
                {
                    if (IP_Address == string.Empty || IP_Address == null)
                    {
                        queryVal = "'" + IMEI + "','" + Remote_IpAddress + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + IsValidPacket.ToString() + "','" + ErrorPacket.ToString() + "'";
                        Query = "insert into ip_table( " + Field + ") VALUES (" + queryVal + ")";

                        if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                            ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());

                    }
                    else if (IP_Address != Remote_IpAddress)
                    {
                        queryVal = "IP_Address = " + "'" + Remote_IpAddress + "'," + "Date_Stamp_IP = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'," + "Date_Stamp_Data = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'," + "Valid_Pkt = '" + IsValidPacket.ToString() + "'," + "Error_Pkt = '" + ErrorPacket + "'";
                        Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + IMEI + "'";

                        if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                            ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                    }
                    else if (Newdatarival == true)
                    {
                        queryVal = "Date_Stamp_Data = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'," + "Valid_Pkt = '" + IsValidPacket.ToString() + "'," + "Error_Pkt = '" + ErrorPacket + "'";
                        Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + IMEI + "'";

                        if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                            ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                    }
                }

            }
            catch (Exception ec)
            {
                ErrorLog_db.Log_Exception(ec, "updateIpTable(string IMEI, string Remote_IpAddress)");
                return;
            }
        }

        private bool ConditionForVersion1(string IMEI, string Remote_IpAddress, string currentstatus)
        {

            //DataTable LastValidData = mysql.MySql_GetDataTAble("Select Date_S,Time_S From device_data where IMEI = '" + IMEI + "' and Date_S is NOT Null", Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);

            //DataTable LastErrorData = mysql.MySql_GetDataTAble("Select Date_S,Time_S From error_data where IMEI = '" + IMEI + "' and Date_S is NOT Null", Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);



            string Query = "Select * From error_data where IMEI = '" + IMEI + "' and Status is NOT Null order by Record_Index desc limit 1 ";

            DataTable dtERR = mysql.MySql_GetDataTAble(Query, Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);

            if (dtERR != null && dtERR.Rows.Count > 0)
            {
                DataRow drERR = dtERR.Rows[0];

                if (Convert.ToInt32(drERR["Project_version"].ToString().Trim()) != 1)
                {
                    return true;
                }
                else if (drERR["Status"].ToString().Trim() != currentstatus.Trim())
                {
                    return true;
                }
                else
                {
                    DataTable LatestRecordDetails = mysql.MySql_GetDataTAble("Select  Valid_Pkt, Error_Pkt From ip_table where IMEI = '" + IMEI + "'", Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);
                    if (LatestRecordDetails != null && LatestRecordDetails.Rows.Count > 0)
                    {
                        DataRow drIptable = LatestRecordDetails.Rows[0];
                        ActionLog_db.Log("000.000.000.000", EventLog_db.SelectFromDatabase, "Valid_Pkt = " + drIptable["Valid_Pkt"].ToString().Trim() + "; Error_Pkt =" + drIptable["Error_Pkt"].ToString().Trim(), "OK", "COMMON");
                        if (drIptable["Valid_Pkt"].ToString().Trim() == "1" && drIptable["Error_Pkt"].ToString().Trim() == "0")
                            return true;
                        else
                            return false;
                    }
                    else
                    {
                        return false;
                    }
                }
            }
            else
            {
                return true;
            }
        }

    }
}
