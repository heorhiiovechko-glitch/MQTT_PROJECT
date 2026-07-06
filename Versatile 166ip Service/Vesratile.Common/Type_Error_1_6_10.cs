using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;

namespace Versatile.Common
{
    class Type_Error_1_6_10
    {
        string ErrorData_FieldType = "IMEI, Date_F, Time_F, Status, Phone,Date,Time,Date_S, Time_S, Project_Version";
        MySqlDatabase mysql = new MySqlDatabase();
        SqlDatabase sql = new SqlDatabase();
        string MySql_CustomerDB_Connection_String = string.Empty;

        private void ErrorTypeIdentifiction(string IMEI, string Remote_IpAddress, string[] SplitResult,string Devicedata)
        {
            MySqlDatabase mysql = new MySqlDatabase();
            string Query = "Select Format_Type From device_register where IMEI = '" + IMEI + "'";
            
            DataTable dt = mysql.MySql_GetDataTAble(Query, Remote_IpAddress, IMEI, common.MySql_MasterDB_Connection_String);

            if (dt == null || dt.Rows.Count < 1)
            {
              //  ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, IMEI + " Device is not registered", "ER", "COMMON");
                return;
            }
            DataRow dr = dt.Rows[0];
            int formatType = Convert.ToInt32(dr["Format_Type"].ToString().Trim());

            if (formatType == 1)
            {
                Type1 type = new Type1();
               //@@ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type1_" + IMEI);
                int len = SplitResult.Length;
                if (len == 10)
                    type.DataType(SplitResult, true, Remote_IpAddress, true,Devicedata);
                else
                    type.DataType(SplitResult, true, Remote_IpAddress, false,Devicedata);
            }
            else if (formatType == 6)
            {
                Type6 type = new Type6();
               //@@ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type6_" + IMEI);
                type.DataType(SplitResult, true, Remote_IpAddress,Devicedata);
            }
            else if (formatType == 10)
            {
                Type10 type = new Type10();
               //@@ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type10_" + IMEI);
                int len = SplitResult.Length;
                if (len == 10)
                    type.DataType(SplitResult, true, Remote_IpAddress, true,Devicedata);
                else
                    type.DataType(SplitResult, true, Remote_IpAddress, false,Devicedata);
            }
        }

        public void DataType(string[] SplitResult, string Remote_IpAddress,string Devicedata)
        {
            ErrorTypeIdentifiction(SplitResult[1], Remote_IpAddress, SplitResult,Devicedata);
        }
    }
}
