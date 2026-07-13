using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Data.SqlClient;
using MySql.Data.MySqlClient;
using System.IO;

namespace Versatile.Common
{
    public class MySqlDatabase
    {
        // The bundled MySql.Data connector is very old and does not recognize MySQL 8's
        // default 'utf8mb4' charset (throws "Character set 'utf8mb4' is not supported" on Open).
        // Forcing a charset the connector knows avoids reading the server default.
        private static string EnsureCharset(string cs)
        {
            if (string.IsNullOrEmpty(cs)) return cs;
            if (cs.IndexOf("charset", StringComparison.OrdinalIgnoreCase) < 0)
            {
                if (!cs.TrimEnd().EndsWith(";")) cs += ";";
                cs += "charset=utf8;";
            }
            return cs;
        }

        public bool MySql_insertData(string Query, string MySql_Connection_String)
        {
            if (!string.IsNullOrEmpty(Query))
            {
                string DataBaseName = string.Empty;
                common comm = new common();
                try
                {
                    MySqlConnection MyConn2 = new MySqlConnection(EnsureCharset(MySql_Connection_String));
                    MySqlCommand MyCommand2 = new MySqlCommand(Query, MyConn2);
                    MySqlDataReader MyReader2;
                    MyConn2.Open();
                    try
                    {
                        MyReader2 = MyCommand2.ExecuteReader();
                        MyConn2.Close();
                        MyConn2.Dispose();
                       //ActionLog_db.Log(LicenseValidity.LocalIPAddress(), EventLog_db.DeviceData, "Query Executed Succesfully: " + Query, "IO", "COMMON");
                        return true;
                    }
                    catch (Exception ec)
                    {
                        ActionLog_db.Log(common.LocalIPAddress(), EventLog_db.DeviceData, "Failed to Execute Querry 1: Message - " + ec.Message + " ; " + Query, "ER", "MySQL_Execution");
                        //ErrorLog_db.Log_Exception(ec, Query + ec.Message + " MySql_insertData_exception1");
                        MyConn2.Close();
                        MyConn2.Dispose();
                        return false;
                    }
                    //return true;
                }
                catch (Exception ec)
                {
                    ActionLog_db.Log(common.LocalIPAddress(), EventLog_db.DeviceData, "Failed to Execute Querry 2 : Message - " + ec.Message + " ; " + Query, "ER", "MySQL_Execution");
                    //ErrorLog_db.Log_Exception(ec, Query + ec.Message + " MySQL_ExecutionException");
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
                    MySqlConnection MyConn2 = new MySqlConnection(EnsureCharset(MySql_Connection_String));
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
                        MyConn2.Dispose();

                    }
                    catch (Exception ec)
                    {
                        type = "-1";
                        ActionLog_db.Log(common.LocalIPAddress(), EventLog_db.DeviceData, "Failed to Execute Querry 1 : Message - " + ec.Message + " ; " + Query, "ER", "MySQL_Execution");
                        //ErrorLog_db.Log_Exception(ec, Query + ec.Message + " MySql_SelectQuerrya_exception1");
                        MyConn2.Close();
                        MyConn2.Dispose();
                    }
                    //ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query + " :" + type, "OK", "COMMON"); //FolderName);
                    return type;
                }
                catch (Exception ec)
                {
                    ActionLog_db.Log(common.LocalIPAddress(), EventLog_db.DeviceData, "Failed to Execute Querry 2 : Message - " + ec.Message + " ; " + Query, "ER", "MySQL_Execution");
                    ErrorLog_db.Log_Exception(ec, Query + ec.Message + " MySql_SelectQuerry_exception2");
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
                    MySqlConnection MyConn2 = new MySqlConnection(EnsureCharset(MySql_Connection_String));
                    MySqlCommand MyCommand2 = new MySqlCommand(Query, MyConn2);
                    //common comm = new common();
                    try
                    {

                        MyConn2.Open();
                        MySqlDataAdapter dataAdapter = new MySqlDataAdapter(MyCommand2);
                        dataAdapter.Fill(ds);
                        dt = ds.Tables[0];
                        MyConn2.Close();
                        MyConn2.Dispose();
                       // ActionLog_db.Log(LicenseValidity.LocalIPAddress(), EventLog_db.DeviceData, "Querry : " + Query, "OK", "COMMON");
                        return dt;
                    }
                    catch (Exception ec)
                    {
                        dt = null;

                        ActionLog_db.Log(common.LocalIPAddress(), EventLog_db.DeviceData, "Failed to Execute Querry 1: Message - " + ec.Message + " ; " + Query, "ER", "COMMON");
                        ErrorLog_db.Log_Exception(ec, Query + ec.Message + " MySql_SelectQuerry_exception2");
                        MyConn2.Close();
                        MyConn2.Dispose();
                        return dt;
                    }
                }
                catch (Exception ec)
                {
                    ActionLog_db.Log(common.LocalIPAddress(), EventLog_db.DeviceData, "Failed to Execute Querry 2 : Message - " + ec.Message + " ; " + Query, "ER", "MySQL_Execution");
                    ErrorLog_db.Log_Exception(ec, Query + ec.Message + " MySql_SelectQuerry_exception2");
                    return null;
                }
            }
            else
            {
                return null;

            }

        }

        public int KillSleepingConnections(string MySql_Connection_String)
        {
            //string Connection_String = "Server=localhost;Database=" + dbInfo.db_name + ";Uid=" + dbInfo.db_username + ";Pwd=" + dbInfo.db_password + ";";

            string strSQL = "show processlist";
            System.Collections.ArrayList m_ProcessesToKill = new System.Collections.ArrayList();
            MySqlConnection myConn = new MySqlConnection(EnsureCharset(MySql_Connection_String));
            MySqlCommand myCmd = new MySqlCommand(strSQL, myConn);
            MySqlDataReader MyReader = null;
            try
            {
                myConn.Open();
                // Get a list of processes to kill.
                MyReader = myCmd.ExecuteReader();
                while (MyReader.Read())
                {
                    // Find all processes sleeping with a timeout value higher than our threshold.
                    int iPID = Convert.ToInt32(MyReader["Id"].ToString());
                    string strState = MyReader["Command"].ToString();
                    int iTime = Convert.ToInt32(MyReader["Time"].ToString());
                    if (strState == "Sleep" && iTime >= 20 && iPID > 0)//if (strState == "Sleep" && iTime >= iMinSecondsToExpire && iPID > 0)
                    {
                        // This connection is sitting around doing nothing. Kill it.
                        m_ProcessesToKill.Add(iPID);
                    }
                }
                MyReader.Close();
                foreach (int aPID in m_ProcessesToKill)
                {
                    strSQL = "kill " + aPID;
                    myCmd.CommandText = strSQL;
                    myCmd.ExecuteNonQuery();
                }
            }
            catch
            {
            }
            finally
            {
                if (MyReader != null && !MyReader.IsClosed)
                {
                    MyReader.Close();
                }
                if (myConn != null && myConn.State == ConnectionState.Open)
                {
                    myConn.Close();
                }
            }
            return m_ProcessesToKill.Count;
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
                    MyConn2.Dispose();
                }
                catch (Exception ec)
                {
                    ActionLog_db.Log(common.LocalIPAddress(), EventLog_db.DeviceData, "Failed to Execute Querry 1 : Message - " + ec.Message + " ; " + Query, "ER", "MySQL_Execution");
                    MyConn2.Close();
                    MyConn2.Dispose();
                }
                return true;
            }
            catch (Exception ec)
            {
                ActionLog_db.Log(common.LocalIPAddress(), EventLog_db.DeviceData, "Failed to Execute Querry 2 : Message - " + ec.Message + " ; " + Query, "ER", "MySQL_Execution");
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
                    MyConn2.Dispose();
                }
                catch (Exception ec)
                {
                    ActionLog_db.Log(common.LocalIPAddress(), EventLog_db.DeviceData, "Failed to Execute Querry 1 : Message - " + ec.Message + " ; " + Query, "ER", "MySQL_Execution");

                    type = "-1";
                    //ErrorLog_db.Log_Exception(ec, Query + ec.Message + " Sql_SelectQuerry_exception1");
                    MyConn2.Close();
                    MyConn2.Dispose();
                }
                //ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.LoadInDatabase, Query + " :" + type, "OK", "COMMON"); //FolderName);
                return type;
            }
            catch (Exception ec)
            {
                ActionLog_db.Log(common.LocalIPAddress(), EventLog_db.DeviceData, "Failed to Execute Querry 2 : Message - " + ec.Message + " ; " + Query, "ER", "MySQL_Execution");
               // ErrorLog_db.Log_Exception(ec, Query + ec.Message + "Sql_SelectQuerry_exception2");
                return "-1";

            }
        }
    }
}
