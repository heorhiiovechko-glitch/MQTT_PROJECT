using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;

namespace Versatile.Common
{
    class Type11
    {
        string FieldType = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, tag_grpm, tag_rrpm, tag_windspd, tag_pitch, tag_react, tag_date, tag_time, tag_power, tag_status, tag_warning, tag_prod_kwh, tag_cons_kwh, tag_prod_kvarh, tag_cons_kvarh, tag_yaw_dir, tag_yaw_angle, tag_r_vol, tag_y_vol, tag_b_vol, tag_r_curr, tag_y_curr, tag_b_curr, tag_freq, tag_pow_factor, tag_small_g_kwh, tag_big_g_kwh, tag_pow_10_mins, tag_wind_10_mins, tag_gw_temp, tag_gv_temp, tag_gu_temp, tag_thy_temp, tag_amb_temp, tag_gearbox_temp, tag_nacl_temp, tag_gearbox_hss_temp, tag_cap_pnl_temp, tag_small_gw_temp, tag_small_gv_temp, tag_small_gu_temp, tag_hub_bear_temp, tag_fluid_couple_temp, tag_gen_de_bear_temp, tag_gen_nde_bear_temp, tag_hss_otr_temp, tag_intrnl_temp, tag_gad_kwh, tag_gam_kwh, tag_gay_kwh, tag_total_hrs, tag_access_hrs, tag_work_hrs, tag_wtg_ok_hrs, tag_grid_ok_hrs, tag_mac_tdy_avblty, tag_mac_mth_avblty, tag_mac_yr_avblty, tag_grid_tdy_avblty, tag_grid_mth_avblty, tag_grid_yr_avblty, tag_capcty_tdy_avblty, tag_capcty_mth_avblty, tag_capcty_yr_avblty, Log_Val, Acc_Val, Dummy1, Dummy2, Dummy3, Dummy4, Dummy5, Dummy6, Dummy7, Dummy8, Dummy9, Dummy10, Dummy11, Dummy12, Dummy13, Dummy14, Dummy15, Dummy16, Date_S, Time_S";
        // string ErrorData_FieldType = "IMEI, Date_F, Time_F, Status, Phone,Date,Time,Date_S, Time_S, Project_Version";
        string ErrorFieldType = "Message_ID,IMEI, Date_F, Time_F, Status, Date,Time,Date_S, Time_S, Project_Version";
        string StatusField = "IMEI, date_f, time_f, date_s, time_s,date,time, status,type";
        // string CurrentField = "IMEI, date_f, time_f, date_s, time_s,date_m,time_m, status,windspeed,power,Gen1_Max,Gen2_Max,Gen1_Hours_Max,Gen2_Hours_Max,devicedata";
        string E_StatusField = "IMEI, date_f, time_f, date_s, time_s, status, type";
        // string E_CurrentField = "IMEI, date_f, time_f, date_s, time_s, status, devicedata";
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
            catch (Exception ex)
            {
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
            catch (Exception ex)
            {
                PreStatusData = "";
            }
            return PreStatusData;

        }
        public void DataType(string[] DeviceData, bool IsError, string Remote_IpAddress, string Ddata)
        {
            string StatusQueryValue = "'";
            string StatusQuery = string.Empty;
            string PreStatus = string.Empty;
            bool IsChangedStatus = false;
            string CurrentValue = "'";
            string CurrentQuery = string.Empty;
            string Cstatus = string.Empty;

            string queryVal = "'";
            string Query = string.Empty;
            int packetLength = DeviceData.Length;
            int IsValidPacket = 0;
            int ErrorPacket = 0;
            string IMEI = string.Empty;
            IMEI = DeviceData[1].Trim();
            Query = "Select " + common.Device_Field + " From device_register where IMEI = '" + IMEI + "'";

            DataTable dt = mysql.MySql_GetDataTAble(Query, Remote_IpAddress, IMEI, common.MySql_MasterDB_Connection_String);
            Query = string.Empty;
            if (dt == null || dt.Rows.Count < 1)
            {
                //  ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, IMEI + " Device is not registered", "ER", "COMMON");
                ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "ER", "COMMON");
                return;
            }

            DataRow dr = dt.Rows[0];

            int Devicetype = Convert.ToInt32(dr["Format_Type"].ToString().Trim());
            string UID = dr["UID"].ToString().Trim();
            string DatabaseName = dr["db_name"].ToString().Trim();
            string MachineName = dr["Device_Name"].ToString().Trim();
            int formatType = Convert.ToInt32(dr["Format_Type"].ToString().Trim());
            //string Account_ID = dr["Account_ID"].ToString().Trim();
            //string Parent_ID = dr["Parent_ID"].ToString().Trim();
            string HTSC_No = dr["HTSC_No"].ToString().Trim();
            //string Device_Order = dr["Device_Order"].ToString().Trim();
            string Site_Location = dr["Site_Location"].ToString().Trim();
            string Region = dr["Region"].ToString().Trim();

            //string D_Register =  Account_ID + "','" + Parent_ID + "','" + MachineName + "','" + Device_Order + "','" + HTSC_No + "','" + Site_Location + "','" + Region + "','";
            //string U_Reg = "Account_ID='" + Account_ID + "',Parent_ID='" + Parent_ID + "',Device_Name='" + MachineName + "',Device_Order='" + Device_Order + "',HTSC_No='" + HTSC_No + "',Site_Location='" + Site_Location + "',Region='" + Region + "'";
            int smsenable = 0; int.TryParse(dr["SF_No"].ToString().Trim(), out smsenable);
            string[] mobile = new string[7];
            /* if ((dr["Phone_No_1"].ToString() != "") && (dr["Phone_No_1"].ToString() != null))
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


            //MySql_CustomerDB_Connection_String = "SERVER=localhost;DATABASE=" + DatabaseName + ";username=" + common.username + ";password=" + common.password + ";";
            MySql_CustomerDB_Connection_String = "SERVER=" + common.sqlserver + ";DATABASE=" + DatabaseName + ";PORT=" + common.sqlport + ";username=" + common.username + ";password=" + common.password + ";";
            DeviceData[2] = DeviceData[2].Trim().Split('.')[2] + "-" + DeviceData[2].Trim().Split('.')[1] + "-" + DeviceData[2].Trim().Split('.')[0];
            PreStatus = PreStatusRead(IMEI, Remote_IpAddress);
            try
            {
                Query = "SELECT * FROM information_schema.tables WHERE table_schema = '" + DatabaseName + "' AND table_name = 'device_data_f11' limit 1";
                DataTable dtresult = mysql.MySql_GetDataTAble(StatusQuery, Remote_IpAddress, IMEI, MySql_CustomerDB_Connection_String);
                if (dtresult == null || dtresult.Rows.Count < 1)
                {
                    string CreateTable = "CREATE TABLE IF NOT EXISTS `device_data_f11` ( `Record_Index` int(11) unsigned NOT NULL AUTO_INCREMENT, `Message_ID` char(6) NOT NULL, `IMEI` bigint(15) NOT NULL, `Date_F` varchar(10) DEFAULT NULL, `Time_F` time NOT NULL, `Project_Version` char(3) NOT NULL, `ID_Number` char(6) NOT NULL, `tag_grpm` float(5, 1) unsigned NOT NULL, `tag_rrpm` float(3, 1) unsigned NOT NULL, `tag_windspd` float(3, 1) unsigned NOT NULL, `tag_status` varchar(50) NOT NULL, `tag_pitch` float(4, 1) NOT NULL, `tag_date` char(12) NOT NULL, `tag_time` char(8) NOT NULL, `tag_power` decimal(5, 2) NOT NULL, `tag_react` decimal(5, 2) NOT NULL, `tag_warning` varchar(50) NOT NULL, `tag_prod_kwh` varchar(100) NOT NULL, `tag_cons_kwh` varchar(100) NOT NULL, `tag_prod_kvarh` varchar(100) NOT NULL, `tag_cons_kvarh` varchar(100) NOT NULL, `tag_yaw_dir` varchar(100) NOT NULL, `tag_yaw_angle` varchar(100) NOT NULL, `tag_r_vol` decimal(5, 2) NOT NULL, `tag_y_vol` decimal(5, 2) NOT NULL, `tag_b_vol` decimal(5, 2) NOT NULL,`tag_r_curr` decimal(5, 2) NOT NULL,`tag_y_curr` decimal(5, 2) NOT NULL,`tag_b_curr` decimal(5, 2) NOT NULL,`tag_freq` float(4, 2) NOT NULL,`tag_pow_factor` float(4, 2) NOT NULL,`tag_small_g_kwh` varchar(100) NOT NULL,`tag_big_g_kwh` varchar(100) NOT NULL,`tag_pow_10_mins` varchar(100) NOT NULL,`tag_wind_10_mins` varchar(100) NOT NULL,`tag_gw_temp` decimal(5, 2) NOT NULL, `tag_gv_temp` decimal(5, 2) NOT NULL, `tag_gu_temp` decimal(5, 2) NOT NULL, `tag_thy_temp` decimal(5, 2) NOT NULL, `tag_amb_temp` decimal(5, 2) NOT NULL, `tag_gearbox_temp` decimal(5, 2) NOT NULL,`tag_nacl_temp` decimal(5, 2) NOT NULL,`tag_gearbox_hss_temp` varchar(100) NOT NULL,`tag_cap_pnl_temp` varchar(100) NOT NULL,`tag_small_gw_temp` varchar(100) NOT NULL,`tag_small_gv_temp` decimal(5, 2) NOT NULL,`tag_small_gu_temp` decimal(5, 2) NOT NULL,`tag_hub_bear_temp` decimal(5, 2) NOT NULL, `tag_fluid_couple_temp` decimal(5, 2) NOT NULL,`tag_gen_de_bear_temp` decimal(5, 2) NOT NULL,`tag_gen_nde_bear_temp` decimal(5, 2) NOT NULL,`tag_hss_otr_temp` decimal(5, 2) NOT NULL,`tag_intrnl_temp` decimal(5, 2) NOT NULL, `tag_gad_kwh` varchar(100) NOT NULL, `tag_gam_kwh` varchar(100) NOT NULL, `tag_gay_kwh` varchar(100) NOT NULL, `tag_total_hrs` varchar(100) NOT NULL, `tag_access_hrs` varchar(100) NOT NULL, `tag_work_hrs` varchar(100) NOT NULL, `tag_wtg_ok_hrs` varchar(100) NOT NULL, `tag_grid_ok_hrs` varchar(100) NOT NULL, `tag_mac_tdy_avblty` varchar(100) NOT NULL, `tag_mac_mth_avblty` varchar(100) NOT NULL, `tag_mac_yr_avblty` varchar(100) NOT NULL, `tag_grid_tdy_avblty` varchar(100) NOT NULL, `tag_grid_mth_avblty` varchar(100) NOT NULL, `tag_grid_yr_avblty` varchar(100) NOT NULL,`tag_capcty_tdy_avblty` varchar(100) NOT NULL, `tag_capcty_mth_avblty` varchar(100) NOT NULL, `tag_capcty_yr_avblty` varchar(100) NOT NULL, `Log_Val` decimal(5,2) NOT NULL, `Acc_Val` decimal(5,2) NOT NULL, `Dummy1` varchar(100) NOT NULL, `Dummy2` varchar(100) NOT NULL, `Dummy3` varchar(100) NOT NULL, `Dummy4` varchar(100) NOT NULL, `Dummy5` varchar(100) NOT NULL, `Dummy6` varchar(100) NOT NULL, `Dummy7` varchar(100) NOT NULL, `Dummy8` varchar(100) NOT NULL, `Dummy9` varchar(100) NOT NULL, `Dummy10` varchar(100) NOT NULL, `Dummy11` varchar(100) NOT NULL, `Dummy12` varchar(100) NOT NULL, `Dummy13` varchar(100) NOT NULL, `Dummy14` varchar(100) NOT NULL, `Dummy15` varchar(100) NOT NULL,`Dummy16` varchar(100) NOT NULL, `Date_S` date DEFAULT NULL, `Time_S` time DEFAULT NULL, PRIMARY KEY (`Record_Index`)) ENGINE=InnoDB DEFAULT CHARSET=utf8;";

                    if (mysql.MySql_insertData(CreateTable, MySql_CustomerDB_Connection_String) == false)
                          ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "ER", "COMMON");




                }


                Query = "SELECT * FROM information_schema.tables WHERE table_schema = '" + DatabaseName + "' AND table_name = 'device_data_f11' limit 1";
                dtresult = mysql.MySql_GetDataTAble(StatusQuery, Remote_IpAddress, IMEI, MySql_CustomerDB_Connection_String);
                if (dtresult == null || dtresult.Rows.Count < 1)
                {
                    string CreateTable = "CREATE TABLE IF NOT EXISTS `error_data_f11` (`Record_Index` int(11) unsigned NOT NULL AUTO_INCREMENT, `Status` varchar(100) NOT NULL, `IMEI` bigint(15) NOT NULL,`Date_F` varchar(10) DEFAULT NULL, `Time_F` time NOT NULL, `Phone` char(10) DEFAULT NULL, `Date_S` date NOT NULL, `Time_S` time NOT NULL, `Date` char(12) DEFAULT NULL, `Time` char(8) DEFAULT NULL, `Project_Version` tinyint(1) unsigned DEFAULT NULL, PRIMARY KEY(`Record_Index`)) ENGINE = InnoDB DEFAULT CHARSET = utf8; ";

                    if (mysql.MySql_insertData(CreateTable, MySql_CustomerDB_Connection_String) == false)
                        ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "ER", "COMMON");


                }




                if (IsError == false && DeviceData[5].Contains("00001"))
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

                    Query = "insert into device_data_f11( " + FieldType + ") VALUES (" + queryVal + ",curdate(),curtime()" + ")";
                    if (DeviceData[8].Trim().ToString() != "")
                    {
                        /*if (CheckInsert(IMEI, Remote_IpAddress) == null)
                        {
                            CurrentValue = CurrentValue+D_Register + DeviceData[1].Trim().ToString() + "','" + DeviceData[2].Trim().ToString() + "','" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),'" + DeviceData[9].Trim().ToString() + "','11','" + Ddata.ToString() + "'";
                            CurrentQuery = "insert into current_data(" + CurrentField + ") VALUES (" + CurrentValue + ")";
                        }
                        else*/

                        double maxhor = 0; double minhor = 0;
                        try
                        {
                            string strMaxHr = DeviceData[58].Trim().ToString().Replace("h", "");
                            maxhor = (Convert.ToDouble(strMaxHr));

                        }
                        catch(Exception Er) { maxhor = 0; };

                        try
                        {
                           string strminhor = mysql.MySql_GetSingleData("SELECT min(tag_wtg_ok_hrs) as minhrs FROM device_data_f11  Where IMEI = '"+IMEI+"' and Date_F = curdate() and tag_wtg_ok_hrs <> ''", Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);
                            strminhor = strminhor.Trim().ToString().Replace("h", "");
                            minhor = (Convert.ToDouble(strminhor));

                        }
                        catch { };

                        CurrentQuery = "update device_register set date_f=curdate(),time_f='" + DeviceData[3].Trim().ToString() + "',date_s=curdate(),time_s=curtime(),status='" + DeviceData[14].Trim().ToString() + "',devicedata='" + Ddata.ToString() + "', windspeed='" + DeviceData[8].Trim().ToString() + "',power='" + DeviceData[13].Trim().ToString() + "', Gen1_Max='" + DeviceData[52].Trim().ToString() + "', Gen1_Hours_Max='" + (maxhor-minhor) + "' where Device_Index='" + UID.Trim().ToString() + "'";
                        //if ((PreStatus == null) || (PreStatus == "") || (string.Compare(PreStatus.Trim().ToString(), Left(DeviceData[9].Trim().ToString())) != 0))
                        if ((PreStatus == null) || (PreStatus == "") || (DeviceData[14].Trim().ToString().Contains(PreStatus.Trim().ToString()) == false))
                        {
                            //string StatusField = "IMEI, date_f, time_f, date_s, time_s,date,time, status,type";
                            //    ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, IMEI + DeviceData[30].Trim().ToString() + "+", "ER", "STATUS");
                            StatusQueryValue = StatusQueryValue + DeviceData[1].Trim().ToString() + "',curdate(),'" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),curdate(),curtime(),'" + Left(DeviceData[14].ToString()) + "','11'";
                            StatusQuery = "insert into current_status(" + StatusField + ") VALUES (" + StatusQueryValue + ")";
                            Cstatus = Left(DeviceData[14].ToString());
                            IsChangedStatus = true;
                        }
                    }
                    IsValidPacket = 1;
                }
                else if (IsError == true)
                {
                    if (DeviceData[5].Contains("00001"))
                    {

                        string currentStatus = string.Empty;

                        string[] Date = DeviceData[2].Trim().Split('.');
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
                        Query = "insert into  device_data_f11 ( " + ErrorFieldType + ") VALUES (" + queryVal + ")";
                        if (DeviceData[6].Trim().ToString() != "")
                        {
                            /*if (CheckInsert(IMEI, Remote_IpAddress) == null)
                            {
                                CurrentValue = CurrentValue+D_Register + DeviceData[1].Trim().ToString() + "','" + DeviceData[2].Trim().ToString() + "','" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),'" + DeviceData[6].Trim().ToString() + "','11','" + Ddata.ToString() + "'";
                                CurrentQuery = "insert into current_data(" + E_CurrentField + ") VALUES (" + CurrentValue + ")";
                            }
                            else*/
                            CurrentQuery = "update device_register set date_f=curdate(),time_f='" + DeviceData[3].Trim().ToString() + "',date_s=curdate(),time_s=curtime(),status='" + DeviceData[14].Trim().ToString() + "',devicedata='" + Ddata.ToString() + "' where Device_Index='" + UID.Trim().ToString() + "'";
                            //if ((PreStatus == null) || (PreStatus == "") || (string.Compare(PreStatus.Trim().ToString(), Left(DeviceData[6].Trim().ToString())) != 0))
                            if ((PreStatus == null) || (PreStatus == "") || (DeviceData[6].Trim().ToString().Contains(PreStatus.Trim().ToString()) == false))
                            {
                                StatusQueryValue = StatusQueryValue + DeviceData[1].Trim().ToString() + "',curdate(),'" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),curdate(),curtime(),'" + Left(DeviceData[6].ToString()) + "','11'";
                                StatusQuery = "insert into current_status(" + E_StatusField + ") VALUES (" + StatusQueryValue + ")";
                                Cstatus = Left(DeviceData[14].ToString());
                                IsChangedStatus = true;
                            }
                        }
                    }
                    else if (DeviceData[5].Contains("00002"))
                    {
                        string[] Date = DeviceData[2].Trim().Split('.');
                        string ModDate = DeviceData[2].Trim(); //Date[2] + "-" + Date[1] + "-" + Date[0];

                        queryVal = "'" + DeviceData[0].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[1].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + ModDate.Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                        if (DeviceData.Length == 9)
                            queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "',";  // Phone 
                        else
                            queryVal = queryVal + "'','',"; // Phone 

                        queryVal = queryVal + "curdate(),curtime(),'ER2'"; // Phone 

                        ErrorPacket = 1;
                        Query = "insert into  device_data_f11 ( " + ErrorFieldType + ") VALUES (" + queryVal + ")";
                        if (DeviceData[6].Trim().ToString() != "")
                        {
                            /*if (CheckInsert(IMEI, Remote_IpAddress) == null)
                            {
                                CurrentValue = CurrentValue+D_Register + DeviceData[1].Trim().ToString() + "','" + DeviceData[2].Trim().ToString() + "','" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),'" + DeviceData[6].Trim().ToString() + "','11','" + Ddata.ToString() + "'";
                                CurrentQuery = "insert into current_data(" + E_CurrentField + ") VALUES (" + CurrentValue + ")";
                            }
                            else*/
                            CurrentQuery = "update device_register set date_f=curdate(),time_f='" + DeviceData[3].Trim().ToString() + "',date_s=curdate(),time_s=curtime(),status='" + DeviceData[14].Trim().ToString() + "',devicedata='" + Ddata.ToString() + "' where Device_Index='" + UID.Trim().ToString() + "'";
                            //if ((PreStatus == null) || (PreStatus == "") || (string.Compare(PreStatus.Trim().ToString(), Left(DeviceData[6].Trim().ToString())) != 0))
                            if ((PreStatus == null) || (PreStatus == "") || (DeviceData[6].Trim().ToString().Contains(PreStatus.Trim().ToString()) == false))
                            {
                                StatusQueryValue = StatusQueryValue + DeviceData[1].Trim().ToString() + "',curdate(),'" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),curdate(),curtime(),'" + Left(DeviceData[6].ToString()) + "','11'";
                                StatusQuery = "insert into current_status(" + E_StatusField + ") VALUES (" + StatusQueryValue + ")";
                                Cstatus = Left(DeviceData[14].ToString());
                                IsChangedStatus = true;
                            }
                        }
                    }
                    else if (DeviceData[5].Contains("00003"))
                    {
                        string[] Date = DeviceData[2].Trim().Split('.');
                        string ModDate = DeviceData[2].Trim(); //Date[2] + "-" + Date[1] + "-" + Date[0];

                        queryVal = "'" + DeviceData[0].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[1].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + ModDate.Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                        queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                        if (DeviceData.Length == 8)
                            queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "','',";
                        else
                            queryVal = queryVal + "'','',"; // Phone

                        queryVal = queryVal + "curdate(),curtime(),'ER3'"; // Phone 
                        Query = "insert into  device_data_f11 ( " + ErrorFieldType + ") VALUES (" + queryVal + ")";
                        if (DeviceData[6].Trim().ToString() != "")
                        {
                            /*if (CheckInsert(IMEI, Remote_IpAddress) == null)
                            {
                                CurrentValue = CurrentValue+D_Register + DeviceData[1].Trim().ToString() + "','" + DeviceData[2].Trim().ToString() + "','" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),'" + DeviceData[6].Trim().ToString() + "','11','" + Ddata.ToString() + "'";
                                CurrentQuery = "insert into current_data(" + E_CurrentField + ") VALUES (" + CurrentValue + ")";
                            }
                            else*/
                            CurrentQuery = "update device_register set date_f=curdate(),time_f='" + DeviceData[3].Trim().ToString() + "',date_s=curdate(),time_s=curtime(),status='" + DeviceData[14].Trim().ToString() + "',devicedata='" + Ddata.ToString() + "' where Device_Index='" + UID.Trim().ToString() + "'";
                            //if ((PreStatus == null) || (PreStatus == "") || (string.Compare(PreStatus.Trim().ToString(), Left(DeviceData[6].Trim().ToString())) != 0))
                            if ((PreStatus == null) || (PreStatus == "") || (DeviceData[6].Trim().ToString().Contains(PreStatus.Trim().ToString()) == false))
                            {
                                StatusQueryValue = StatusQueryValue + DeviceData[1].Trim().ToString() + "',curdate(),'" + DeviceData[3].Trim().ToString() + "',curdate(),curtime(),curdate(),curtime(),'" + Left(DeviceData[6].ToString()) + "','11'";
                                StatusQuery = "insert into current_status(" + E_StatusField + ") VALUES (" + StatusQueryValue + ")";
                                Cstatus = Left(DeviceData[14].ToString());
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
                                /*if ((PreStatus == null) || (PreStatus == ""))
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
                    if (StatusQuery == string.Empty && !string.IsNullOrEmpty(CurrentQuery))
                    {
                        string st = (PreStatus ?? string.Empty).Trim().Replace("'", "''");
                        StatusQuery = "insert into current_status(IMEI, date_f, time_f, date_s, time_s, date, time, status, type) VALUES ('" + IMEI + "',curdate(),curtime(),curdate(),curtime(),curdate(),curtime(),'" + st + "','11')";
                    }
                    if (mysql.MySql_insertData(StatusQuery, MySql_CustomerDB_Connection_String) == false)
                    {

                    }
                }
                if (mysql.MySql_insertData(CurrentQuery, common.MySql_MasterDB_Connection_String) == false)
                {
                    //ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "ER", "COMMON");
                }
                if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                {
                    // ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "ER", "COMMON");
                }
                else
                {
                    //ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, Query, "OK", "COMMON_OK");
                    updateIpTable(IMEI, Remote_IpAddress, true, IsValidPacket, ErrorPacket);
                }
            }
            catch (Exception ec)
            {
                ErrorLog_db.Log_Exception(ec, "Type11 Error");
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
                        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                        queryVal = "Date_Stamp_IP = '" + now + "', Date_Stamp_Data = '" + now + "'";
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
                        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                        queryVal = "Date_Stamp_IP = '" + now + "', Date_Stamp_Data = '" + now + "'," + "Valid_Pkt = '" + IsValidPacket.ToString() + "'," + "Error_Pkt = '" + ErrorPacket + "'";
                        Query = "Update ip_table set " + queryVal + " where IMEI =" + "'" + IMEI + "'";
                        mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String);
                        //if (mysql.MySql_insertData(Query, MySql_CustomerDB_Connection_String) == false)
                        //  ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query, "ER", "COMMON"); //spliVal[1].Trim().ToString());
                    }
                }

            }
            catch (Exception ec)
            {
                //  ErrorLog_db.Log_Exception(ec, "updateIpTable(string IMEI, string Remote_IpAddress)");
                return;
            }
        }
        private bool ConditionForVersion1(string IMEI, string Remote_IpAddress, string currentstatus)
        {

            //DataTable LastValidData = mysql.MySql_GetDataTAble("Select Date_S,Time_S From device_data_f11 where IMEI = '" + IMEI + "' and Date_S is NOT Null", Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);

            //DataTable LastErrorData = mysql.MySql_GetDataTAble("Select Date_S,Time_S From error_data_f11 where IMEI = '" + IMEI + "' and Date_S is NOT Null", Remote_IpAddress, "COMMON", MySql_CustomerDB_Connection_String);


            string Query = "Select * From error_data_f11 where IMEI = '" + IMEI + "' and Status is NOT Null order by Record_Index desc limit 1 ";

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
