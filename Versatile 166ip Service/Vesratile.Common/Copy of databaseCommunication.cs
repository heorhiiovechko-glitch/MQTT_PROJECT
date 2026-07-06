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

    public class GetDatabaseInformation
    {

        //vscada600038
        public static string MySql_MasterDB_Connection_String = "SERVER=localhost;DATABASE=va_master;username=webscada;password=webscada600038";
        public static string username = "webscada";
        public static string password = "webscada600038";

        //public static string MySql_MasterDB_Connection_String = "SERVER=localhost;DATABASE=va_master;username=root;password=root";
        //public static string username = "root";
        //public static string password = "root";

        //Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Ambient_Temp, Nacelle_Temp, Gear_Temp, Gen1_Temp, PATP_Gen1, PATP_Gen2, Total, Line_Ok, Turbine_Ok, Run, Gen1
        //            Record_Index, Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Ambient_Temp, Nacelle_Temp, Gear_Temp, Gen1_Temp, PATP_Gen1, PATP_Gen2, Total, Line_Ok, Turbine_Ok, Run, Gen1

        public static string Device_Field = "Device_Index, IMEI, SIM_No, Phone_No, Account_ID, Parent_ID, GMT_Drift, Status, Format_Type, Power_Curve, HTSC_No, Device_Name, LOC_No, WEG_No, Connect_Feeder, Pocket_Length, Device_Order, SF_No, Site_Location, Capacity, Contract_Status,State, db_name";

        //Record_Index, Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Ambient_Temp, Nacelle_Temp, Gear_Temp, Gen1_Temp, Hydraulic_Temp, PATP_Gen1, PATP_Gen2, Total, Line_Ok, Turbine_Ok, Run, Gen1, Date_S, Time_S
        public string FieldType1 = "Message_ID, IMEI,Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Ambient_Temp, Nacelle_Temp, Gear_Temp, Gen1_Temp, PATP_Gen1, PATP_Gen2, Total, Line_Ok, Turbine_Ok, Run, Gen1,Hydraulic_Temp,Date_S, Time_S";
        public string FieldType2 = "Message_ID,IMEI,Date_F,Time_F,Project_Version,ID_Number,Power,WindSpeed,GRPM,RRPM,G1_Temp,G2_Temp,G3_Temp,G4_Temp,G5_Temp,G6_Temp,Rphase_Volt,Yphase_Volt,Bphase_Volt,Rphase_Current,Yphase_Current,Bphase_Current,Power_factor,G1_Kwh,G2_Kwh,Import_Kwh,G1_Hours,G2_Hours,Date,Time,Status,Date_S, Time_S";

        public string FieldType3 = "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Active_Power, Reactive_Power, Time, Date, Hydraulic_Pressure, Nacelle_Position, Frequency, Power_Factor, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Thyristor_Temp, Main_Panel_Temp, Gen1_Temp, Gen2_Temp, Gear_Bearing_Temp, Gear_Oil_Temp, Ambient_Temp, Nacelle_Temp, Temp9, Temp10, Production_Total, Total_Hours, Gen1_Production, Gen1_Hours, Gen2_Production, Gen2_Hours, Import_Kwh, Import_Kvarh, Yaw_CW_Counts, Yaw_CCW_Counts, Dummy1, Dummy2, Dummy3, Dummy4, Dummy5, Dummy6, Dummy7, Dummy8, Dummy9, Dummy10, Dummy11, CPCM, Status,Date_S, Time_S";

        public string FieldType4 = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, WindSpeed, GRPM, RRPM, G1_Temp, G2_Temp, G3_Temp, G4_Temp, G5_Temp, G6_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, G1_Kwh, G2_Kwh, Import_Kwh, G1_Hours, G2_Hours, Date, Time, Yaw_Angle, Twist Pulse, Status,Date_S, Time_S";
        //public string FieldType5 = "Message_ID, IMEI,Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, Gen0, Gen1, Gen2, Production_Total, Total_Hours, Serial, Line_Ok, Turbine_Ok, Run, Run_Gen1, Run_Gen2, Status_Old";

        public string FieldType6 = "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status_Old, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, PAM_Gen0, PAM_Gen1, PAM_Gen2, PATP_Gen0, PATP_Gen1, PATP_Gen2, Total, Line_Ok, Turbine_Ok, Run, Gen1, Month_Total, Month_Line_Ok, Month_Turbine_Ok, Month_Run, Month_Gen1, Trip_Total, Trip_Line_Ok, Trip_Turbine_Ok, Trip_Run, Trip_Gen1, Status, Ambient, Nacelle, Gear, Gen1_Temp, Controller, Bearing, Hydraulic,Date_S, Time_S";

        public string FieldType7 = "Message_ID,IMEI,DATE_F,TIME_F,Project_Version,ID_Number,RRPM,GRPM,Windspeed,Date,Time,Active_Power,Reactive_Power,L_N_Voltage_R,L_N_Voltage_Y,L_N_Voltage_B,L_L_Voltage_RY,L_L_Voltage_YB,L_L_Voltage_BR,Rphase_Current,Yphase_Current,Bphase_Current,	Power_factor,Frequency,Active_Total_Gen_Import,Active_Total_Gen_Export,Reactive_Total_Gen_Import,Reactive_Total_Gen_Export,Active_Gen1_Import,Active_Gen1_Export,Reactive_Gen1_Import,Reactive_Gen1_Export,Active_Gen2_Import,Active_Gen2_Export,Reactive_Gen2_Import,Reactive_Gen2_Export,G1_Connected_Counts,G2_Connected_Counts,Gen_Init_Date,Gen_Init_Time,Status,Control_Panel_Temp,Gear_Bearing1_Temp,Gear_Bearing2_Temp,Gear_Box_Oil_Temp,Gen_Winding1_Temp,Gen_Winding2_Temp,Gen_DE_Bearing_Temp,Gen_DE_NDE_Bearing_Temp,Nacelle_Temp,Main_Bearing_Temp,Transformer_Oil_Temp,Nacelle_Position,Cable_Twist,Tip_Pressure,Kwh_Positive,Kwh_Negative,Kvar_Positive,Kvar_Negative,Total_Hours,Operate_Hours,Grid_Failure_Hours,Stopped_Hours,Min3_Wind_Speed,Min3_Wind_Dir,Min3_Active_Power,Date_S, Time_S";
        public string FieldType8 = "Message_ID,IMEI,DATE_F,TIME_F,Project_Version,ID_Number,RRPM,GRPM,Windspeed,Date,Time,Active_Power,Reactive_Power,L_N_Voltage_R,L_N_Voltage_Y,L_N_Voltage_B,L_L_Voltage_RY,L_L_Voltage_YB,L_L_Voltage_BR,Rphase_Current,Yphase_Current,Bphase_Current,Power_factor,Frequency,Active_Total_Gen_Import,Active_Total_Gen_Export,Reactive_Total_Gen_Import,Reactive_Total_Gen_Export,Active_Gen1_Import,Active_Gen2_Import,Active_Gen1_Export,Active_Gen2_Export,Reactive_Gen1_Import,Reactive_Gen2_Import,Reactive_Gen1_Export,Reactive_Gen2_Export,G1_Connected_Counts,G2_Connected_Counts,Gen_Init_Date,Gen_Init_Time,Status,Control_Panel_Temp,Gear_Bearing1_Temp,Gear_Bearing2_Temp,Gear_Box_Oil_Temp,Gen_Winding1_Temp,Gen_Winding2_Temp,Gen_DE_Bearing_Temp,Gen_DE_NDE_Bearing_Temp,Nacelle_Temp,Nacelle_Position,Cable_Twist,Kwh_Positive,Kwh_Negative,Kvar_Positive,Kvar_Negative,Total_Hours,Operate_Hours,Grid_Failure_Hours,Stopped_Hours,Min3_Wind_Speed,Min3_Wind_Dir,Min3_Active_Power,Date_S, Time_S";
        //public string FieldType9 = "Message_ID, IMEI,DATE_F, TIME_F, Project_Version, Model_Name, PV_Instant_Power, AC_Output_Voltage, AC_Input_Voltage, Frequency, Daily_Generated_Units, Load_Level, Temperature, PV_Voltage, PV_Charging_Current, Battery_Present_Voltage, Battery_Charged_Level, Rated_Battery_Voltage, Rated_Output_Voltage, Date, Time, Serial";
        public string FieldType10_old = "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, Gen0, Gen1, Gen2, Production_Total, Total_Hours, Line, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Gen2_Hours, Ambient, Gen_Winding1_Temp, Gear_Box_Oil_Temp, Gen_Winding2_Temp, Hydraulic_Oil_Temperature,Date_S, Time_S";
        public string FieldType10 = "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, Gen0, Gen1, Gen2, Production_Total, Total_Hours, Line, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Gen2_Hours, Ambient, Gen_Winding1_Temp, Gear_Box_Oil_Temp, Gen_Winding2_Temp, Hydraulic_Oil_Temperature,Nacel_Temp, Control_Temp, Bearing_Temp,Date_S, Time_S";
        //public string FieldType10 = "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Status, Pitch, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, Ambient, Hydraulic_Oil_Temperature, Gear_Box_Oil_Temp, Gen_Winding1_Temp, Gen_Winding2_Temp, Total_Hours, Run_Hours, Gen0, Gen1, Gen2, Production_Total, Line, Line_Ok, Turbine_Ok, Gen1_Hours, Gen2_Hours"
        //Record_Index, Error, IMEI, Date_F, Time_F, Phone, Date_S, Time_S, Date, Time, Project_Version
        public string ErrorData_FieldType1 = "IMEI, Date_F, Time_F, Error, Phone,Date,Time,Date_S, Time_S, Project_Version";
        public string ErrorData_FieldType2 = "IMEI, Date_F, Time_F, Error, Phone,Date,Time,Date_S, Time_S, Project_Version";
        public string ErrorData_FieldType3 = "IMEI, Date_F, Time_F, Error, Phone,Date,Time,Date_S, Time_S, Project_Version";
        public string ErrorData_FieldType4 = "IMEI, Date_F, Time_F, Error, Phone,Date,Time,Date_S, Time_S, Project_Version";
        //public string ErrorData_FieldType5 = "IMEI, Date_F, Time_F, Error, Phone";
        public string ErrorData_FieldType6 = "IMEI, Date_F, Time_F, Error, Phone,Date,Time,Date_S, Time_S, Project_Version";
        public string ErrorData_FieldType7 = "IMEI, Date_F, Time_F, Error, Phone,Date,Time,Date_S, Time_S, Project_Version";
        public string ErrorData_FieldType8 = "IMEI, Date_F, Time_F, Error, Phone,Date,Time,Date_S, Time_S, Project_Version";
        //public string ErrorData_FieldType9 = "IMEI, Date_F, Time_F, Error, Phone";
        public string ErrorData_FieldType10 = "IMEI, Date_F, Time_F, Error, Phone,Date,Time,Date_S, Time_S, Project_Version";


        public string IpTable_Filed = "IMEI, IP_Address, Date_Of_Listener, Date_Stamp_IP, Date_Stamp_Data, Project_Version";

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

        private string[] DataType1(string[] DeviceData, bool IsError)
        {
            try
            {
                string[] Result = new string[3];
                string queryVal = "'";
                string Query = string.Empty;
                int packetLength = DeviceData.Length;
                string dateTime = ",'" + DateTime.Now.Date.ToString("yyyy-MM-dd") + "','" + DateTime.Now.ToShortTimeString() + "'";
                if (IsError == false && DeviceData[5].Contains("00001"))
                {
                   
                    packetLength = (packetLength > 37 ? 37 : packetLength);
                    
                    for (int k = 0; k < packetLength; k++)
                    {
                        string addVal = DeviceData[k].Trim();

                        queryVal = queryVal + addVal;
                        if (k < packetLength - 1)
                            queryVal = queryVal + "','";
                        else
                            queryVal = queryVal + "'";
                    }

                    Query = "insert into device_data( " + FieldType1 + ") VALUES (" + queryVal + ServerDateTime() + ")";
                    Result[0] = Query;
                    Result[1] = FieldType1;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                //else if (IsError == true && DeviceData[5].Contains("00001"))
                //{
                //    bool insertError = false;
                //    ///Check with database
                //    if (insertError == true)
                //    {
                //        queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                //        queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                //        queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                //        queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                //        if (DeviceData.Length == 9)
                //            queryVal = queryVal + "'','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "'";  // Phone 
                //        else
                //            queryVal = queryVal + "'','',''"; // Phone 


                //        Query = "insert into error_data( " + ErrorData_FieldType1 + ") VALUES (" + queryVal + ServerDateTime() + ")";
                //        Result[0] = Query;
                //        Result[1] = ErrorData_FieldType1;
                //        Result[2] = queryVal + ServerDateTime();
                //    }
                //}
                else if (IsError == true && DeviceData[5].Contains("00002"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 9)
                        queryVal = queryVal + "'','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "'";  // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone 


                    Query = "insert into error_data( " + ErrorData_FieldType1 + ") VALUES (" + queryVal + ServerDateTime() + " ,'2')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType1;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00003"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 8)
                        queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "'"; // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone  // Phone 

                    Query = "insert into error_data( " + ErrorData_FieldType1 + ") VALUES (" + queryVal + ServerDateTime() + " ,'3')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType6;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else
                {
                    Result = null;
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
                if (IsError == false && DeviceData[5].Contains("00001"))
                {
                    for (int k = 0; k < packetLength; k++)
                    {


                        string addVal = DeviceData[k].Trim();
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
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00002"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 9)
                        queryVal = queryVal + "'','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "'";  // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone 

                    Query = "insert into error_data_f2( " + ErrorData_FieldType2 + ") VALUES (" + queryVal + ServerDateTime() + " ,'2')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType2;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else
                {
                    Result = null;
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
                if (IsError == false && DeviceData[5].Contains("00001"))
                {
                    for (int k = 0; k < packetLength; k++)
                    {
                        string addVal = DeviceData[k].Trim();

                        if (k == 2)
                        {
                            string[] splitVal = DeviceData[k].Split('.');
                            addVal = splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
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
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00002"))
                {
                    //$WTWMD,868182009935583,07.12.2014,23:08:22,WTM,M00001,,CP,Grid Drop#,146#

                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',"; // IMEI
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',"; // Date
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',"; // Time

                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',"; // Status

                    if (DeviceData.Length == 9)
                        queryVal = queryVal + "'','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "'";  // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone 

                    Query = "insert into error_data_f3( " + ErrorData_FieldType3 + ") VALUES (" + queryVal + ServerDateTime() + " ,'2')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType3;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00003"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 8)
                        queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "'"; // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone  // Phone 

                    Query = "insert into error_data_f3( " + ErrorData_FieldType3 + ") VALUES (" + queryVal + ServerDateTime() + "  ,'3')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType6;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else
                {
                    Result = null;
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
                        if (k != 30)
                        {
                            string addVal = DeviceData[k].Trim();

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
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00002"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 9)
                        queryVal = queryVal + "'','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "'";  // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone 


                    Query = "insert into error_data_f4( " + ErrorData_FieldType4 + ") VALUES (" + queryVal + ServerDateTime() + "  ,'2')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType4;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00003"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 8)
                        queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "'"; // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone  // Phone 

                    Query = "insert into error_data_f4( " + ErrorData_FieldType4 + ") VALUES (" + queryVal + ServerDateTime() + "  ,'3')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType6;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else
                {
                    Result = null;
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
            //string queryVal = "'";
            //string Query = string.Empty;
            //int packetLength = DeviceData.Length;
            //if (IsError == false && DeviceData[5].Contains("00001"))
            //{
            //    for (int k = 0; k < packetLength; k++)
            //    {
            //        string addVal = DeviceData[k].Trim();
            //        queryVal = queryVal + addVal;
            //        if (k < packetLength - 1)
            //            queryVal = queryVal + "','";
            //        else
            //            queryVal = queryVal + "'";
            //    }
            //    Query = "insert into device_data_f5( " + FieldType5 + ") VALUES (" + queryVal + ServerDateTime() + ")";
            //    Result[0] = Query;
            //    Result[1] = FieldType5;
            //    Result[2] = queryVal + ServerDateTime() ;
            //}
            //else if (IsError == true && DeviceData[5].Contains("00002"))
            //{
            //    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
            //    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
            //    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
            //    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";
            //    queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "'";
            //    Query = "insert into error_data_f5( " + ErrorData_FieldType5 + ") VALUES (" + queryVal + ServerDateTime() + ")";
            //    Result[0] = Query;
            //    Result[1] = ErrorData_FieldType5;
            //    Result[2] = queryVal + ServerDateTime() ;
            //}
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
                if (IsError == false && DeviceData[5].Contains("00001"))
                {
                    packetLength = (packetLength > 54 ? 54 : packetLength);
                    for (int k = 0; k < packetLength; k++)
                    {
                        string addVal = DeviceData[k].Split('k')[0].Trim();
                        queryVal = queryVal + addVal;
                        if (k < packetLength - 1)
                            queryVal = queryVal + "','";
                        else
                            queryVal = queryVal + "'";

                    }
                    Query = "insert into device_data_f6( " + FieldType6 + ") VALUES (" + queryVal + ServerDateTime() + ")";
                    Result[0] = Query;
                    Result[1] = FieldType6;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00002"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 9)
                        queryVal = queryVal + "'','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "'";  // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone 

                    Query = "insert into error_data_f6( " + ErrorData_FieldType6 + ") VALUES (" + queryVal + ServerDateTime() + " ,'2')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType6;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00003"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 8)
                        queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "'"; // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone  // Phone 

                    Query = "insert into error_data_f6( " + ErrorData_FieldType6 + ") VALUES (" + queryVal + ServerDateTime() + " ,'3')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType6;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else
                {
                    Result = null;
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
                if (IsError == false && DeviceData[5].Contains("00001"))
                {
                    for (int k = 0; k < packetLength; k++)
                    {
                        string addVal = DeviceData[k].Split('k')[0].Trim();
                        if (k == 2)
                        {
                            string[] splitVal = DeviceData[k].Split('.');
                            addVal = splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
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
                    Result[0] = Query;
                    Result[1] = FieldType7;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00002"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 9)
                        queryVal = queryVal + "'','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "'"; // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone 

                    Query = "insert into error_data_f7( " + ErrorData_FieldType7 + ") VALUES (" + queryVal + ServerDateTime() + " ,'2')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType7;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00003"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 8)
                        queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "','',''"; // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone  // Phone 

                    Query = "insert into error_data_f7( " + ErrorData_FieldType7 + ") VALUES (" + queryVal + ServerDateTime() + " ,'3')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType6;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else
                {
                    Result = null;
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
                        if (k == 2)
                        {
                            string[] splitVal = DeviceData[k].Split('.');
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
                    Query = "insert into device_data_f8( " + FieldType8 + ") VALUES (" + queryVal + ServerDateTime() + ")";
                    Result[0] = Query;
                    Result[1] = FieldType8;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00002"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 9)
                        queryVal = queryVal + "'','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "'";  // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone 

                    Query = "insert into error_data_f8( " + ErrorData_FieldType8 + ") VALUES (" + queryVal + ServerDateTime() + " ,'2')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType8;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00003"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 8)
                        queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "'"; // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone  // Phone 

                    Query = "insert into error_data_f8( " + ErrorData_FieldType8 + ") VALUES (" + queryVal + ServerDateTime() + " ,'3')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType6;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else
                {
                    Result = null;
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
                       // if (addVal != "")
                        {
                            if (k == 2)
                            {
                                string[] splitVal = DeviceData[k].Split('.');
                                addVal = splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
                            }
                            try
                            {
                                if (k == 11)
                                {
                                    string[] splitVal = DeviceData[k].Split('-');
                                    if (splitVal[1] == "FEB")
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
                                addVal = splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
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
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00002"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 9)
                        queryVal = queryVal + "'','" + DeviceData[7].Trim().ToString() + "','" + DeviceData[8].Trim().ToString() + "'";  // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone 

                    Query = "insert into error_data_f10( " + ErrorData_FieldType10 + ") VALUES (" + queryVal + ServerDateTime() + " ,'2')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType10;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00003"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 8)
                        queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "'"; // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone  // Phone 

                    Query = "insert into error_data_f10( " + ErrorData_FieldType10 + ") VALUES (" + queryVal + ServerDateTime() + " ,'3')";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType6;
                    Result[2] = queryVal + ServerDateTime() ;
                }
                return Result;
            }
            catch (Exception ec)
            {
                ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.DeviceData, "DataType10;" + ec.Message, "ER", "COMMON");
                return null;
            }
        }
        private string[] DataType10_old(string[] DeviceData, bool IsError)
        {
            try
            {
                string[] Result = new string[3];
                string queryVal = "'";
                string Query = string.Empty;
                int packetLength = DeviceData.Length;
                if (IsError == false && DeviceData[5].Contains("00001"))
                {
                    packetLength = (packetLength > 38 ? 38 : packetLength);
                    for (int k = 0; k < packetLength; k++)
                    {

                        string addVal = DeviceData[k].Split('k')[0].Trim();
                        if (addVal != "")
                        {
                            if (k == 2)
                            {
                                string[] splitVal = DeviceData[k].Split('.');
                                addVal = splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
                            }
                            try
                            {
                                if (k == 11)
                                {
                                    string[] splitVal = DeviceData[k].Split('-');
                                    addVal = "20" + splitVal[0] + "." + getMonth(splitVal[1]) + "." + splitVal[2];
                                }
                            }
                            catch
                            {
                                string[] splitVal = DeviceData[2].Split('.');
                                addVal = splitVal[2] + "." + splitVal[1] + "." + splitVal[0];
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
                    Result[2] = queryVal + ServerDateTime() ;
                }
                else if (IsError == true && DeviceData[5].Contains("00002"))
                {
                    queryVal = "'" + DeviceData[1].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[2].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[3].Trim().ToString() + "',";
                    queryVal = queryVal + "'" + DeviceData[6].Trim().ToString() + "',";

                    if (DeviceData.Length == 8)
                        queryVal = queryVal + "'" + DeviceData[7].Trim().ToString() + "'"; // Phone 
                    else
                        queryVal = queryVal + "'','',''"; // Phone  // Phone 

                    Query = "insert into error_data_f10( " + ErrorData_FieldType10 + ") VALUES (" + queryVal + ServerDateTime() + ")";
                    Result[0] = Query;
                    Result[1] = ErrorData_FieldType10;
                    Result[2] = queryVal + ServerDateTime() ;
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
            string DataBaseName = string.Empty;

            try
            {
                try
                {
                   // ActionLog.Log("166.62.35.48", EventLog_VS.DeviceData, Query + ":" + MySql_Connection_String.Split(';')[1], "IO", "COMMON");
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
                   // ActionLog.Log("166.62.35.48", EventLog_VS.DeviceData, MyReader2.GetString(0), "IO", "COMMON");
                    return true;
                }
                catch (Exception ec)
                {
                    ErrorLog.Log_Exception(ec, Query + ec.Message + " MySql_insertData_exception1");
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

        public string MySql_GetSingleData(string Query, string Remote_IpAddress, string FolderName, string MySql_Connection_String)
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
                    ErrorLog.Log_Exception(ec, Query + ec.Message + " MySql_SelectQuerrya_exception1");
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

        public DataTable MySql_GetDataTAble(string Query, string Remote_IpAddress, string FolderName, string MySql_Connection_String)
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
                    return dt;
                }
                catch (Exception ec)
                {
                    dt = null;
                    ErrorLog.Log_Exception(ec, Query + ec.Message + " MySql_SelectQuerry_exception2");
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