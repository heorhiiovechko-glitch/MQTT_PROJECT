using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Data.SqlClient;
using MySql.Data.MySqlClient;
using System.IO;
using System.Windows.Forms;


namespace Versatile.Common
{
    public class GetDataintoDatabase
    {
        GetDatabaseInformation db = new GetDatabaseInformation();
        MySqlDatabase mysql = new MySqlDatabase();
        SqlDatabase sql = new SqlDatabase();

        static private int connType = 0;//GetDatabaseType();

        public string Sql_MasterDB_Connection_String = "Data Source=INDOWIND;Initial Catalog=versatile_scada;User ID=versatile;Password=Versa@123";

        public string MySql_MasterDB_Connection_String = GetDatabaseInformation.MySql_MasterDB_Connection_String;
        //public string MySql_MasterDB_Connection_String = "SERVER=localhost;DATABASE=windmaster;username=windwheel;password=windwheel#123;";
        public string MySql_CustomerDB_Connection_String;
        static private int GetDatabaseType()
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
            catch
            {
                DBType = 0;
            }
            return DBType;
        }
        public void InsertinDB(string Devicedata, string Remote_IpAddress, string IMEI)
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
            int Account_ID = 0;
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
                    Account_ID = Convert.ToInt32(dr["Account_ID"].ToString().Trim());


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
                            int validpacket = 0;
                            int Errrorpacket = 0;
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

                                                //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, splitFilteredDevicedata[5] + ";" + splitFilteredDevicedata[6], "P2", "COMMON");
                                                if (DeviceDataReuslt != null)
                                                {
                                                    //Send_SMS(Remote_IpAddress.ToString(), DatabaseName, StrMobileNumebrs, splitFilteredDevicedata, MachineName);
                                                    validpacket = 0;
                                                    Errrorpacket = 1;
                                                }


                                            }
                                            else if (splitFilteredDevicedata[5].Contains("00001"))
                                            {
                                                string query3 = "Select * From ip_table where IMEI = '" + IMEI + "'";
                                                DataTable dt3 = mysql.MySql_GetDataTAble(query3, Remote_IpAddress, IMEI, MySql_CustomerDB_Connection_String);
                                                if (dt3 == null || dt3.Rows.Count < 1)
                                                {
                                                    ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, IMEI + " No records to load - Query: " + query3, "ER", "COMMON");
                                                    //return;
                                                    validpacket = 0;
                                                    Errrorpacket = 0;
                                                }
                                                else
                                                {
                                                    DataRow dr3 = dt3.Rows[0];
                                                    validpacket = Convert.ToInt32(dr3["Valid_Pkt"].ToString());
                                                    Errrorpacket = Convert.ToInt32(dr3["Error_Pkt"].ToString());
                                                }


                                                DataTable LastValidData = mysql.MySql_GetDataTAble("Select Date_S,Time_S From devicedata_table where IMEI = '" + IMEI + "' and Date_S is NOT Null", Remote_IpAddress, "COMMON", MySql_MasterDB_Connection_String);

                                                DataTable LastErrorData = mysql.MySql_GetDataTAble("Select Date_S,Time_S From errordata_table where IMEI = '" + IMEI + "'  and Date_S is NOT Null", Remote_IpAddress, "COMMON", MySql_MasterDB_Connection_String);

                                                string ErrorTablename = GetDatabaseInformation.GetErrorTableName(Convert.ToInt32(Devicetype));

                                                Query = "Select * From " + ErrorTablename + " where IMEI = '" + IMEI + "' and Status is NOT Null order by Record_Index desc limit 1 ";

                                                DataTable dtERR = mysql.MySql_GetDataTAble(Query, Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);

                                                if (dtERR != null && dtERR.Rows.Count > 0)
                                                {
                                                    DataRow drERR = dtERR.Rows[0];
                                                    //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, validpacket + ";" + Errrorpacket, "K1", "COMMON");
                                                    if (Convert.ToInt32(drERR["Project_version"].ToString().Trim()) != 1)
                                                    {
                                                        //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, splitFilteredDevicedata[5] + ";" + splitFilteredDevicedata[6], "P1", "COMMON");
                                                        if (DeviceDataReuslt != null)
                                                        {
                                                            //Send_SMS(Remote_IpAddress.ToString(), DatabaseName, StrMobileNumebrs, splitFilteredDevicedata, MachineName);
                                                            validpacket = 0;
                                                            Errrorpacket = 1;
                                                        }
                                                    }
                                                    else if (drERR["Status"].ToString().Trim() != splitFilteredDevicedata[6].Trim())
                                                    {
                                                        //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, splitFilteredDevicedata[5] + ";" + splitFilteredDevicedata[6], "P2", "COMMON");
                                                        if (DeviceDataReuslt != null)
                                                        {
                                                            //Send_SMS(Remote_IpAddress.ToString(), DatabaseName, StrMobileNumebrs, splitFilteredDevicedata, MachineName);
                                                            validpacket = 0;
                                                            Errrorpacket = 1;
                                                        }
                                                    }
                                                    else if (validpacket == 1)
                                                    {
                                                        //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, splitFilteredDevicedata[5] + ";" + splitFilteredDevicedata[6], "P2", "COMMON");
                                                        if (DeviceDataReuslt != null)
                                                        {
                                                            //Send_SMS(Remote_IpAddress.ToString(), DatabaseName, StrMobileNumebrs, splitFilteredDevicedata, MachineName);
                                                            validpacket = 0;
                                                            Errrorpacket = 1;
                                                        }
                                                    }
                                                    else
                                                    {
                                                        //ErrorLog.Log("Condition Fail", splitFilteredDevicedata[3].Trim());
                                                        DeviceDataReuslt = null;
                                                        validpacket = 0;
                                                        Errrorpacket = 0;
                                                    }
                                                }
                                                else
                                                {
                                                    //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, splitFilteredDevicedata[5] + ";" + splitFilteredDevicedata[6], "P4", IMEI);
                                                    if (DeviceDataReuslt != null)
                                                    {
                                                        //Send_SMS(Remote_IpAddress.ToString(), DatabaseName, StrMobileNumebrs, splitFilteredDevicedata, MachineName);
                                                        validpacket = 0;
                                                        Errrorpacket = 1;
                                                    }
                                                }
                                            }

                                        }
                                        catch (Exception Errordata)
                                        {
                                            ErrorLog.Log_Exception(Errordata, "DBProcess");
                                            DeviceDataReuslt = null;
                                            validpacket = 0;
                                            Errrorpacket = 0;
                                        }
                                        isDeviceData = false;

                                    }
                                    else if (packetLength > 10)
                                    {
                                        DeviceDataReuslt = db.ValidDataResult_ByDataType(splitFilteredDevicedata, Devicetype);
                                        isDeviceData = true;
                                        validpacket = 1;
                                        Errrorpacket = 0;
                                    }
                                    else
                                    {
                                        DeviceDataReuslt = null;
                                        isDeviceData = false;
                                        validpacket = 0;
                                        Errrorpacket = 0;
                                    }

                                    //ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, isDeviceData.ToString(), "EP", IMEI + "COMMON");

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
                                                    updateIpTable(IMEI, Remote_IpAddress, true, validpacket, Errrorpacket);
                                                    //if (formatType != 5)
                                                    //{
                                                    //    loadLatestdata(IMEI, isDeviceData, formatType, MySql_CustomerDB_Connection_String, Remote_IpAddress, Account_ID);
                                                    //}

                                                }
                                            }
                                            else
                                            {
                                                if (Query != string.Empty || FieldName.Length == FieldValue.Length)
                                                    ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, "Field Length: " + FieldName.Length + ";FieldValue Length: " + FieldValue.Length + ";Query: " + Query, "ER", "COMMON");

                                            }

                                        }
                                    }
                                    //else
                                    //{
                                    //    try
                                    //    {
                                    //        ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, DeviceDataReuslt[0] + ";" + DeviceDataReuslt[1] + ";" + DeviceDataReuslt[2], "NL", "COMMON");
                                    //    }
                                    //    catch
                                    //    {
                                    //        ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, "DeviceDataReuslt", "ER", "COMMON");
                                    //    }
                                    //}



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
        public void DatabaseProcess(string Devicedata, string Remote_IpAddress, string IMEI)
        {
            try
            {
                string[] SplitDevicedata = Devicedata.Split('#');
                int ignorelength = 1;
                if (SplitDevicedata != null && string.IsNullOrEmpty(SplitDevicedata[0]) != true)
                {
                    string[] SplitResult = SplitDevicedata[0].Split(',');
                    if (Devicedata.Contains("WTV") == true)
                    {
                        if (SplitResult.Length == (38 - ignorelength))
                        {
                            //Ttype1 
                            Type1 type = new Type1();
                            type.DataType1(SplitResult, false);
                        }
                        else if (SplitResult.Length == (55 - ignorelength))
                        {
                            //Type 6
                        }
                        else if (SplitResult.Length == (42 - ignorelength))
                        {
                            //Type 10
                        }
                    }
                    else if (Devicedata.Contains("WTN") == true || SplitDevicedata.Contains("WTP") == true || SplitDevicedata.Contains("WTC") == true)
                    {
                        if (SplitResult.Length == (31 - ignorelength) || SplitResult.Length == (32 - ignorelength))
                        {
                            //Type 2
                        }
                        else if (SplitResult.Length == (34 - ignorelength))
                        {
                            //Type 4
                        }
                    }
                    else if (Devicedata.Contains("WTM") == true)
                    {
                        if (SplitResult.Length == (57 - ignorelength))
                        {
                            //Type 3
                        }
                    }
                    else if (SplitDevicedata.Contains("WTD") == true)
                    {
                        if (SplitResult.Length == (67 - ignorelength))
                        {
                            //Type 7
                        }
                        else if (SplitResult.Length == (64 - ignorelength))
                        {
                            //Type 8
                        }
                    }
                    else if (Devicedata.Contains("WTE") == true)
                    {
                        if (SplitResult.Length == (38 - ignorelength))
                        {
                            //Type 5
                        }
                    }
                    else
                    {
                        ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", IMEI + "_ErrorData");
                    }


                }


            }
            catch (Exception ec)
            {
                ErrorLog.Log_Exception(ec, "DatabaseProcess : " + Devicedata);
            }

        }
        private void loadLatestdata(string IMEI, bool isDeviceTable, int format, string MySql_CustomerDB_Connection_String, string Remote_IpAddress, int Account_ID)
        {
            //devicedata_table
            try
            {
                string Query = string.Empty;
                string TableName = string.Empty;
                string queryVal = "'";

                //ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, IMEI + " - " + isDeviceTable.ToString(), "C2", "COMMON");

                if (isDeviceTable == true)
                {

                    string[] Query_2 = GetDatabaseInformation.GetLatestDeviceData(format, IMEI, Account_ID);


                    DataTable dt1 = mysql.MySql_GetDataTAble(Query_2[0], Remote_IpAddress, IMEI, MySql_CustomerDB_Connection_String);
                    DataTable dt2 = mysql.MySql_GetDataTAble(Query_2[1], Remote_IpAddress, IMEI, MySql_CustomerDB_Connection_String);

                    if (dt1 == null || dt1.Rows.Count < 1)
                    {
                        ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, IMEI + " No records to load - Query: " + Query_2[0], "ER", "COMMON");
                        return;
                    }
                    if (dt2 == null || dt2.Rows.Count < 1)
                    {
                        ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, IMEI + " No records to load - Query: " + Query_2[1], "ER", "COMMON");
                        //return;
                    }

                    DataRow dr = dt1.Rows[0];

                    string IMEI_latest = dr["IMEI"].ToString();
                    string Date_F_latest = dr["Date_F"].ToString();
                    Date_F_latest = ConvertToDate(Date_F_latest);
                    string Time_F_latest = dr["Time_F"].ToString();
                    string Power_latest = dr["Power"].ToString();
                    string WindSpeed_latest = dr["WindSpeed"].ToString();
                    string Status_latest = dr["Status"].ToString();

                    string Date_S_latest = dr["Date_S"].ToString();
                    Date_S_latest = ConvertToDate(Date_S_latest);
                    string Time_S_latest = dr["Time_S"].ToString();

                    string Date1 = dr["Date"].ToString();
                    //Date_S_latest = ConvertToDate(Date_S_latest);
                    string Time1 = dr["Time"].ToString();

                    string PAT_Gen1_Max = null;
                    string PAT_Gen1_Min = null;
                    string PAT_Gen2_Max = null;
                    string PAT_Gen2_Min = null;

                    string Gen1_Hours_Max = null;
                    string Gen1_Hours_Min = null;
                    string Gen2_Hours_Max = null;
                    string Gen2_Hours_Min = null;

                    if (dt2 != null || dt2.Rows.Count < 1)
                    {
                        DataRow dr2 = dt2.Rows[0];

                        //ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, "PAT_Gen1_Max = " + dr2[0].ToString(), "TK", "COMMON");
                        try
                        {
                            PAT_Gen1_Max = dr2["PAT_Gen1_Max"].ToString();
                        }
                        catch
                        {
                            PAT_Gen1_Max = null;
                        }
                        try
                        {
                            PAT_Gen1_Min = dr2["PAT_Gen1_Min"].ToString();
                        }
                        catch
                        {
                            PAT_Gen1_Min = null;
                        }
                        try
                        {
                            PAT_Gen2_Max = dr2["PAT_Gen2_Max"].ToString();
                        }
                        catch
                        {
                            PAT_Gen2_Max = null;
                        }
                        try
                        {

                            PAT_Gen2_Min = dr2["PAT_Gen2_Min"].ToString();
                        }
                        catch
                        {
                            PAT_Gen2_Min = null;
                        }
                        try
                        {
                            Gen1_Hours_Max = dr2["Gen1_Hours_Max"].ToString();
                        }
                        catch
                        {
                            Gen1_Hours_Max = null;
                        }
                        try
                        {
                            Gen1_Hours_Min = dr2["Gen1_Hours_Min"].ToString();
                        }
                        catch
                        {
                            Gen1_Hours_Min = null;
                        }
                        try
                        {
                            Gen2_Hours_Max = dr2["Gen2_Hours_Max"].ToString();
                        }
                        catch
                        {
                            Gen2_Hours_Max = null;
                        }
                        try
                        {
                            Gen2_Hours_Min = dr2["Gen2_Hours_Min"].ToString();
                        }
                        catch
                        {
                            Gen2_Hours_Min = null;
                        }
                    }




                    ////,                                                                                                                                   IMEI, Date_F, Time_F, Power, WindSpeed, Status, PAT_Gen1_Max, PAT_Gen1_Min, PAT_Gen2_Max, PAT_Gen2_Min, Date_S, Time_S,                                                                                 Gen1_Hours_Max, Gen1_Hours_Min, Gen2_Hours_Max, Gen2_Hours_Min
                    Query = "update devicedata_table Set Date = '" + Date1 + "', Time = '" + Time1 + "', Date_F = '" + Date_F_latest + "', Time_F = '" + Time_F_latest + "', Power = '" + Power_latest + "', WindSpeed= '" + WindSpeed_latest + "', Status= '" + Status_latest + "', PAT_Gen1_Max= '" + PAT_Gen1_Max + "', PAT_Gen1_Min= '" + PAT_Gen1_Min + "', PAT_Gen2_Max= '" + PAT_Gen2_Max + "', PAT_Gen2_Min= '" + PAT_Gen2_Min + "', Gen1_Hours_Max= '" + Gen1_Hours_Max + "', Gen1_Hours_Min= '" + Gen1_Hours_Min + "', Gen2_Hours_Max= '" + Gen2_Hours_Max + "', Gen2_Hours_Min= '" + Gen2_Hours_Min + "', Date_S= '" + Date_S_latest + "', Time_S= '" + Time_S_latest + "' Where IMEI = '" + IMEI + "'";

                    // Query  = "insert into devicedata_table ( " + GetDatabaseInformation.LatestDeviceData + ") VALUES (" + queryVal + ")";

                    if (mysql.MySql_insertData(Query, GetDatabaseInformation.MySql_MasterDB_Connection_String) == false)
                    {
                        ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, "Latest Data " + Query, "ER", "COMMON");
                    }

                }
                else
                {

                    Query = GetDatabaseInformation.GetLatestErrorData(format, IMEI);
                    //ActionLog.Log(Remote_IpAddress, EventLog_VS.LoadInDatabase, IMEI + " - " + isDeviceTable.ToString(), "C3", "COMMON");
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


                    string Date1 = dr["Date"].ToString();
                    string Time1 = dr["Time"].ToString();
                    if (string.IsNullOrEmpty(Date1.Trim()) == true)
                    {
                        Date1 = Date_F_latest;
                        Time1 = Time_F_latest;
                    }

                    Query = "update errordata_table Set Date = '" + Date1 + "', Time = '" + Time1 + "', Date_F = '" + Date_F_latest + "', Time_F = '" + Time_F_latest + "', Status = '" + Status_latest + "', Project_Version = '" + Project_Version_latest + "', Date_S= '" + Date_S_latest + "', Time_S= '" + Time_S_latest + "' Where IMEI = '" + IMEI + "'";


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
                string Field = db.IpTable_Filed;
                string Query = "Select IP_Address From ip_table where IMEI = " + IMEI;
                string queryVal;
                //"IMEI, IP_Address, Date_Of_Listener, Date_Stamp_IP, Date_Stamp_Data";
                string IP_Address = mysql.MySql_GetSingleData(Query, Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);
                // DateTime dtNow = DateTime.Now.ToString("yy/MM/dd HH:mm:ss");
                if (IP_Address != "-1" && IsValidPacket == 2)
                {
                    if (IP_Address == string.Empty || IP_Address == null)
                    {
                        //IMEI, IP_Address, Date_Of_Listener, Date_Stamp_IP, Date_Stamp_Data
                        //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query + " + nullVal", "OK", "COMMON"); //spliVal[1].Trim().ToString());
                        queryVal = "'" + IMEI + "','" + Remote_IpAddress + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + 0 + "','" + 0 + "'";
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
                else if (IP_Address != "-1" && IsValidPacket != 2)
                {
                    if (IP_Address == string.Empty || IP_Address == null)
                    {
                        //IMEI, IP_Address, Date_Of_Listener, Date_Stamp_IP, Date_Stamp_Data
                        //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query + " + nullVal", "OK", "COMMON"); //spliVal[1].Trim().ToString());
                        queryVal = "'" + IMEI + "','" + Remote_IpAddress + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + IsValidPacket.ToString() + "','" + ErrorPacket.ToString() + "'";
                        Query = "insert into ip_table( " + Field + ") VALUES (" + queryVal + ")";

                        if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                            ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());

                    }
                    else if (IP_Address != Remote_IpAddress)
                    {
                        queryVal = "IP_Address = " + "'" + Remote_IpAddress + "'," + "Date_Stamp_IP = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'," + "Date_Stamp_Data = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'," + "Valid_Pkt = '" + IsValidPacket.ToString() + "'," + "Error_Pkt = '" + ErrorPacket + "'";
                        Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + IMEI + "'";

                        if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                            ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                    }
                    else if (Newdatarival == true)
                    {
                        queryVal = "Date_Stamp_Data = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'," + "Valid_Pkt = '" + IsValidPacket.ToString() + "'," + "Error_Pkt = '" + ErrorPacket + "'";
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

    public class GetDatabaseInformation
    {
        //public static string MySql_MasterDB_Connection_String = "SERVER=localhost;DATABASE=va_master;username=vepscada;password=vep#123";
        //public static string username = "vepscada";
        //public static string password = "vep#123";
        //vscada600038
        public static string MySql_MasterDB_Connection_String = "SERVER=localhost;DATABASE=va_master;username=webscada;password=webscada600038";
        public static string username = "webscada";
        public static string password = "webscada600038";

        //public static string MySql_MasterDB_Connection_String = "SERVER=localhost;DATABASE=va_master;username=root;password=root";
        //public static string username = "root";
        //public static string password = "root";

        public static string Device_Field = "Device_Index, IMEI, SIM_No, Phone_No, Account_ID, Parent_ID, GMT_Drift, Status, Format_Type, Power_Curve, HTSC_No, Device_Name, LOC_No, WEG_No, Connect_Feeder, Pocket_Length, Device_Order, SF_No, Site_Location, Capacity, Contract_Status,State, db_name";
        public static string LatestDeviceData = "IMEI, Date_F, Time_F, Power, WindSpeed, Status, G1_Max, G1_Min, G2_Max, G2_Min, Date_S, Time_S";
        public static string LatestErrorData = "IMEI, Date_F, Time_F, Status, Project_Version, Date_S, Time_S";

        public string FieldType1 = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Ambient_Temp, nacel_temp, Gear_Temp, Gen1_Temp, Control_Temp, Bearing_Temp, Total_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Hydraulic_Temp, Date_S, Time_S";

        public string FieldType2 = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, WindSpeed, GRPM, RRPM, G1_Temp, G2_Temp, G3_Temp, G4_Temp, G5_Temp, G6_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, PAT_Gen1, PAT_Gen2, Import_Kwh, Gen1_Hours, Gen2_Hours, Date, Time, Status, Date_S, Time_S";

        public string FieldType3 = "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Power, Reactive_Power, Time, Date, Hydraulic_Pressure, Nacelle_Position, Frequency, Power_Factor, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Thyristor_Temp, Main_Panel_Temp, Gen1_Temp, Gen2_Temp, Bearing_Temp, Gear_Temp, Ambient_Temp, Nacel_Temp, Temp9, Temp10, Production_Total, Total_Hours, PAT_Gen1, Gen1_Hours, PAT_Gen2, Gen2_Hours, Import_Kwh, Import_Kvarh, Yaw_CW_Counts, Yaw_CCW_Counts, Dummy1, Dummy2, Dummy3, Dummy4, Dummy5, Dummy6, Dummy7, Dummy8, Dummy9, Dummy10, Dummy11, CPCM, Status,Date_S, Time_S";

        public string FieldType4 = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, Windspeed, GRPM, RRPM, Nacel_Temp, Gen1_Temp, Gen2_Temp, Gen_Bear1_Temp, Gen_Bear2_Temp, Gear_Oil_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, PAT_Gen1, PAT_Gen2, Import_Kwh, Gen1_Hours, Gen2_Hours, Date, Time, Yaw_Angle, Twist_Pulse, Status, Date_S, Time_S";
        //                          Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, Windspeed, GRPM, RRPM, Nacel_Temp, Gen1_Temp, Gen2_Temp, Gen_Bear1_Temp, Gen_Bear2_Temp, Gear_Oil_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, PAT_Gen1, PAT_Gen2, Import_Kwh, Gen1_Hours, Gen2_Hours, Date, Time, Yaw_Angle, Twist_Pulse, Status, Date_S, Time_S

        public string FieldType5 = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Neutral_Current, Resistive_Power_Fundamental_Harmonics, Resistive_Power_Fundamental, Reactive_Power, Apparent_Power, Frequency, R_Power_factor, Y_Power_factor, B_Power_factor, Average_Power_factor, Angle_V1, Angle_V2, Angle_V3, Average_Voltage, Import_Fundamental_Harmonic, Export_Fundamental_Harmonic, Import_Fundamental, Export_Fundamental, Reactive_Quadrat_1, Reactive_Quadrat_4, Reactive_Quadrat_2, Reactive_Quadrat_3, Apparent, Apparent_Import, Apparent_Export, Date_S, Time_S";

        public string FieldType6 = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status_Old, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, PAM_Gen0, PAM_Gen1, PAM_Gen2, PATP_Gen0, PATP_Gen1, PATP_Gen2, Total_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Month_Total, Month_Line_Ok, Month_Turbine_Ok, Month_Run, Month_Gen1, Trip_Total, Trip_Line_Ok, Trip_Turbine_Ok, Trip_Run, Trip_Gen1, Status, Ambient_Temp, Nacel_Temp, Gear_Temp, Gen1_Temp, Control_Temp, Bearing_Temp, Hydraulic_Temp, Date_S, Time_S";

        public string FieldType7 = "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, RRPM, GRPM, Windspeed, Date, Time, Power, Reactive_Power, L_N_Voltage_R, L_N_Voltage_Y, L_N_Voltage_B, L_L_Voltage_RY, L_L_Voltage_YB, L_L_Voltage_BR, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, Active_Total_Gen_Import, Active_Total_Gen_Export, Reactive_Total_Gen_Import, Reactive_Total_Gen_Export, Active_Gen1_Import, Active_Gen1_Export, Reactive_Gen1_Import, Reactive_Gen1_Export, Active_Gen2_Import, Active_Gen2_Export, Reactive_Gen2_Import, Reactive_Gen2_Export, G1_Connected_Counts, G2_Connected_Counts, Gen_Init_Date, Gen_Init_Time, Status, Control_Panel_Temp, Gear_Bearing1_Temp, Gear_Bearing2_Temp, Gear_Box_Oil_Temp, Gen_Winding1_Temp, Gen_Winding2_Temp, Gen_DE_Bearing_Temp, Gen_DE_NDE_Bearing_Temp, Nacelle_Temp, Main_Bearing_Temp, Transformer_Oil_Temp, Nacelle_Position, Cable_Twist, Tip_Pressure, Kwh_Positive, Kwh_Negative, Kvar_Positive, Kvar_Negative, Total_Hours, Operate_Hours, Grid_Failure_Hours, Stopped_Hours, Min3_Wind_Speed, Min3_Wind_Dir, Min3_Active_Power, Date_S, Time_S";
        //                         "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, RRPM, GRPM, Windspeed, Date, Time, Power, Reactive_Power, L_N_Voltage_R, L_N_Voltage_Y, L_N_Voltage_B, L_L_Voltage_RY, L_L_Voltage_YB, L_L_Voltage_BR, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, Active_Gen1_Import, Active_Gen2_Import, Active_Total_Gen_Import, Active_Gen1_Export, Active_Gen2_Export, Active_Total_Gen_Export, Reactive_Gen1_Import, Reactive_Gen2_Import, Reactive_Total_Gen_Import, Reactive_Gen1_Export, Reactive_Gen2_Export, Reactive_Total_Gen_Export, G1_Connected_Counts, G2_Connected_Counts, Gen_Init_Date, Gen_Init_Time, Status, Control_Panel_Temp, Gear_Bearing1_Temp, Gear_Bearing2_Temp, Gear_Box_Oil_Temp, Gen_Winding1_Temp, Gen_Winding2_Temp, Gen_DE_Bearing_Temp, Gen_DE_NDE_Bearing_Temp, Nacelle_Temp, Main_Bearing_Temp, Transformer_Oil_Temp, Nacelle_Position, Cable_Twist, Tip_Pressure, Kwh_Positive, Kwh_Negative, Kvar_Positive, Kvar_Negative, Total_Hours, Operate_Hours, Grid_Failure_Hours, Stopped_Hours, Min3_Wind_Speed, Min3_Wind_Dir, Min3_Active_Power, Date_S, Time_S"

        public string FieldType8 = "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, RRPM, GRPM,Windspeed,Date,Time,Power,Reactive_Power,L_N_Voltage_R,L_N_Voltage_Y,L_N_Voltage_B,L_L_Voltage_RY,L_L_Voltage_YB,L_L_Voltage_BR,Rphase_Current,Yphase_Current,Bphase_Current,Power_factor,Frequency,Active_Total_Gen_Import,Active_Total_Gen_Export,Reactive_Total_Gen_Import,Reactive_Total_Gen_Export,Active_Gen1_Import,Active_Gen2_Import,Active_Gen1_Export,Active_Gen2_Export,Reactive_Gen1_Import,Reactive_Gen2_Import,Reactive_Gen1_Export,Reactive_Gen2_Export,G1_Connected_Counts,G2_Connected_Counts,Gen_Init_Date,Gen_Init_Time,Status,Control_Panel_Temp,Gear_Bearing1_Temp,Gear_Bearing2_Temp,Gear_Box_Oil_Temp,Gen_Winding1_Temp,Gen_Winding2_Temp,Gen_DE_Bearing_Temp,Gen_DE_NDE_Bearing_Temp,Nacelle_Temp,Nacelle_Position,Cable_Twist,Kwh_Positive,Kwh_Negative,Kvar_Positive,Kvar_Negative,Total_Hours,Operate_Hours,Grid_Failure_Hours,Stopped_Hours,Min3_Wind_Speed,Min3_Wind_Dir,Min3_Active_Power,Date_S, Time_S";

        public string FieldType10 = "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Production_Total, Total_Hours, Line_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Gen2_Hours, Ambient_Temp, Gen1_Temp, Gear_Temp, Gen2_Temp, Hydraulic_Temp, Nacel_Temp, Control_Temp, Bearing_Temp, Date_S, Time_S";

        //public string FieldType9 = "Message_ID, IMEI,DATE_F, TIME_F, Project_Version, Model_Name, PV_Instant_Power, AC_Output_Voltage, AC_Input_Voltage, Frequency, Daily_Generated_Units, Load_Level, Temperature, PV_Voltage, PV_Charging_Current, Battery_Present_Voltage, Battery_Charged_Level, Rated_Battery_Voltage, Rated_Output_Voltage, Date, Time, Serial";
        public string ErrorData_FieldType1 = "IMEI, Date_F, Time_F, Status, Phone,Date,Time,Date_S, Time_S, Project_Version";
        public string ErrorData_FieldType2 = "IMEI, Date_F, Time_F, Status, Phone,Date,Time,Date_S, Time_S, Project_Version";
        public string ErrorData_FieldType3 = "IMEI, Date_F, Time_F, Status, Phone,Date,Time,Date_S, Time_S, Project_Version";
        public string ErrorData_FieldType4 = "IMEI, Date_F, Time_F, Status, Phone,Date,Time,Date_S, Time_S, Project_Version";
        public string ErrorData_FieldType5 = "IMEI, Date_F, Time_F, Status, Phone,Date,Time,Date_S, Time_S, Project_Version";
        public string ErrorData_FieldType6 = "IMEI, Date_F, Time_F, Status, Phone,Date,Time,Date_S, Time_S, Project_Version";
        public string ErrorData_FieldType7 = "IMEI, Date_F, Time_F, Status, Phone,Date,Time,Date_S, Time_S, Project_Version";
        public string ErrorData_FieldType8 = "IMEI, Date_F, Time_F, Status, Phone,Date,Time,Date_S, Time_S, Project_Version";
        //public string ErrorData_FieldType9 = "IMEI, Date_F, Time_F, Error, Phone";
        public string ErrorData_FieldType10 = "IMEI, Date_F, Time_F, Status, Phone,Date,Time,Date_S, Time_S, Project_Version";
        //public string LatestErrorData = "IMEI, Device_Name, Date_F, Time_F, Status, Project_Version, Date_S, Time_S";

        public string IpTable_Filed = "IMEI, IP_Address, Date_Of_Listener, Date_Stamp_IP, Date_Stamp_Data, Valid_Pkt, Error_Pkt";
        //Index_ID, IMEI, IP_Address, Date_Of_Listener, Date_Stamp_IP, Date_Stamp_Data, Valid_Pkt, Error_Pkt

        public static string[] GetLatestDeviceData(int format, string IMEI, int Account_ID)
        {
            string[] latestDat = LatestDeviceData.Split(',');
            string queryVal = "'";
            string[] Query = new string[2];
            string TableName = GetDatabaseInformation.GetTableName(format);
            string GAD_time = string.Empty;

            if (Account_ID == 200 || Account_ID == 100063)
                GAD_time = " and Hour(Time_S) >= 6 ";

            //Index_ID, IMEI, Date_F, Time_F, Power, WindSpeed, Status, PAT_Gen1_Max, PAT_Gen1_Min, PAT_Gen2_Max, PAT_Gen2_Min, Date_S, Time_S, Gen1_Hours_Max, Gen1_Hours_Min, Gen2_Hours_Max, Gen2_Hours_Min

            if (format == 1 || format == 6)
            {
                Query[0] = "Select IMEI, Date_F, Time_F, Power, WindSpeed, Status, Date_S, Time_S, Date, Time from " + TableName + " where IMEI = '" + IMEI + "' and DATE_S=curdate() order by Record_Index desc limit  1";
                Query[1] = "Select MAX(PAT_Gen2) as PAT_Gen1_Max, MIN(PAT_Gen2) as PAT_Gen1_Min, MAX(Run_Hours) as Gen1_Hours_Max, MIN(Run_Hours) as Gen1_Hours_Min from " + TableName + " where IMEI = '" + IMEI + "' and DATE_S=curdate() " + GAD_time;
            }
            else if (format == 2 || format == 4)
            {
                Query[0] = "Select IMEI, Date_F, Time_F, Power, WindSpeed, Status, Date_S, Time_S, Date, Time from " + TableName + " where IMEI = '" + IMEI + "' and DATE_S=curdate() order by Record_Index desc limit  1";
                Query[1] = "Select MAX(PAT_Gen1) as PAT_Gen1_Max, MIN(PAT_Gen1) as PAT_Gen1_Min, MAX(PAT_Gen2) as PAT_Gen2_Max, min(PAT_Gen2) as PAT_Gen2_Min, MAX(Gen1_Hours) as Gen1_Hours_Max,MIN(Gen1_Hours) as Gen1_Hours_Min, MAX(Gen2_Hours) as Gen2_Hours_Max,MIN(Gen2_Hours) as Gen2_Hours_Min from " + TableName + " where IMEI = '" + IMEI + "' and DATE_S=curdate() " + GAD_time;
            }
            else if (format == 3)
            {
                Query[0] = "Select IMEI, Date_F, Time_F, Power, WindSpeed, Status, Date_S, Time_S, Date, Time from " + TableName + " where IMEI = '" + IMEI + "' and DATE_S=curdate() order by Record_Index desc limit  1";
                Query[1] = "Select MAX(Production_Total) as PAT_Gen1_Max, MIN(Production_Total) as PAT_Gen1_Min, MAX(Gen1_Hours) as Gen1_Hours_Max, MIN(Gen1_Hours) as Gen1_Hours_Min,MAX(Gen2_Hours) as Gen2_Hours_Max,MIN(Gen2_Hours) as Gen2_Hours_Min from " + TableName + " where IMEI = '" + IMEI + "' and DATE_S=curdate() " + GAD_time;
            }
            else if (format == 7 || format == 8)
            {
                Query[0] = "Select IMEI, Date_F, Time_F, Power, WindSpeed, Status, Date_S, Time_S, Date, Time from " + TableName + " where IMEI = '" + IMEI + "' and DATE_S=curdate() order by Record_Index desc limit  1";
                Query[1] = "Select MAX(Kwh_Positive) as PAT_Gen1_Max, MIN(Kwh_Positive)  as PAT_Gen1_Min, MAX(Operate_Hours) as Gen1_Hours_Max, MIN(Operate_Hours) as Gen1_Hours_Min from " + TableName + " where IMEI = '" + IMEI + "' and DATE_S=curdate() " + GAD_time;
            }
            else if (format == 10)
            {
                Query[0] = "Select IMEI, Date_F, Time_F, Power, WindSpeed, Status, Date_S, Time_S, Date, Time from " + TableName + " where IMEI = '" + IMEI + "' and DATE_S=curdate() order by Record_Index desc limit  1";
                Query[1] = "Select MAX(Production_Total) as PAT_Gen1_Max, MIN(Production_Total) as PAT_Gen1_Min, MAX(Line_Hours) as Gen1_Hours_Max, MIN(Line_Hours) as Gen1_Hours_Min from " + TableName + " where IMEI = '" + IMEI + "' and DATE_S=curdate() AND Production_Total <> '0' and Line_OK <> '0' " + GAD_time;
            }

            //if(format == 3)
            //  ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.LoadInDatabase, IMEI + " No records to load - Query: " + Query[1], "Q1", "COMMON");

            return Query;

        }

        public static string GetLatestErrorData(int format, string IMEI)
        {
            string[] latestDat = LatestDeviceData.Split(',');
            string Query = string.Empty;
            string TableName = GetDatabaseInformation.GetErrorTableName(format);
            Query = "Select IMEI, Date_F, Time_F, Status, Project_Version, Date_S, Time_S, Date, Time from " + TableName + " where IMEI = '" + IMEI + "' and DATE_S=curdate() order by Record_Index desc limit  1";
            return Query;

        }


        public static string GetTableName(int i)
        {
            string TableName = "";
            switch (i)
            {
                case 0:
                    TableName = "device_data";
                    break;
                case 1:
                    TableName = "device_data";
                    break;
                case 2:
                    TableName = "device_data_f2";
                    break;
                case 3:
                    TableName = "device_data_f3";
                    break;
                case 4:
                    TableName = "device_data_f4";
                    break;
                case 5:
                    TableName = "device_data_f5";
                    break;
                case 6:
                    TableName = "device_data_f6";
                    break;
                case 7:
                    TableName = "device_data_f7";
                    break;
                case 8:
                    TableName = "device_data_f8";
                    break;
                case 9:
                    TableName = "device_data_f9";
                    break;
                case 10:
                    TableName = "device_data_f10";
                    break;

            }

            return TableName;

        }

        public static string GetErrorTableName(int i)
        {
            string TableName = "";
            switch (i)
            {
                case 0:
                    TableName = "error_data";
                    break;
                case 1:
                    TableName = "error_data";
                    break;
                case 2:
                    TableName = "error_data_f2";
                    break;
                case 3:
                    TableName = "error_data_f3";
                    break;
                case 4:
                    TableName = "error_data_f4";
                    break;
                case 5:
                    TableName = "error_data_f5";
                    break;
                case 6:
                    TableName = "error_data_f6";
                    break;
                case 7:
                    TableName = "error_data_f7";
                    break;
                case 8:
                    TableName = "error_data_f8";
                    break;
                case 9:
                    TableName = "error_data_f9";
                    break;
                case 10:
                    TableName = "error_data_f10";
                    break;

            }

            return TableName;

        }

        public static int GetDatabaseType()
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

        public string[] GetDatabseName(string IMEI)
        {
            string[] DatabaseDetails = new string[3];
            DatabaseDetails[0] = "DatabaseName";
            DatabaseDetails[1] = "Username";
            DatabaseDetails[1] = "Password";

            return DatabaseDetails;

        }

        public string[] ValidDataResult_ByDataType(string[] DeviceData, int Type)
        {
            string[] Result = new string[3];
            int _Type = Type;

            switch (_Type)
            {
                case 0:
                    Result = null;
                    break;
                case 1:
                    Result = DataType1(DeviceData, false);
                    break;
                case 2:
                    Result = DataType2(DeviceData, false);
                    break;
                case 3:
                    Result = DataType3(DeviceData, false);
                    break;
                case 4:
                    Result = DataType4(DeviceData, false);
                    break;
                case 5:
                    Result = DataType5(DeviceData, false);
                    break;
                case 6:
                    Result = DataType6(DeviceData, false);
                    break;
                case 7:
                    Result = DataType7(DeviceData, false);
                    break;
                case 8:
                    Result = DataType8(DeviceData, false);
                    break;
                case 9:
                    Result = DataType9(DeviceData, false);
                    break;
                case 10:
                    Result = DataType10(DeviceData, false);
                    break;
            }


            return Result;
        }

        public string[] ErrorDataResult_ByDataType(string[] DeviceData, int Type)
        {
            string[] Result = new string[3];
            int _Type = Type;


            switch (_Type)
            {
                case 0:
                    Result = null;
                    break;
                case 1:
                    Result = DataType1(DeviceData, true);
                    break;
                case 2:
                    Result = DataType2(DeviceData, true);
                    break;
                case 3:
                    Result = DataType3(DeviceData, true);
                    break;
                case 4:
                    Result = DataType4(DeviceData, true);
                    break;
                case 5:
                    Result = DataType5(DeviceData, true);
                    break;
                case 6:
                    Result = DataType6(DeviceData, true);
                    break;
                case 7:
                    Result = DataType7(DeviceData, true);
                    break;
                case 8:
                    Result = DataType8(DeviceData, true);
                    break;
                case 9:
                    Result = DataType9(DeviceData, true);
                    break;
                case 10:
                    Result = DataType10(DeviceData, true);
                    break;
            }


            return Result;
        }

        private bool CheckGridDrop(string[] data)
        {
            try
            {
                for (int i = 0; i < data.Length; i++)
                {
                    if (data[i].Contains("Grid"))
                        return true;
                }
                return false;
            }
            catch
            { return false; }
        }

        private bool CheckId_Number(string[] data)
        {
            return true;
        }

        private string ServerDateTime()
        {
            return ",curdate(),curtime()";
            //return ",DATE_FORMAT(curdate(),'%d.%m.%Y'),curtime()";
            //return ",'" + DateTime.Now.Date.ToString("dd.MM.yyyy") + "','" + DateTime.Now.ToString("HH:mm:ss") + "'";
        }


        private string[] GequerryforerrorPackets(bool IsError, string[] DeviceData, string ErrorTableName)
        {
            string[] Result = new string[3];
            string queryVal = string.Empty;
            string Query = string.Empty;
            try
            {
                //[$WTWMD,imei,240.240.20240,240:240:240,WTV,V00002,GridDrop,26-Aug-15,09:55:32#,1#
                //[$WTWMD,imei,26.08.2015,11:31:54,WTV,V00002,Run    : Checking wind direction,26-Aug-15,11:55:01#,4#
                //$WTWMD,359771034651508,26.08.2015,00:12:53,WTV,V00001,GridDrop,#,146#
                //$WTWMD,863071016657600,29.08.2015,00:16:57,WTM,M00001,,CP,Grid Drop#,338#
                if (DeviceData.Length >= 7 && DeviceData.Length < 10)
                {
                    if (IsError == true && DeviceData[5].Contains("00001"))
                    {

                        string[] Date = DeviceData[2].Trim().Split('.');
                        string ModDate = Date[2] + "-" + Date[1] + "-" + Date[0];

                        queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + ModDate.Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";

                        if (DeviceData.Length == 7 || DeviceData.Length == 8)
                            queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";
                        else if (DeviceData.Length == 9)
                            queryVal = queryVal + "'" + DeviceData[8].Trim().ToString() + "',";

                        //if (DeviceData.Length == 9)
                        //    queryVal = queryVal + "'','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "'";  // Phone 
                        //else if (DeviceData.Length == 7 || DeviceData.Length == 8 || DeviceData.Length == 10)

                        queryVal = queryVal + "'','',''"; // Phone 


                        Query = "insert into " + ErrorTableName + "( " + ErrorData_FieldType1 + ") VALUES (" + queryVal + ServerDateTime() + ",'1')";
                        Result[0] = Query;
                        Result[1] = ErrorData_FieldType1;
                        Result[2] = queryVal + ServerDateTime() + ",'1'";

                    }
                    else if (IsError == true && DeviceData[5].Contains("00002"))
                    {
                        string[] Date = DeviceData[2].Trim().Split('.');
                        string ModDate = Date[2] + "-" + Date[1] + "-" + Date[0];

                        queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + ModDate.Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                        if (DeviceData.Length == 9)
                            queryVal = queryVal + "'','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "'";  // Phone 
                        else if (DeviceData.Length == 7)
                            queryVal = queryVal + "'','',''"; // Phone 
                        else
                        {
                            ErrorLog.Log("Packet Error=  ", " Device Length = " + DeviceData.Count());
                            Result = null;

                        }


                        Query = "insert into " + ErrorTableName + "( " + ErrorData_FieldType1 + ") VALUES (" + queryVal + ServerDateTime() + ",'2')";
                        Result[0] = Query;
                        Result[1] = ErrorData_FieldType1;
                        Result[2] = queryVal + ServerDateTime() + ",'2'";
                    }
                    else if (IsError == true && DeviceData[5].Contains("00003"))
                    {
                        string[] Date = DeviceData[2].Trim().Split('.');
                        string ModDate = Date[2] + "-" + Date[1] + "-" + Date[0];

                        queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + ModDate.Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                        if (DeviceData.Length == 8)
                        {
                            queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "',";
                            queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "','',''";  // Phone 
                        }
                        else
                        {
                            ErrorLog.Log("Packet Phone Error=  ", " Device Length = " + DeviceData.Count());
                            Result = null;

                        }
                        ///PHONE nUMBER

                        Query = "insert into " + ErrorTableName + "( " + ErrorData_FieldType1 + ") VALUES (" + queryVal + ServerDateTime() + ",'3')";
                        Result[0] = Query;
                        Result[1] = ErrorData_FieldType6;
                        Result[2] = queryVal + ServerDateTime() + ",'3'";
                    }
                    else
                    {
                        ErrorLog.Log("Empty", "GequerryforerrorPackets: IsError =  " + IsError.ToString() + "; Version = " + DeviceData[5].Trim().ToString() + " ; Count = " + DeviceData.Count());
                        Result = null;
                    }

                    //ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, Query, "EQ", "COMMON");
                }

                //Result[3] = "insert into device_data( " + LatestDeviceData + ") VALUES (" + GetLatestData(Err.Split(',')) + ")";
            }
            catch (Exception ec)
            {

                ErrorLog.Log_Exception(ec, "GequerryforerrorPackets: QueryVal - " + queryVal + "; Query - " + Query);
                Result = null;
            }
            return Result;
        }

        private string[] DataType1(string[] DeviceData, bool IsError)
        {
            try
            {
                string[] Result = new string[3];
                string queryVal = "'";
                string Query = string.Empty;
                int packetLength = DeviceData.Length;
                string dateTime = ",'" + DateTime.Now.Date.ToString("yyyy-MM-dd") + "','" + DateTime.Now.ToShortTimeString() + "'";
                string LatestData = string.Empty;
                if (IsError == false && DeviceData[5].Contains("00001") && ((packetLength) == 37))
                {

                    packetLength = (packetLength > 37 ? 37 : packetLength);


                    for (int k = 0; k < packetLength; k++)
                    {
                        string addVal = DeviceData[k].Trim();
                        addVal = addVal.Replace(")", "");

                        if (k == 2)
                        {
                            string[] splitVal = DeviceData[k].Split('.');
                            addVal = DeviceData[k];// splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
                            //string[] Date = DeviceData[2].Trim().Split('.');
                            //string ModDate = Date[2] + "-" + Date[1] + "-" + Date[0];
                            //addVal = ModDate;

                            //ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, DeviceData[k] + " * " + addVal, "IC", "COMMON");
                            try
                            {
                                DateTime dt = DateTime.ParseExact(addVal + " " + DeviceData[3], "dd.MM.yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
                                addVal = dt.ToString("yyyy-MM-dd");
                            }
                            catch (Exception ec)
                            {
                                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "Date_F_1 Error For IMEI " + DeviceData[1] + ";" + DeviceData[2] + " " + DeviceData[3] + ";" + ec.Message, "ER", "COMMON");
                                addVal = DateTime.Now.ToString("yyyy-MM-dd");
                                DeviceData[3] = DateTime.Now.ToString("HH:mm:ss");
                                // return null;
                            }

                        }
                        if (k == 8)
                        {
                            addVal = addVal.Replace("m/s", string.Empty).Trim();
                        }

                        if (addVal == "")
                            addVal = "0";

                        queryVal = queryVal + addVal;
                        if (k < packetLength - 1)
                            queryVal = queryVal + "','";
                        else
                            queryVal = queryVal + "'";
                    }

                    Query = "insert into device_data( " + FieldType1 + ") VALUES (" + queryVal + ServerDateTime() + ")";


                    Result[0] = Query;
                    Result[1] = FieldType1;
                    Result[2] = queryVal + ServerDateTime();
                    //Result[3] = "insert into device_data( " + LatestDeviceData + ") VALUES (" + GetLatestData(LatestData.Split(',')) + ")";
                }
                else
                {
                    Result = GequerryforerrorPackets(IsError, DeviceData, "error_data");
                }

                return Result;
            }
            catch (Exception ec)
            {
                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "DataType1;" + ec.Message, "ER", "COMMON");
                return null;
            }
        }
        private string[] DataType2(string[] DeviceData, bool IsError)
        {
            try
            {
                string[] Result = new string[3];
                string queryVal = "'";
                string Query = string.Empty;
                int packetLength = DeviceData.Length;
                if (IsError == false && DeviceData[5].Contains("00001") && ((packetLength + 1) == 31 || (packetLength + 1) == 32))
                {
                    for (int k = 0; k < packetLength; k++)
                    {

                        string addVal = DeviceData[k].Trim();
                        addVal = addVal.Replace(")", "");


                        if (k == 2)
                        {
                            string[] splitVal = DeviceData[k].Split('.');
                            addVal = DeviceData[k];// splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
                            //ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, DeviceData[k] + " * " + addVal, "IC", "COMMON");
                            try
                            {
                                DateTime dt = DateTime.ParseExact(addVal + " " + DeviceData[3], "dd.MM.yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
                                addVal = dt.ToString("yyyy-MM-dd");
                            }
                            catch (Exception ec)
                            {
                                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "Date_F_2 Error For IMEI " + DeviceData[1] + ";" + DeviceData[2] + " " + DeviceData[3] + ";" + ec.Message, "ER", "COMMON");
                                addVal = DateTime.Now.ToString("yyyy-MM-dd");
                                DeviceData[3] = DateTime.Now.ToString("HH:mm:ss");
                            }
                        }


                        if (addVal == "")
                            addVal = "0";
                        queryVal = queryVal + addVal;


                        if (k < packetLength - 1)
                            queryVal = queryVal + "','";
                        else
                            queryVal = queryVal + "'";

                        if (packetLength == 30 && k == 14)
                        {
                            queryVal = queryVal + "','";
                        }


                    }
                    Query = "insert into device_data_f2( " + FieldType2 + ") VALUES (" + queryVal + ServerDateTime() + ")";
                    Result[0] = Query;
                    Result[1] = FieldType2;
                    Result[2] = queryVal + ServerDateTime();
                }
                else
                {
                    Result = GequerryforerrorPackets(IsError, DeviceData, "error_data_f2");
                }
                return Result;
            }
            catch (Exception ec)
            {
                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "DataType2;" + ec.Message, "ER", "COMMON");
                return null;
            }
        }
        private string[] DataType3(string[] DeviceData, bool IsError)
        {
            try
            {
                string[] Result = new string[3];
                string queryVal = "'";
                string Query = string.Empty;
                int packetLength = DeviceData.Length;
                if (IsError == false && DeviceData[5].Contains("00001") && ((packetLength + 1) == 57))
                {
                    for (int k = 0; k < packetLength; k++)
                    {
                        string addVal = DeviceData[k].Trim();
                        addVal = addVal.Replace(")", "");
                        if (k == 2)
                        {
                            string[] splitVal = DeviceData[k].Split('.');
                            addVal = DeviceData[k];// splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
                            //ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, DeviceData[k] + " * " + addVal, "IC", "COMMON");
                            try
                            {
                                DateTime dt = DateTime.ParseExact(addVal + " " + DeviceData[3], "dd.MM.yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
                                addVal = dt.ToString("yyyy-MM-dd");
                            }
                            catch (Exception ec)
                            {
                                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "Date_F_3 Error For IMEI " + DeviceData[1] + ";" + DeviceData[2] + " " + DeviceData[3] + ";" + ec.Message, "ER", "COMMON");
                                addVal = DateTime.Now.ToString("yyyy-MM-dd");
                                DeviceData[3] = DateTime.Now.ToString("HH:mm:ss");
                            }
                        }

                        queryVal = queryVal + addVal;
                        if (k < packetLength - 1)
                            queryVal = queryVal + "','";
                        else
                            queryVal = queryVal + "'";

                    }
                    Query = "insert into device_data_f3( " + FieldType3 + ") VALUES (" + queryVal + ServerDateTime() + ")";
                    Result[0] = Query;
                    Result[1] = FieldType3;
                    Result[2] = queryVal + ServerDateTime();
                }
                else
                {
                    Result = GequerryforerrorPackets(IsError, DeviceData, "error_data_f3");
                }

                return Result;
            }
            catch (Exception ec)
            {
                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "DataType3;" + ec.Message, "ER", "COMMON");
                return null;
            }
        }


        private string[] DataType4(string[] DeviceData, bool IsError)
        {
            try
            {
                string[] Result = new string[3];
                string queryVal = "'";
                string Query = string.Empty;
                int packetLength = DeviceData.Length;
                if (IsError == false && DeviceData[5].Contains("00001"))
                {
                    for (int k = 0; k < packetLength; k++)
                    {
                        //if (k != 30)
                        {
                            string addVal = DeviceData[k].Trim();
                            addVal = addVal.Replace(")", "");
                            //ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, DeviceData[k] + " * " + addVal, "IC", "COMMON");

                            if (addVal == "")
                                addVal = "0";

                            queryVal = queryVal + addVal;


                            if (k < packetLength - 1)
                                queryVal = queryVal + "','";
                            else
                                queryVal = queryVal + "'";
                        }

                    }
                    Query = "insert into device_data_f4( " + FieldType4 + ") VALUES (" + queryVal + ServerDateTime() + ")";
                    Result[0] = Query;
                    Result[1] = FieldType4;
                    Result[2] = queryVal + ServerDateTime();
                }
                else
                {
                    Result = GequerryforerrorPackets(IsError, DeviceData, "error_data_f4");
                }
                return Result;
            }
            catch (Exception ec)
            {
                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "DataType4;" + ec.Message, "ER", "COMMON");
                return null;
            }
        }

        private string[] DataType5(string[] DeviceData, bool IsError)
        {
            string[] Result = new string[3];
            string queryVal = "'";
            string Query = string.Empty;
            int packetLength = DeviceData.Length;
            if (IsError == false && DeviceData[5].Contains("00001") && ((packetLength + 1) == 38))
            {
                for (int k = 0; k < packetLength; k++)
                {
                    string addVal = DeviceData[k].Trim();
                    addVal = addVal.Replace(")", "");
                    if (k == 2)
                    {
                        string[] splitVal = DeviceData[k].Split('.');
                        addVal = DeviceData[k];// splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
                        //ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, DeviceData[k] + " * " + addVal, "IC", "COMMON");
                        try
                        {
                            DateTime dt = DateTime.ParseExact(addVal + " " + DeviceData[3], "dd.MM.yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
                            addVal = dt.ToString("yyyy-MM-dd");
                            /////DateTime dt = DateTime.ParseExact(addVal + " " + DeviceData[3], "dd.MM.yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

                            //DateTime.ParseExact(addVal + " " + DeviceData[3], "dd.MM.yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
                        }
                        catch (Exception ec)
                        {
                            ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "Date_F_5 Error For IMEI " + DeviceData[1] + ";" + DeviceData[2] + " " + DeviceData[3] + ";" + ec.Message, "ER", "COMMON");
                            return null;
                        }
                    }
                    if (k > 5 && k < 37)
                    {
                        try
                        {
                            double d = Convert.ToDouble(addVal);
                        }
                        catch
                        {
                            return Result;
                        }
                    }
                    queryVal = queryVal + addVal;



                    if (k < packetLength - 1)
                        queryVal = queryVal + "','";
                    else
                        queryVal = queryVal + "'";
                }
                Query = "insert into device_data_f5( " + FieldType5 + ") VALUES (" + queryVal + ServerDateTime() + ")";
                Result[0] = Query;
                Result[1] = FieldType5;
                Result[2] = queryVal + ServerDateTime();
            }
            else
            {
                Result = GequerryforerrorPackets(IsError, DeviceData, "error_data_f5");
            }
            //MessageBox.Show(Query);
            return Result;
        }

        private string[] DataType6(string[] DeviceData, bool IsError)
        {
            try
            {
                string[] Result = new string[3];
                string queryVal = "'";
                string Query = string.Empty;
                int packetLength = DeviceData.Length;
                if (IsError == false && DeviceData[5].Contains("00001") && ((packetLength + 1) == 55))
                {
                    packetLength = (packetLength > 54 ? 54 : packetLength);

                    for (int k = 0; k < packetLength; k++)
                    {
                        string addVal = DeviceData[k].Split('k')[0].Trim();
                        addVal = addVal.Replace(")", "");

                        if (k == 2)
                        {
                            string[] splitVal = DeviceData[k].Split('.');
                            addVal = DeviceData[k];// splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
                            //ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, DeviceData[k] + " * " + addVal, "IC", "COMMON");
                            try
                            {
                                DateTime dt = DateTime.ParseExact(addVal + " " + DeviceData[3], "dd.MM.yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
                                addVal = dt.ToString("yyyy-MM-dd");
                            }
                            catch (Exception ec)
                            {
                                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "Date_F_6 Error For IMEI " + DeviceData[1] + ";" + DeviceData[2] + " " + DeviceData[3] + ";" + ec.Message, "ER", "COMMON");
                                addVal = DateTime.Now.ToString("yyyy-MM-dd");
                                DeviceData[3] = DateTime.Now.ToString("HH:mm:ss");
                            }
                        }

                        queryVal = queryVal + addVal;
                        if (k < packetLength - 1)
                            queryVal = queryVal + "','";
                        else
                            queryVal = queryVal + "'";

                    }
                    Query = "insert into device_data_f6( " + FieldType6 + ") VALUES (" + queryVal + ServerDateTime() + ")";
                    Result[0] = Query;
                    Result[1] = FieldType6;
                    Result[2] = queryVal + ServerDateTime();
                }
                else
                {
                    Result = GequerryforerrorPackets(IsError, DeviceData, "error_data_f6");
                }
                return Result;
            }
            catch (Exception ec)
            {
                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "DataType6;" + ec.Message, "ER", "COMMON");
                return null;
            }
        }

        private string[] DataType7(string[] DeviceData, bool IsError)
        {
            try
            {
                string[] Result = new string[3];
                string queryVal = "'";
                string Query = string.Empty;
                int packetLength = DeviceData.Length;
                if (IsError == false && DeviceData[5].Contains("00001"))//&& ((packetLength + 1) == 42))
                {
                    for (int k = 0; k < packetLength; k++)
                    {
                        string addVal = DeviceData[k].Split('k')[0].Trim();
                        addVal = addVal.Replace(")", "");
                        if (k == 2)
                        {
                            string[] splitVal = DeviceData[k].Split('.');
                            addVal = DeviceData[k];// splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
                            //ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, DeviceData[k] + " * " + addVal, "IC", "COMMON");
                            try
                            {
                                DateTime dt = DateTime.ParseExact(addVal + " " + DeviceData[3], "dd.MM.yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
                                addVal = dt.ToString("yyyy-MM-dd");
                            }
                            catch (Exception ec)
                            {
                                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "Date_F_6 Error For IMEI " + DeviceData[1] + ";" + DeviceData[2] + " " + DeviceData[3] + ";" + ec.Message, "ER", "COMMON");
                                addVal = DateTime.Now.ToString("yyyy-MM-dd");
                                DeviceData[3] = DateTime.Now.ToString("HH:mm:ss");
                            }
                        }
                        else if (k == 39)
                        {
                            addVal = DeviceData[k].Split('.')[0];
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
                    Query = "insert into device_data_f7( " + FieldType7 + ") VALUES (" + queryVal + ServerDateTime() + ")";
                    // ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, Query, "T7", "COMMON");
                    Result[0] = Query;
                    Result[1] = FieldType7;
                    Result[2] = queryVal + ServerDateTime();
                }
                else
                {
                    Result = GequerryforerrorPackets(IsError, DeviceData, "error_data_f7");
                }
                //MessageBox.Show(Query);
                return Result;
            }
            catch (Exception ec)
            {
                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "DataType7;" + ec.Message, "ER", "COMMON");
                return null;
            }
        }
        private string[] DataType8(string[] DeviceData, bool IsError)
        {
            try
            {
                string[] Result = new string[3];
                string queryVal = "'";
                string Query = string.Empty;
                int packetLength = DeviceData.Length;
                if (IsError == false && DeviceData[5].Contains("00001"))
                {
                    for (int k = 0; k < packetLength; k++)
                    {

                        string addVal = DeviceData[k].Split('k')[0].Trim();
                        addVal = addVal.Replace(")", "");
                        if (k == 2)
                        {
                            string[] splitVal = DeviceData[k].Split('.');
                            addVal = DeviceData[k];// splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
                            //ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, DeviceData[k] + " * " + addVal, "IC", "COMMON");
                            try
                            {
                                DateTime dt = DateTime.ParseExact(addVal + " " + DeviceData[3], "dd.MM.yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
                                addVal = dt.ToString("yyyy-MM-dd");
                            }
                            catch (Exception ec)
                            {
                                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "Date_F_6 Error For IMEI " + DeviceData[1] + ";" + DeviceData[2] + " " + DeviceData[3] + ";" + ec.Message, "ER", "COMMON");
                                addVal = DateTime.Now.ToString("yyyy-MM-dd");
                                DeviceData[3] = DateTime.Now.ToString("HH:mm:ss");
                            }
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
                    Query = "insert into device_data_f8( " + FieldType8 + ") VALUES (" + queryVal + ServerDateTime() + ")";
                    Result[0] = Query;
                    Result[1] = FieldType8;
                    Result[2] = queryVal + ServerDateTime();
                }
                else
                {
                    Result = GequerryforerrorPackets(IsError, DeviceData, "error_data_f8");
                }
                return Result;
            }
            catch (Exception ec)
            {
                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "DataType8;" + ec.Message, "ER", "COMMON");
                return null;
            }
        }
        private string[] DataType9(string[] DeviceData, bool IsError)
        {
            string[] Result = new string[3];
            //string queryVal = "'";
            //string Query = string.Empty;
            //int packetLength = DeviceData.Length;
            //if (IsError == false && DeviceData[5].Contains("00001"))
            //{
            //    for (int k = 0; k < packetLength; k++)
            //    {
            //        string addVal = DeviceData[k].Split('k')[0].Trim();
            //        queryVal = queryVal + addVal;
            //        if (k < packetLength - 1)
            //            queryVal = queryVal + "','";
            //        else
            //            queryVal = queryVal + "'";
            //    }
            //    Query = "insert into device_data_f9( " + FieldType9 + ") VALUES (" + queryVal + ServerDateTime() + ")";
            //    Result[0] = Query;
            //    Result[1] = FieldType9;
            //    Result[2] = queryVal + ServerDateTime() ;
            //}
            //else if (IsError == true && DeviceData[5].Contains("00002"))
            //{
            //    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
            //    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
            //    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
            //    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";
            //    queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "'";
            //    Query = "insert into error_data_f9( " + ErrorData_FieldType9 + ") VALUES (" + queryVal + ServerDateTime() + ")";
            //    Result[0] = Query;
            //    Result[1] = ErrorData_FieldType9;
            //    Result[2] = queryVal + ServerDateTime() ;
            //}
            return Result;
        }

        private string[] DataType10(string[] DeviceData, bool IsError)
        {
            try
            {
                string[] Result = new string[3];
                string queryVal = "'";
                string Query = string.Empty;
                int packetLength = DeviceData.Length;
                if (IsError == false && DeviceData[5].Contains("00001"))
                {
                    packetLength = (packetLength > 41 ? 41 : packetLength);
                    for (int k = 0; k < packetLength; k++)
                    {

                        string addVal = DeviceData[k].Split('k')[0].Trim();
                        addVal = addVal.Replace(")", "");

                        // if (addVal != "")
                        {
                            if (k == 2)
                            {
                                string[] splitVal = DeviceData[k].Split('.');
                                addVal = DeviceData[k];// splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
                                //ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, DeviceData[k] + " * " + addVal, "IC", "COMMON");
                                try
                                {
                                    DateTime dt = DateTime.ParseExact(addVal + " " + DeviceData[3], "dd.MM.yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
                                    addVal = dt.ToString("yyyy-MM-dd");
                                }
                                catch (Exception ec)
                                {
                                    ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "Date_F_6 Error For IMEI " + DeviceData[1] + ";" + DeviceData[2] + " " + DeviceData[3] + ";" + ec.Message, "ER", "COMMON");
                                    addVal = DateTime.Now.ToString("yyyy-MM-dd");
                                    DeviceData[3] = DateTime.Now.ToString("HH:mm:ss");
                                }
                            }
                            try
                            {
                                if (k == 11)
                                {
                                    string[] splitVal = DeviceData[k].Split('-');
                                    if (arr.Contains(splitVal[1]) == true)
                                    {
                                        addVal = "20" + splitVal[0] + "." + getMonth(splitVal[1].ToUpper()) + "." + splitVal[2];
                                    }
                                    else
                                    {
                                        addVal = "20" + splitVal[2] + "." + getMonth(splitVal[1].ToUpper()) + "." + splitVal[0];
                                    }
                                }
                            }
                            catch
                            {
                                string[] splitVal = DeviceData[2].Split('.');
                                addVal = DeviceData[k];// splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
                            }

                            if (addVal.Contains("m/s"))
                                addVal = addVal.Remove(addVal.Length - 3, 3);

                            queryVal = queryVal + addVal;
                            if (k < packetLength - 1)
                                queryVal = queryVal + "','";
                            else
                                queryVal = queryVal + "'";

                        }

                    }
                    Query = "insert into device_data_f10( " + FieldType10 + ") VALUES (" + queryVal + ServerDateTime() + ")";
                    Result[0] = Query;
                    Result[1] = FieldType10;
                    Result[2] = queryVal + ServerDateTime();
                }
                else
                {
                    Result = GequerryforerrorPackets(IsError, DeviceData, "error_data_f10");
                }
                return Result;
            }
            catch (Exception ec)
            {
                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "DataType10;" + ec.Message, "ER", "COMMON");
                return null;
            }
        }


        string[] arr = { "JAN", "FEB", "MAR", "APL", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC" };

        public string getMonth(string month)
        {

            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i].Contains(month) || month.Contains(arr[i]))
                {
                    if (i.ToString().Length < 2)
                    {
                        return "0" + (i + 1);
                    }
                    else
                    {
                        return (i + 1).ToString();

                    }
                }


            }

            return month;// if month is invalid , return -1
        }


    }

    public class MySqlDatabase
    {

        public bool MySql_insertData(string Query, string MySql_Connection_String)
        {
            if (!string.IsNullOrEmpty(Query))
            {
                string DataBaseName = string.Empty;

                try
                {
                    try
                    {
                        // ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, Query + ":" + MySql_Connection_String.Split(';')[1], "IO", "COMMON");
                    }
                    catch
                    { }

                    MySqlConnection MyConn2 = new MySqlConnection(MySql_Connection_String);
                    MySqlCommand MyCommand2 = new MySqlCommand(Query, MyConn2);
                    MySqlDataReader MyReader2;
                    MyConn2.Open();
                    try
                    {
                        MyReader2 = MyCommand2.ExecuteReader();
                        MyConn2.Close();
                        //ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "Query INserted Succesfully: " + Query, "IO", "COMMON");
                        return true;
                    }
                    catch (Exception ec)
                    {
                        ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "Failed to Execute Querry: Message - " + ec.Message + " ; " + Query, "ER", "COMMON");
                        //ErrorLog.Log_Exception(ec, Query + ec.Message + " MySql_insertData_exception1");
                        MyConn2.Close();
                        return false;
                    }
                    //return true;
                }
                catch (Exception ec)
                {

                    ErrorLog.Log_Exception(ec, Query + ec.Message + " MySql_insertData_exception2");
                    return false;

                }
            }
            else
            {
                return false;

            }
        }

        public string MySql_GetSingleData(string Query, string Remote_IpAddress, string FolderName, string MySql_Connection_String)
        {
            if (!string.IsNullOrEmpty(Query))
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
                        ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "Failed to Execute Querry: Message - " + ec.Message + " ; " + Query, "ER", "COMMON");
                        //ErrorLog.Log_Exception(ec, Query + ec.Message + " MySql_SelectQuerrya_exception1");
                        MyConn2.Close();
                    }
                    //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query + " :" + type, "OK", "COMMON"); //FolderName);
                    return type;
                }
                catch (Exception ec)
                {
                    //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //FolderName);
                    ErrorLog.Log_Exception(ec, Query + ec.Message + " MySql_SelectQuerry_exception2");
                    return "-1";

                }
            }
            else
            {
                return null;

            }
        }

        public DataTable MySql_GetDataTAble(string Query, string Remote_IpAddress, string FolderName, string MySql_Connection_String)
        {
            if (!string.IsNullOrEmpty(Query))
            {
                try
                {
                    DataTable dt = new DataTable();
                    DataSet ds = new DataSet();
                    MySqlConnection MyConn2 = new MySqlConnection(MySql_Connection_String);
                    MySqlCommand MyCommand2 = new MySqlCommand(Query, MyConn2);
                    try
                    {

                        MyConn2.Open();
                        MySqlDataAdapter dataAdapter = new MySqlDataAdapter(MyCommand2);
                        dataAdapter.Fill(ds);
                        dt = ds.Tables[0];
                        MyConn2.Close();
                        //ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "Querry : " + Query, "OK", "COMMON");
                        return dt;
                    }
                    catch (Exception ec)
                    {
                        dt = null;

                        ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "Failed to Execute Querry: Message - " + ec.Message + " ; " + Query, "ER", "COMMON");
                        //ErrorLog.Log_Exception(ec, Query + ec.Message + " MySql_SelectQuerry_exception2");
                        MyConn2.Close();
                        return dt;
                    }
                }
                catch (Exception ec)
                {
                    //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //FolderName);
                    ErrorLog.Log_Exception(ec, Query + ec.Message + " MySql_SelectQuerry_exception2");
                    return null;
                }
            }
            else
            {
                return null;

            }

        }
    }

    public class SqlDatabase
    {
        public bool Sql_insertData(string Query, string MySql_Connection_String)
        {
            string DataBaseName = string.Empty;

            try
            {

                SqlConnection MyConn2 = new SqlConnection(MySql_Connection_String);
                SqlCommand MyCommand2 = new SqlCommand(Query, MyConn2);
                SqlDataReader MyReader2;
                MyConn2.Open();
                try
                {
                    MyReader2 = MyCommand2.ExecuteReader();
                    MyConn2.Close();
                }
                catch (Exception ec)
                {
                    ErrorLog.Log_Exception(ec, Query + ec.Message + " Sql_insertData_exception1");
                    MyConn2.Close();
                }
                return true;
            }
            catch (Exception ec)
            {

                ErrorLog.Log_Exception(ec, Query + ec.Message + " Sql_insertData_exception2");
                return false;

            }
        }

        public string Sql_SelectQuerry(string Query, string Remote_IpAddress, string FolderName, string MySql_Connection_String)
        {
            try
            {
                SqlConnection MyConn2 = new SqlConnection(MySql_Connection_String);
                SqlCommand MyCommand2 = new SqlCommand(Query, MyConn2);

                MyConn2.Open();
                string type = "";
                try
                {

                    SqlDataReader reader = MyCommand2.ExecuteReader();
                    while (reader.Read())
                    {
                        type = reader[0].ToString();
                    }
                    MyConn2.Close();
                }
                catch (Exception ec)
                {
                    type = "-1";
                    ErrorLog.Log_Exception(ec, Query + ec.Message + " Sql_SelectQuerry_exception1");
                    MyConn2.Close();
                }
                //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query + " :" + type, "OK", "COMMON"); //FolderName);
                return type;
            }
            catch (Exception ec)
            {
                //ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.LoadInDatabase, Query, "ER", "COMMON"); //FolderName);
                ErrorLog.Log_Exception(ec, Query + ec.Message + "Sql_SelectQuerry_exception2");
                return "-1";

            }
        }
    }

}


////if (CheckgridDrop == false)
//                //{
//                queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',"; // Status
//                queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "'"; // Phone 
//                //}
//                //else
//                //{
//                //    queryVal = queryVal + "'" + DeviceData[8].Trim().ToString() + "',"; // Status
//                //    try
//                //    {
//                //        queryVal = queryVal + "'" + DeviceData[9].Trim().ToString() + "'"; // Phone 
//                //    }
//                //    catch
//                //    {
//                //        queryVal = queryVal + "''"; // Phone 
//                //    }
//                //}



////Record_Index, Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Ambient_Temp, Nacelle_Temp, Gear_Temp, Gen1_Temp, Hydraulic_Temp, PATP_Gen1, PATP_Gen2, Total, Line_Ok, Turbine_Ok, Run, Gen1, Date_S, Time_S
//       public string FieldType1 = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Ambient_Temp, Nacelle_Temp, Gear_Temp, Gen1_Temp, Control_Temp, Bearing_Temp, Total_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Hydraulic_Temp, Date_S, Time_S";
//       //                          Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_Factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Ambient_Temp, Nacelle_Temp, Gear_Temp, Gen1_Temp, Control_Temp, Bearing_Temp, Hydraulic_Temp, Total_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Date_S, Time_S

//       public string FieldType2 = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, WindSpeed, GRPM, RRPM, G1_Temp, G2_Temp, G3_Temp, G4_Temp, G5_Temp, G6_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, PAT_Gen1, PAT_Gen2, Import_Kwh, Gen1_Hours, Gen2_Hours, Date, Time, Status, Date_S, Time_S";
//       //                          Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, WindSpeed, GRPM, RRPM, G1_Temp, G2_Temp, G3_Temp, G4_Temp, G5_Temp, G6_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_Factor, PAT_Gen1, PAT_Gen2, Import_Kwh, Gen1_Hours, Gen2_Hours, Date, Time, Status, Date_S, Time_S

//       public string FieldType3 = "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Active_Power, Reactive_Power, Time, Date, Hydraulic_Pressure, Nacelle_Position, Frequency, Power_Factor, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Thyristor_Temp, Main_Panel_Temp, Gen1_Temp, Gen2_Temp, Bearing_Temp, Gear_Temp, Ambient_Temp, Nacel_Temp, Temp9, Temp10, Production_Total, Total_Hours, PAT_Gen1, Gen1_Hours, PAT_Gen2, Gen2_Hours, Import_Kwh, Import_Kvarh, Yaw_CW_Counts, Yaw_CCW_Counts, Dummy1, Dummy2, Dummy3, Dummy4, Dummy5, Dummy6, Dummy7, Dummy8, Dummy9, Dummy10, Dummy11, CPCM, Status,Date_S, Time_S";
//       //                          Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Active_Power, Reactive_Power, Time, Date, Hydraulic_Pressure, Nacelle_Position, Frequency, Power_Factor, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Thyristor_Temp, Main_Panel_Temp, Gen1_Temp, Gen2_Temp, Bearing_Temp, Gear_Temp, Ambient_Temp, Nacel_Temp, Temp9, Temp10, Production_Total, Total_Hours, PAT_Gen1, Gen1_Hours, PAT_Gen2, Gen2_Hours, Import_Kwh, Import_Kvarh, Yaw_CW_Counts, Yaw_CCW_Counts, Dummy1, Dummy2, Dummy3, Dummy4, Dummy5, Dummy6, Dummy7, Dummy8, Dummy9, Dummy10, Dummy11, CPCM, Status, Date_S, Time_S

//       public string FieldType4 = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, WindSpeed, GRPM, RRPM, G1_Temp, G2_Temp, G3_Temp, G4_Temp, G5_Temp, G6_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, G1_Kwh, G2_Kwh, Import_Kwh, G1_Hours, G2_Hours, Date, Time, Yaw_Angle, Twist Pulse, Status,Date_S, Time_S";
//       public string FieldType5 = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Neutral_Current, Resistive_Power_Fundamental_Harmonics, Resistive_Power_Fundamental, Reactive_Power, Apparent_Power, Frequency, R_Power_factor, Y_Power_factor, B_Power_factor, Average_Power_factor, Angle_V1, Angle_V2, Angle_V3, Average_Voltage, Import_Fundamental_Harmonic, Export_Fundamental_Harmonic, Import_Fundamental, Export_Fundamental, Reactive_Quadrat_1, Reactive_Quadrat_4, Reactive_Quadrat_2, Reactive_Quadrat_3, Apparent, Apparent_Import, Apparent_Export, Date_S, Time_S";

//       public string FieldType6 = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status_Old, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, PAM_Gen0, PAM_Gen1, PAM_Gen2, PATP_Gen0, PATP_Gen1, PATP_Gen2, Total_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Month_Total, Month_Line_Ok, Month_Turbine_Ok, Month_Run, Month_Gen1, Trip_Total, Trip_Line_Ok, Trip_Turbine_Ok, Trip_Run, Trip_Gen1, Status, Ambient_Temp, Nacel_Temp, Gear_Temp, Gen1_Temp, Control_Temp, Bearing, Hydraulic_Temp, Date_S, Time_S";
//       //                          Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status_Old, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_Factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, PAM_Gen0, PAM_Gen1, PAM_Gen2, PATP_Gen0, PATP_Gen1, PATP_Gen2, Total_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Month_Total, Month_Line_Ok, Month_Turbine_Ok, Month_Run, Month_Gen1, Trip_Total, Trip_Line_Ok, Trip_Turbine_Ok, Trip_Run, Trip_Gen1, Status, Ambient_Temp, Nacel_Temp, Gear_Temp, Gen1_Temp, Hydraulic_Temp, Control_Temp, Bearing, Date_S, Time_S

//       public string FieldType7 = "Message_ID,IMEI,DATE_F,TIME_F,Project_Version,ID_Number,RRPM,GRPM,Windspeed,Date,Time,Active_Power,Reactive_Power,L_N_Voltage_R,L_N_Voltage_Y,L_N_Voltage_B,L_L_Voltage_RY,L_L_Voltage_YB,L_L_Voltage_BR,Rphase_Current,Yphase_Current,Bphase_Current,	Power_factor,Frequency,Active_Total_Gen_Import,Active_Total_Gen_Export,Reactive_Total_Gen_Import,Reactive_Total_Gen_Export,Active_Gen1_Import,Active_Gen1_Export,Reactive_Gen1_Import,Reactive_Gen1_Export,Active_Gen2_Import,Active_Gen2_Export,Reactive_Gen2_Import,Reactive_Gen2_Export,G1_Connected_Counts,G2_Connected_Counts,Gen_Init_Date,Gen_Init_Time,Status,Control_Panel_Temp,Gear_Bearing1_Temp,Gear_Bearing2_Temp,Gear_Box_Oil_Temp,Gen_Winding1_Temp,Gen_Winding2_Temp,Gen_DE_Bearing_Temp,Gen_DE_NDE_Bearing_Temp,Nacelle_Temp,Main_Bearing_Temp,Transformer_Oil_Temp,Nacelle_Position,Cable_Twist,Tip_Pressure,Kwh_Positive,Kwh_Negative,Kvar_Positive,Kvar_Negative,Total_Hours,Operate_Hours,Grid_Failure_Hours,Stopped_Hours,Min3_Wind_Speed,Min3_Wind_Dir,Min3_Active_Power,Date_S, Time_S";
//       public string FieldType8 = "Message_ID,IMEI,DATE_F,TIME_F,Project_Version,ID_Number,RRPM,GRPM,Windspeed,Date,Time,Active_Power,Reactive_Power,L_N_Voltage_R,L_N_Voltage_Y,L_N_Voltage_B,L_L_Voltage_RY,L_L_Voltage_YB,L_L_Voltage_BR,Rphase_Current,Yphase_Current,Bphase_Current,Power_factor,Frequency,Active_Total_Gen_Import,Active_Total_Gen_Export,Reactive_Total_Gen_Import,Reactive_Total_Gen_Export,Active_Gen1_Import,Active_Gen2_Import,Active_Gen1_Export,Active_Gen2_Export,Reactive_Gen1_Import,Reactive_Gen2_Import,Reactive_Gen1_Export,Reactive_Gen2_Export,G1_Connected_Counts,G2_Connected_Counts,Gen_Init_Date,Gen_Init_Time,Status,Control_Panel_Temp,Gear_Bearing1_Temp,Gear_Bearing2_Temp,Gear_Box_Oil_Temp,Gen_Winding1_Temp,Gen_Winding2_Temp,Gen_DE_Bearing_Temp,Gen_DE_NDE_Bearing_Temp,Nacelle_Temp,Nacelle_Position,Cable_Twist,Kwh_Positive,Kwh_Negative,Kvar_Positive,Kvar_Negative,Total_Hours,Operate_Hours,Grid_Failure_Hours,Stopped_Hours,Min3_Wind_Speed,Min3_Wind_Dir,Min3_Active_Power,Date_S, Time_S";
//       //public string FieldType9 = "Message_ID, IMEI,DATE_F, TIME_F, Project_Version, Model_Name, PV_Instant_Power, AC_Output_Voltage, AC_Input_Voltage, Frequency, Daily_Generated_Units, Load_Level, Temperature, PV_Voltage, PV_Charging_Current, Battery_Present_Voltage, Battery_Charged_Level, Rated_Battery_Voltage, Rated_Output_Voltage, Date, Time, Serial";
//       public string FieldType10_old = "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, Gen0, Gen1, Gen2, Production_Total, Total_Hours, Line, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Gen2_Hours, Ambient, Gen_Winding1_Temp, Gear_Box_Oil_Temp, Gen_Winding2_Temp, Hydraulic_Oil_Temperature,Date_S, Time_S";
//       public string FieldType10 = "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Production_Total, Total_Hours, Line_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Gen2_Hours, Ambient_Temp, Gen1_Temp, Gear_Temp, Gen2_Temp, Hydraulic_Temp, Nacel_Temp, Control_Temp, Bearing_Temp, Date_S, Time_S";
//       //                           Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_Factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Production_Total, Total_Hours, Line_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Gen2_Hours, Ambient_Temp, Gen1_Temp, Gear_Temp, Gen2_Temp, Hydraulic_Temp, Nacel_Temp, Control_Temp, Bearing_Temp, Date_S, Time_S