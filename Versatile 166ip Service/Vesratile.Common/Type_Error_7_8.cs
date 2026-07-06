using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;

namespace Versatile.Common
{
    class Type_Error_7_8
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
               // ActionLog_db.Log(Remote_IpAddress, EventLog_db.LoadInDatabase, IMEI + " Device is not registered", "ER", "COMMON");
                return;
            }
            DataRow dr = dt.Rows[0];
            int formatType = Convert.ToInt32(dr["Format_Type"].ToString().Trim());

            if (formatType == 7)
            {
                Type7 type = new Type7();
               //@@ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type7_" + IMEI);
                type.DataType(SplitResult, true, Remote_IpAddress,Devicedata);
            }
            else if (formatType == 8)
            {
                Type8 type = new Type8();
               //@@ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type8_" + IMEI);
                type.DataType(SplitResult, true, Remote_IpAddress,Devicedata);
            }

        }

        public void DataType(string[] SplitResult, string Remote_IpAddress,String Devicedata)
        {
            ErrorTypeIdentifiction(SplitResult[1], Remote_IpAddress, SplitResult,Devicedata);
        }
    }
}
