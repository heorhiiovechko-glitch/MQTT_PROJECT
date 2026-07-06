using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;

namespace Versatile.Common
{
    class Type_Error_2_4
    {
        string ErrorData_FieldType = "IMEI, Date_F, Time_F, Status, Phone,Date,Time,Date_S, Time_S, Project_Version";
        MySqlDatabase mysql = new MySqlDatabase();
        SqlDatabase sql = new SqlDatabase();
        string MySql_CustomerDB_Connection_String = string.Empty;

        private void ErrorTypeIdentifiction(string IMEI, string Remote_IpAddress, string[] SplitResult,String Devicedata)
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

            if (formatType == 2)
            {
                Type2 type = new Type2();
               //@@ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type2_" + IMEI);
                type.DataType(SplitResult, true, Remote_IpAddress,Devicedata);
            }
            else if (formatType == 4)
            {
                Type4 type = new Type4();
               //@@ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type4_" + IMEI);
                type.DataType(SplitResult, true, Remote_IpAddress,Devicedata);
            }

        }

        public void DataType(string[] SplitResult, string Remote_IpAddress,String Devicedata)
        {
            ErrorTypeIdentifiction(SplitResult[1], Remote_IpAddress, SplitResult,Devicedata);
        }
    }
}
