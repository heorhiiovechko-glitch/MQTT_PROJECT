using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;

namespace Versatile.Common
{
    class Type2
    {
        string FieldType_M1 = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, WindSpeed, GRPM, RRPM, G1_Temp, G2_Temp, G3_Temp, G4_Temp, G5_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, PAT_Gen1, PAT_Gen2, Import_Kwh, Gen1_Hours, Gen2_Hours, Date, Time, Status, Date_S, Time_S";
        string FieldType_M2 = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, WindSpeed, GRPM, RRPM, G1_Temp, G2_Temp, G3_Temp, G4_Temp, G5_Temp, G6_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, PAT_Gen1, PAT_Gen2, Import_Kwh, Gen1_Hours, Gen2_Hours, Date, Time, Status, Date_S, Time_S";
        // string ErrorData_FieldType = "IMEI, Date_F, Time_F, Status, Phone,Date,Time,Date_S, Time_S, Project_Version";
        string ErrorFieldType = "Message_ID,IMEI, Date_F, Time_F, Status, Date,Time,Date_S, Time_S, Project_Version";
        string StatusField = "IMEI, date_f, time_f, date_s, time_s,date,time, status,type";
        string CurrentField = "IMEI, date_f, time_f, date_s, time_s,date_m,time_m, status,windspeed,power,Gen1_Max,Gen2_Max,Gen1_Hours_Max,Gen2_Hours_Max,devicedata";
        string E_StatusField = "IMEI, date_f, time_f, date_s, time_s, status, type";
        string E_CurrentField = "IMEI, date_f, time_f, date_s, time_s, status, devicedata";

        MySqlDatabase mysql = new MySqlDatabase();
        SqlDatabase sql = new SqlDatabase();
        string MySql_CustomerDB_Connection_String = string.Empty;
        public string Left(string str)
        {
            if (str == null)
                return str;
            // return str.Trim().Substring(0, Math.Min(Math.Max(0, 20), str.Length));
            return str.Trim();
        }
        public string CheckInsert(string IMEI, string RemoteIP)
        {
            string PreCurrentData = string.Empty;
            string PreCurrentQuery = string.Empty;

            PreCurrentQuery = "Select " + StatusField + " From current_data where IMEI = '" + IMEI + "'  order by createdon desc limit 1";
            try
            {
                DataTable st = mysql.MySql_GetDataTAble(PreCurrentQuery, RemoteIP, IMEI, common.MySql_MasterDB_Connection_String);
                if (st == null || st.Rows.Count < 1)
                {
                    //  ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, IMEI + " Device is not registered", "ER", "COMMON");
                    PreCurrentData = null;

                    //   return;
                }
                else
                {

                    PreCurrentData = st.Rows[0]["status"].ToString().Trim();
                }
                //  ActionLog_db.Log(RemoteIP, EventLog_db.LoadInDatabase, IMEI + PreCurrentData, "ER", "STATUS");
            }
            catch (Exception ec)
            {
                ActionLog_db.Log(common.LocalIPAddress(), EventLog_db.DeviceData, IMEI + "\t : Failed to Execute CheckInsert: Message - " + ec.Message + " ; ", "ER", "Type2_Excpetion");
                PreCurrentData = "";
            }
            return PreCurrentData;

        }

        public string PreStatusRead(string IMEI, string RemoteIP)
        {
            string PreStatusData = string.Empty;
            string PreStatusQuery = string.Empty;

            PreStatusQuery = "Select " + StatusField + " From current_status where IMEI = '" + IMEI + "'  order by createdon desc limit 1";
            try
            {
                DataTable st = mysql.MySql_GetDataTAble(PreStatusQuery, RemoteIP, IMEI, MySql_CustomerDB_Connection_String);
                if (st == null || st.Rows.Count < 1)
                {
                    //  ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, IMEI + " Device is not registered", "ER", "COMMON");
                    PreStatusData = null;

                    //   return;
                }
                else
                {

                    PreStatusData = st.Rows[0]["status"].ToString().Trim();
                }
               // ActionLog_db.Log(RemoteIP, EventLog_db.LoadInDatabase, IMEI + PreStatusData, "ER", "STATUS");
            }
            catch (Exception ec)
            {
                ActionLog_db.Log(common.LocalIPAddress(), EventLog_db.DeviceData, IMEI + "\t : Failed to Execute PreStatusRead: Message - " + ec.Message + " ; ", "ER", "Type2_Excpetion");
                PreStatusData = "";
            }
            return PreStatusData;

        }
        public void DataType(string[] DeviceData, bool IsError, string Remote_IpAddress, string Ddata)
        {
            string queryVal = "'";
            string Query = string.Empty;

            string StatusQueryValue = "'";
            string StatusQuery = string.Empty;
            string PreStatus = string.Empty;
            bool IsChangedStatus = false;
            string CurrentValue = "'";
            string CurrentQuery = string.Empty;
            string Cstatus = string.Empty;

            int packetLength = DeviceData.Length;
            int IsValidPacket = 0;
            int ErrorPacket = 0;
            string IMEI = string.Empty;
            IMEI = DeviceData[1].Trim();

            Query = "Select " + common.Device_Field + " From device_register where IMEI = '" + IMEI + "'";

            DataTable dt = mysql.MySql_GetDataTAble(Query, Remote_IpAddress, IMEI, common.MySql_MasterDB_Connection_String);

            if (dt == null || dt.Rows.Count < 1)
            {
                // ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, IMEI + " Device is not registered", "ER", "COMMON");
                return;
            }

            DataRow dr = dt.Rows[0];

            int Devicetype = Convert.ToInt32(dr["Format_Type"].ToString().Trim());
            string UID = dr["UID"].ToString().Trim();
            string DatabaseName = dr["db_name"].ToString().Trim();
            string MachineName = dr["Device_Name"].ToString().Trim();
            int formatType = Convert.ToInt32(dr["Format_Type"].ToString().Trim());
           // string Account_ID = dr["Account_ID"].ToString().Trim();
            //string Parent_ID = dr["Parent_ID"].ToString().Trim();
            string HTSC_No = dr["HTSC_No"].ToString().Trim();
            //string Device_Order = dr["Device_Order"].ToString().Trim();
            string Site_Location = dr["Site_Location"].ToString().Trim();
            string Region = dr["Region"].ToString().Trim();

            //string D_Register =  Account_ID + "','" + Parent_ID + "','" + MachineName + "','" + Device_Order + "','" + HTSC_No + "','" + Site_Location + "','" + Region + "','";
            //string U_Reg = "Account_ID='" + Account_ID + "',Parent_ID='" + Parent_ID + "',Device_Name='" + MachineName + "',Device_Order='" + Device_Order + "',HTSC_No='" + HTSC_No + "',Site_Location='" + Site_Location + "',Region='" + Region + "'";
            int smsenable = Convert.ToInt16(dr["SF_No"].ToString().Trim());
            string[] mobile = new string[7];
            /*  if ((dr["Phone_No_1"].ToString() != "") && (dr["Phone_No_1"].ToString() != null))
                  mobile[0] = "+91" + dr["Phone_No_1"].ToString().Trim();
              if ((dr["Phone_No_2"].ToString() != "") && (dr["Phone_No_2"].ToString() != null))
                  mobile[1] = "+91" + dr["Phone_No_2"].ToString().Trim();
              if ((dr["Phone_No_3"].ToString() != "") && (dr["Phone_No_3"].ToString() != null))
                  mobile[2] = "+91" + dr["Phone_No_3"].ToString().Trim();
              if ((dr["Phone_No_4"].ToString() != "") && (dr["Phone_No_4"].ToString() != null))
                  mobile[3] = "+91" + dr["Phone_No_4"].ToString().Trim();
              if ((dr["Phone_No_5"].ToString() != "") && (dr["Phone_No_5"].ToString() != null))
                  mobile[4] = "+91" + dr["Phone_No_5"].ToString().Trim();
              if ((dr["Phone_No_6"].ToString() != "") && (dr["Phone_No_6"].ToString() != null))
                  mobile[5] = "+91" + dr["Phone_No_6"].ToString().Trim();
              if ((dr["Phone_No_7"].ToString() != "") && (dr["Phone_No_7"].ToString() != null))
                  mobile[6] = "+91" + dr["Phone_No_7"].ToString().Trim();*/

            if ((dr["Phone_No_1"].ToString() != "") && (dr["Phone_No_1"].ToString() != null))
                mobile[0] = dr["Phone_No_1"].ToString().Trim();
            if ((dr["Phone_No_2"].ToString() != "") && (dr["Phone_No_2"].ToString() != null))
                mobile[1] = dr["Phone_No_2"].ToString().Trim();
            if ((dr["Phone_No_3"].ToString() != "") && (dr["Phone_No_3"].ToString() != null))
                mobile[2] = dr["Phone_No_3"].ToString().Trim();
            if ((dr["Phone_No_4"].ToString() != "") && (dr["Phone_No_4"].ToString() != null))
                mobile[3] = dr["Phone_No_4"].ToString().Trim();
            if ((dr["Phone_No_5"].ToString() != "") && (dr["Phone_No_5"].ToString() != null))
                mobile[4] = dr["Phone_No_5"].ToString().Trim();
            if ((dr["Phone_No_6"].ToString() != "") && (dr["Phone_No_6"].ToString() != null))
                mobile[5] = dr["Phone_No_6"].ToString().Trim();
            if ((dr["Phone_No_7"].ToString() != "") && (dr["Phone_No_7"].ToString() != null))
                mobile[6] = dr["Phone_No_7"].ToString().Trim();



            Query = string.Empty;
            // MySql_CustomerDB_Connection_String = "SERVER=localhost;DATABASE=" + DatabaseName + ";username=" + common.username + ";password=" + common.password + ";";
            MySql_CustomerDB_Connection_String = "SERVER=" + common.sqlserver + ";DATABASE=" + DatabaseName + ";PORT=" + common.sqlport + ";username=" + common.username + ";password=" + common.password + ";";
           // ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, MySql_CustomerDB_Connection_String, "ER", "COMMON");
           
            // Removed for Date_F Converson - Praba & Vani
           /* if (DeviceData[2].IndexOf('.') != -1)
            {
                DeviceData[2] = DeviceData[2].Trim().Split('.')[2] + "-" + DeviceData[2].Trim().Split('.')[1] + "-" + DeviceData[2].Trim().Split('.')[0];
            }
            else
            {
                string datestr = DeviceData[2].Trim();
                if (DeviceData[2] != "")
                {
                    DeviceData[2] = datestr.Substring(0, 4) + "-" + datestr.Substring(4, 2) + "-" + datestr.Substring(6, 2);
                    DeviceData[3] = datestr.Substring(8, 2) + ":" + datestr.Substring(10, 2) + ":" + datestr.Substring(12, 2);
                }
            }*/


            PreStatus = PreStatusRead(IMEI, Remote_IpAddress);
            try
            {

                if (IsError == false && DeviceData[5].Contains("00001"))
                {
                    //datetime convert
                    // Removed for Date_M Converson - Praba & Vani
                    /* if (packetLength == 30)
                     {
                         if (DeviceData[27].IndexOf('/') != -1)
                         {
                             DeviceData[27] = "20" + DeviceData[27].Trim().Split('/')[0] + "-" + DeviceData[27].Trim().Split('/')[1] + "-" + DeviceData[27].Trim().Split('/')[2];
                         }
                         else
                         {
                             if (DeviceData[27] != "")
                             {
                                 //DeviceData[27] = Convert.ToDateTime(DeviceData[27].Trim()).ToString("yyyy-MM-dd");
                             }
                         }
                     }//datetime convert
                     if (packetLength == 31)
                     {
                         if (DeviceData[28].IndexOf('/') != -1)
                         {
                             DeviceData[28] = "20" + DeviceData[28].Trim().Split('/')[0] + "-" + DeviceData[28].Trim().Split('/')[1] + "-" + DeviceData[28].Trim().Split('/')[2];
                         }
                         else
                         {
                             if (DeviceData[28] != "")
                             {
                                 //DeviceData[28] = Convert.ToDateTime(DeviceData[28].Trim()).ToString("yyyy-MM-dd");
                             }
                         }
                     }*/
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
                    //ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, IMEI+"s1", "ER", "STATUS");
                    if (packetLength == 30)
                    {
                        Query = "insert into device_data_f2( " + FieldType_M1 + ") VALUES (" + queryVal + ",curdate(),curtime()" + ")";
                        if (DeviceData[29].Trim().ToString() != "")
                        {
                           /* if (CheckInsert(IMEI, Remote_IpAddress) == null)
                            {
                                CurrentValue = CurrentValue+D_Register + DeviceData[1].Trim().ToString() + "','" + DeviceData[2].Trim().ToString() + "','" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),'" + DeviceData[27].Trim().ToString() + "','" + DeviceData[28].Trim().ToString() + "','" + DeviceData[29].Trim().ToString() + "','2','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[6].Trim().ToString() + "','" + DeviceData[22].Trim().ToString() + "','" + DeviceData[23].Trim().ToString() + "','" + DeviceData[25].Trim().ToString() + "','" + DeviceData[26].Trim().ToString() + "','" + Ddata.ToString() + "'";
                                CurrentQuery = "insert into current_data(" + CurrentField + ") VALUES (" + CurrentValue + ")";
                            }
                            else*/
                                CurrentQuery = "update device_register set date_f='" + DeviceData[2].Trim().ToString() + "',time_f='" + DeviceData[3].Trim().ToString() + "',date_s=curdate(),time_s=curtime(),date_m='" + DeviceData[27].Trim().ToString() + "',time_m='" + DeviceData[28].Trim().ToString() + "',status='" + DeviceData[29].Trim().ToString() + "',windspeed='" + DeviceData[7].Trim().ToString() + "',power='" + DeviceData[6].Trim().ToString() + "',Gen1_Max='" + DeviceData[22].Trim().ToString() + "',Gen2_Max='" + DeviceData[23].Trim().ToString() + "',Gen1_Hours_Max='" + DeviceData[25].Trim().ToString() + "',Gen2_Hours_Max='" + DeviceData[26].Trim().ToString() + "',devicedata='" + Ddata.ToString() + "' where UID='" + UID.Trim().ToString() + "'";
                            //  if ((PreStatus == null) || (PreStatus == "") || (string.Compare(PreStatus.Trim().ToString(), Left(DeviceData[29].Trim().ToString())) != 0))
                            if ((PreStatus == null) || (PreStatus == "") || (DeviceData[29].Trim().ToString().Contains(PreStatus.Trim().ToString()) == false))
                            {

                                StatusQueryValue = StatusQueryValue + DeviceData[1].Trim().ToString() + "','" + DeviceData[2].Trim().ToString() + "','" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),'" + DeviceData[27].Trim().ToString() + "','" + DeviceData[28].Trim().ToString() + "','" + Left(DeviceData[29].ToString()) + "','2'";
                                StatusQuery = "insert into current_status(" + StatusField + ") VALUES (" + StatusQueryValue + ")";
                                IsChangedStatus = true;
                                Cstatus = Left(DeviceData[29].ToString());
                            }
                        }
                    }
                    else
                    {
                        Query = "insert into device_data_f2( " + FieldType_M2 + ") VALUES (" + queryVal + ",curdate(),curtime()" + ")";
                        if (DeviceData[30].Trim().ToString() != "")
                        {
                            /*if (CheckInsert(IMEI, Remote_IpAddress) == null)
                            {
                                CurrentValue = CurrentValue+D_Register + DeviceData[1].Trim().ToString() + "','" + DeviceData[2].Trim().ToString() + "','" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),'" + DeviceData[28].Trim().ToString() + "','" + DeviceData[29].Trim().ToString() + "','" + DeviceData[30].Trim().ToString() + "','2','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[6].Trim().ToString() + "','" + DeviceData[23].Trim().ToString() + "','" + DeviceData[24].Trim().ToString() + "','" + DeviceData[26].Trim().ToString() + "','" + DeviceData[27].Trim().ToString() + "','" + Ddata.ToString() + "'";
                                CurrentQuery = "insert into current_data(" + CurrentField + ") VALUES (" + CurrentValue + ")";
                            }
                            else*/
                                CurrentQuery = "update device_register set date_f='" + DeviceData[2].Trim().ToString() + "',time_f='" + DeviceData[3].Trim().ToString() + "',date_s=curdate(),time_s=curtime(),date_m='" + DeviceData[28].Trim().ToString() + "',time_m='" + DeviceData[29].Trim().ToString() + "',status='" + DeviceData[30].Trim().ToString() + "',windspeed='" + DeviceData[7].Trim().ToString() + "',power='" + DeviceData[6].Trim().ToString() + "',Gen1_Max='" + DeviceData[23].Trim().ToString() + "',Gen2_Max='" + DeviceData[24].Trim().ToString() + "',Gen1_Hours_Max='" + DeviceData[26].Trim().ToString() + "',Gen2_Hours_Max='" + DeviceData[27].Trim().ToString() + "',devicedata='" + Ddata.ToString() + "' where UID='" + UID.Trim().ToString() + "'";
                            //if ((PreStatus == null) || (PreStatus == "") || (string.Compare(PreStatus.Trim().ToString(), Left(DeviceData[30].Trim().ToString())) != 0))
                            if ((PreStatus == null) || (PreStatus == "") || (DeviceData[30].Trim().ToString().Contains(PreStatus.Trim().ToString()) == false))
                            {
                                //  ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, IMEI + DeviceData[30].Trim().ToString()+"@", "ER", "STATUS");
                                StatusQueryValue = StatusQueryValue + DeviceData[1].Trim().ToString() + "','" + DeviceData[2].Trim().ToString() + "','" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),'" + DeviceData[28].Trim().ToString() + "','" + DeviceData[29].Trim().ToString() + "','" + Left(DeviceData[30].ToString()) + "','2'";
                                StatusQuery = "insert into current_status(" + StatusField + ") VALUES (" + StatusQueryValue + ")";
                                Cstatus = Left(DeviceData[30].ToString());
                                IsChangedStatus = true;
                            }
                        }
                    }
                    //ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, IMEI + "s1", "ER", "STATUS");
                    IsValidPacket = 1;

                }
                else if (IsError == true)
                {
                    if (DeviceData[5].Contains("00001"))
                    {

                        string currentStatus = string.Empty;

                        //  string[] Date = DeviceData[2].Trim().Split('.');
                        string ModDate = DeviceData[2].Trim(); //Date[2] + "-" + Date[1] + "-" + Date[0];

                        queryVal = "'" + DeviceData[0].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[1].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + ModDate.Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";

                        if (DeviceData.Length == 7 || DeviceData.Length == 8)
                        {
                            queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";
                            currentStatus = DeviceData[6].Trim().ToString();
                        }
                        //else if (DeviceData.Length == 9)
                        //{
                        //    queryVal = queryVal + "'" + DeviceData[8].Trim().ToString() + "',";
                        //    currentStatus = DeviceData[8].Trim().ToString();
                        //}

                        queryVal = queryVal + "'','',curdate(),curtime(),'ER1'"; // Phone 

                        //if (ConditionForVersion1(IMEI, Remote_IpAddress, currentStatus) == false)
                        //  return;

                        ErrorPacket = 1;
                        //Query = "insert into  error_data_f2 ( " + ErrorData_FieldType + ") VALUES (" + queryVal + ")";
                        Query = "insert into  device_data_f2 ( " + ErrorFieldType + ") VALUES (" + queryVal + ")";
                        if (DeviceData[6].Trim().ToString() != "")
                        {
                            /*if (CheckInsert(IMEI, Remote_IpAddress) == null)
                            {
                                CurrentValue = CurrentValue+D_Register + DeviceData[1].Trim().ToString() + "','" + DeviceData[2].Trim().ToString() + "','" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),'" + DeviceData[6].Trim().ToString() + "','2','" + Ddata.ToString() + "'";
                                CurrentQuery = "insert into current_data(" + E_CurrentField + ") VALUES (" + CurrentValue + ")";
                            }
                            else*/
                                CurrentQuery = "update device_register set date_f='" + DeviceData[2].Trim().ToString() + "',time_f='" + DeviceData[3].Trim().ToString() + "',date_s=curdate(),time_s=curtime(),status='" + DeviceData[6].Trim().ToString() + "',devicedata='" + Ddata.ToString() + "' where UID='" + UID.Trim().ToString() + "'";

                            //if ((PreStatus == null) || (PreStatus == "") || (string.Compare(PreStatus.Trim().ToString(), Left(DeviceData[6].Trim().ToString())) != 0))
                            if ((PreStatus == null) || (PreStatus == "") || (DeviceData[6].Trim().ToString().Contains(PreStatus.Trim().ToString()) == false))
                            {
                                StatusQueryValue = StatusQueryValue + DeviceData[1].Trim().ToString() + "','" + DeviceData[2].Trim().ToString() + "','" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),'" + Left(DeviceData[6].ToString()) + "','2'";
                                StatusQuery = "insert into current_status(" + E_StatusField + ") VALUES (" + StatusQueryValue + ")";
                                Cstatus = Left(DeviceData[6].ToString());
                                IsChangedStatus = true;
                            }
                        }
                    }
                    else if (DeviceData[5].Contains("00002"))
                    {
                        //string[] Date = DeviceData[2].Trim().Split('.');
                        string ModDate = DeviceData[2].Trim(); //Date[2] + "-" + Date[1] + "-" + Date[0];

                        queryVal = "'" + DeviceData[0].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[1].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + ModDate.Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                        if (DeviceData.Length == 9)
                            //  queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "',";  // Phone 
                            queryVal = queryVal + "'" + DeviceData[8].Trim().ToString() + "',";  // Phone 
                        else
                            queryVal = queryVal + "'','',"; // Phone 

                        queryVal = queryVal + "curdate(),curtime(),'ER2'"; // Phone 

                        ErrorPacket = 1;
                        //Query = "insert into  error_data_f2 ( " + ErrorData_FieldType + ") VALUES (" + queryVal + ")";
                        Query = "insert into  device_data_f2 ( " + ErrorFieldType + ") VALUES (" + queryVal + ")";
                        if (DeviceData[6].Trim().ToString() != "")
                        {
                            /*if (CheckInsert(IMEI, Remote_IpAddress) == null)
                            {
                                CurrentValue = CurrentValue+D_Register + DeviceData[1].Trim().ToString() + "','" + DeviceData[2].Trim().ToString() + "','" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),'" + DeviceData[6].Trim().ToString() + "','2','" + Ddata.ToString() + "'";
                                CurrentQuery = "insert into current_data(" + E_CurrentField + ") VALUES (" + CurrentValue + ")";
                            }
                            else*/
                                CurrentQuery = "update device_register set date_f='" + DeviceData[2].Trim().ToString() + "',time_f='" + DeviceData[3].Trim().ToString() + "',date_s=curdate(),time_s=curtime(),status='" + DeviceData[6].Trim().ToString() + "',devicedata='" + Ddata.ToString() + "' where UID='" + UID.Trim().ToString() + "'";

                            //if ((PreStatus == null) || (PreStatus == "") || (string.Compare(PreStatus.Trim().ToString(), Left(DeviceData[6].Trim().ToString())) != 0))
                            if ((PreStatus == null) || (PreStatus == "") || (DeviceData[6].Trim().ToString().Contains(PreStatus.Trim().ToString()) == false))
                            {
                                StatusQueryValue = StatusQueryValue + DeviceData[1].Trim().ToString() + "','" + DeviceData[2].Trim().ToString() + "','" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),'" + Left(DeviceData[6].ToString()) + "','2'";
                                StatusQuery = "insert into current_status(" + E_StatusField + ") VALUES (" + StatusQueryValue + ")";
                                Cstatus = Left(DeviceData[6].ToString());
                                IsChangedStatus = true;
                            }
                        }
                    }
                    else if (DeviceData[5].Contains("00003"))
                    {
                        //string[] Date = DeviceData[2].Trim().Split('.');
                        string ModDate = DeviceData[2].Trim(); //Date[2] + "-" + Date[1] + "-" + Date[0];

                        queryVal = "'" + DeviceData[0].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[1].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + ModDate.Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                        if (DeviceData.Length == 8)
                            // queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "','" + DeviceData[6].Trim().ToString() + "','',";
                            queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "','',";
                        else
                            queryVal = queryVal + "'','',"; // Phone

                        queryVal = queryVal + "curdate(),curtime(),'ER3'"; // Phone 
                        //Query = "insert into  error_data_f2 ( " + ErrorData_FieldType + ") VALUES (" + queryVal + ")";
                        Query = "insert into  device_data_f2 ( " + ErrorFieldType + ") VALUES (" + queryVal + ")";
                        if (DeviceData[6].Trim().ToString() != "")
                        {
                            /*if (CheckInsert(IMEI, Remote_IpAddress) == null)
                            {
                                CurrentValue = CurrentValue+D_Register + DeviceData[1].Trim().ToString() + "','" + DeviceData[2].Trim().ToString() + "','" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),'" + DeviceData[6].Trim().ToString() + "','2','" + Ddata.ToString() + "'";
                                CurrentQuery = "insert into current_data(" + E_CurrentField + ") VALUES (" + CurrentValue + ")";
                            }
                            else*/
                                CurrentQuery = "update device_register set date_f='" + DeviceData[2].Trim().ToString() + "',time_f='" + DeviceData[3].Trim().ToString() + "',date_s=curdate(),time_s=curtime(),status='" + DeviceData[6].Trim().ToString() + "',devicedata='" + Ddata.ToString() + "' where UID='" + UID.Trim().ToString() + "'";

                            //if ((PreStatus == null) || (PreStatus == "") || (string.Compare(PreStatus.Trim().ToString(), DeviceData[6].Trim().ToString()) != 0))
                            if ((PreStatus == null) || (PreStatus == "") || (DeviceData[6].Trim().ToString().Contains(PreStatus.Trim().ToString()) == false))
                            {
                                StatusQueryValue = StatusQueryValue + DeviceData[1].Trim().ToString() + "','" + DeviceData[2].Trim().ToString() + "','" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),'" + Left(DeviceData[6].ToString()) + "','2'";
                                StatusQuery = "insert into current_status(" + E_StatusField + ") VALUES (" + StatusQueryValue + ")";
                                Cstatus = Left(DeviceData[6].ToString());
                                IsChangedStatus = true;
                            }
                        }
                        ErrorPacket = 1;
                    }
                    else
                    {
                        ErrorLog_db.Log("Empty", "GequerryforerrorPackets: IsError =  " + IsError.ToString() + "; Version = " + DeviceData[5].Trim().ToString() + " ; Count = " + DeviceData.Count());
                    }

                    // ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "OK", "COMMON_ER");

                }
                if (IsChangedStatus == true)
                {
                    if (smsenable == 1)
                    {
                        SMSbyAPI sms = new SMSbyAPI();
                        for (int scount = 0; scount < 7; scount++)
                        {
                            if ((mobile[scount] != "") && (mobile[scount] != null))
                            {
                                /* if ((PreStatus == null) || (PreStatus == ""))
                                     sms.SendSMS(IMEI, MachineName, "***Alert***\n\r" + DeviceData[2] + " " + DeviceData[3] + "\n\rDevice : " + MachineName + "\n\n\rStatus Changed: " + Cstatus, mobile[scount]);
                                 else
                                     sms.SendSMS(IMEI, MachineName, "***Alert***\n\r" + DeviceData[2] + " " + DeviceData[3] + "\n\rDevice : " + MachineName + "\n\n\rStatus Changed from " + PreStatus + " to " + Cstatus, mobile[scount]);*/
                                if ((PreStatus == null) || (PreStatus == ""))
                                    sms.SendSMS(IMEI, MachineName, DeviceData, PreStatus, Cstatus, mobile[scount], 0);
                                else
                                    sms.SendSMS(IMEI, MachineName, DeviceData, PreStatus, Cstatus, mobile[scount], 1);
                            }
                        }
                    }
                    else
                    {
                        SMSbyAPI sms = new SMSbyAPI();
                        for (int scount = 0; scount < 7; scount++)
                        {
                            if ((mobile[scount] != "") && (mobile[scount] != null))
                            {
                               //@@ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.SMS, mobile[scount], IMEI + " " + MachineName + " Changed from" + PreStatus + " to " + Cstatus, "SMSLOG_OFF_" + IMEI);

                            }
                        }
                    }
                    if (mysql.MySql_insertData(StatusQuery, MySql_CustomerDB_Connection_String) == false)
                    {

                    }
                }
                if (mysql.MySql_insertData(CurrentQuery, common.MySql_MasterDB_Connection_String) == false)
                {

                }
                if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                {
                    //  ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "ER", "COMMON");
                }
                else
                {
                    // ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "OK", "COMMON_OK");
                    updateIpTable(IMEI, Remote_IpAddress, true, IsValidPacket, ErrorPacket);
                }
            }
            catch (Exception ec)
            {
                ActionLog_db.Log(common.LocalIPAddress(), EventLog_db.DeviceData, IMEI + "\t : Failed to Execute DataType: Message - " + ec.Message + " ; ", "ER", "Type2_Excpetion");
                ErrorLog_db.Log_Exception(ec, "Type2 Error");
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
                        mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                        //  if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                        //    ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());

                    }
                    else if (IP_Address != Remote_IpAddress)
                    {
                        queryVal = "IP_Address = " + "'" + Remote_IpAddress + "'," + "Date_Stamp_IP = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'," + "Date_Stamp_Data = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'";
                        Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + IMEI + "'";
                        mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                        //if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                        //  ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                    }
                    else if (Newdatarival == true)
                    {
                        queryVal = "Date_Stamp_Data = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'";
                        Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + IMEI + "'";
                        mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                        //if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                        //  ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                    }
                }
                else if (IP_Address != "-1" && IsValidPacket != 2)
                {
                    if (IP_Address == string.Empty || IP_Address == null)
                    {
                        queryVal = "'" + IMEI + "','" + Remote_IpAddress + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + IsValidPacket.ToString() + "','" + ErrorPacket.ToString() + "'";
                        Query = "insert into ip_table( " + Field + ") VALUES (" + queryVal + ")";
                        mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                        //if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                        //  ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());

                    }
                    else if (IP_Address != Remote_IpAddress)
                    {
                        queryVal = "IP_Address = " + "'" + Remote_IpAddress + "'," + "Date_Stamp_IP = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'," + "Date_Stamp_Data = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'," + "Valid_Pkt = '" + IsValidPacket.ToString() + "'," + "Error_Pkt = '" + ErrorPacket + "'";
                        Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + IMEI + "'";
                        mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                        //if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                        //  ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                    }
                    else if (Newdatarival == true)
                    {
                        queryVal = "Date_Stamp_Data = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "'," + "Valid_Pkt = '" + IsValidPacket.ToString() + "'," + "Error_Pkt = '" + ErrorPacket + "'";
                        Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + IMEI + "'";
                        mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                        //if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                        //  ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                    }
                }

            }
            catch (Exception ec)
            {
                ActionLog_db.Log(common.LocalIPAddress(), EventLog_db.DeviceData, IMEI + "\t : Failed to Execute updateIpTable: Message - " + ec.Message + " ; ", "ER", "Type2_Excpetion");
                // ErrorLog_db.Log_Exception(ec, "updateIpTable(string IMEI, string Remote_IpAddress)");
                return;
            }
        }

        private bool ConditionForVersion1(string IMEI, string Remote_IpAddress, string currentstatus)
        {

            //DataTable LastValidData = mysql.MySql_GetDataTAble("Select Date_S,Time_S From device_data_f2 where IMEI = '" + IMEI + "' and Date_S is NOT Null", Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);

            //DataTable LastErrorData = mysql.MySql_GetDataTAble("Select Date_S,Time_S From error_data_f2 where IMEI = '" + IMEI + "' and Date_S is NOT Null", Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);


            string Query = "Select * From error_data_f2 where IMEI = '" + IMEI + "' and Status is NOT Null order by Record_Index desc limit 1 ";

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
                        //   ActionLog_db.Log("000.000.000.000", EventLog_db.SelectFromDatabase, "Valid_Pkt = " + drIptable["Valid_Pkt"].ToString().Trim() + "; Error_Pkt =" + drIptable["Error_Pkt"].ToString().Trim(), "OK", "COMMON");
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
