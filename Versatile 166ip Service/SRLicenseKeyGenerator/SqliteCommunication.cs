using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Data.SQLite;
using System.IO;
using System.Windows.Forms;


namespace Versatile.Common
{
    public class SqliteCommunication
    {
        string Connection_String = "data source=" + Path.GetDirectoryName(Application.ExecutablePath) + @"\DataLayer\VersatileCustomerdatabase.sqlite";
        

        public bool insertData(string Query)
        {
            try
            {

                SQLiteConnection MyConn2 = new SQLiteConnection(Connection_String);
                SQLiteCommand MyCommand2 = new SQLiteCommand(Query, MyConn2);
                SQLiteDataReader MyReader2;
                MyConn2.Open();
                MyReader2 = MyCommand2.ExecuteReader();
                MyConn2.Close();
                return true;
            }
            catch (Exception ec)
            {
                MessageBox.Show(ec.Message + "/r/n" +  ec.ToString());
                return false;
            }
        }

        public string SelectData(string Query)
        {
            try
            {
                SQLiteConnection MyConn2 = new SQLiteConnection(Connection_String);
                SQLiteCommand MyCommand2 = new SQLiteCommand(Query, MyConn2);
                
                MyConn2.Open();
                string type = "";
                SQLiteDataReader reader = MyCommand2.ExecuteReader();
                while (reader.Read())
                {
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        string Result = reader[i].ToString();
                        if (i == 4)
                        {
                            Result = Result.Replace(',', '_');
                        }
                        type += (Result + (i + 1 != reader.FieldCount ? "," : ""));
                    }
                }
                MyConn2.Close();
                
                return type;
            }
            catch (Exception ec)
            {
                MessageBox.Show(ec.Message + "/r/n" + ec.ToString());
                return "-1";
            }
        }
        public DataTable SelectDataTable(string Query)
        {
            DataTable dt = new DataTable();
            DataSet ds = new DataSet();
            try
            {
                SQLiteConnection MyConn2 = new SQLiteConnection(Connection_String);
                SQLiteCommand MyCommand2 = new SQLiteCommand(Query, MyConn2);
                MyConn2.Open();
                SQLiteDataAdapter dataAdapter = new SQLiteDataAdapter(MyCommand2);
                dataAdapter.Fill(ds);
                dt = ds.Tables[0];
                MyConn2.Close();
                return dt;
            }
            catch (Exception ec)
            {
                MessageBox.Show(ec.Message + "/r/n" + ec.ToString());
                return null;
            }
        }
    }

}
