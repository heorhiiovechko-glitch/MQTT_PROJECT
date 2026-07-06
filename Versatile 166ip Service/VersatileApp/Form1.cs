using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
//using System.ServiceProcess;


namespace VersatileApp
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        string userName;
        string password;
        string databaseName;

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                databaseName = textBox1.Text.Trim().ToString();
                userName = textBox2.Text.Trim().ToString();
                password = textBox3.Text.Trim().ToString();

                string myConnectionString = "SERVER=localhost;" + "DATABASE=" + databaseName + ";" + "UID=" + userName + ";" + "PASSWORD=" + password + ";";

                MySqlConnection connection = new MySqlConnection(myConnectionString);
                MySqlCommand command = connection.CreateCommand();
                command.CommandText = "SHOW TABLES;";
                MySqlDataReader Reader;
                connection.Open();
                Reader = command.ExecuteReader();
                comboBox1.Items.Clear();
                while (Reader.Read())
                {
                    string row = "";
                    for (int i = 0; i < Reader.FieldCount; i++)
                    {
                        comboBox1.Items.Add(Reader.GetValue(i).ToString());
                        row += Reader.GetValue(i).ToString() + ", ";
                    }
                    Console.WriteLine(row);
                }
                connection.Close();
            }
            catch (Exception ec)
            {
                ErrorLog.Log_Exception(ec, this.Name);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {

            if (comboBox1.Text.Trim() != "")
            {
                databaseName = textBox1.Text.Trim().ToString();
                userName = textBox2.Text.Trim().ToString();
                password = textBox3.Text.Trim().ToString();
                string myConnectionString = "SERVER=localhost;" + "DATABASE=" + databaseName + ";" + "UID=" + userName + ";" + "PASSWORD=" + password + ";";
                string TableName = comboBox1.Text.Trim();
                string condition = textBox4.Text.Trim();
                string sql = textBox4.Text.Trim();//"SELECT * FROM " + TableName + " " + condition;
                MySqlConnection connection = new MySqlConnection(myConnectionString);
                connection.Open();
                MySqlCommand sCommand = new MySqlCommand(sql, connection);
                MySqlDataAdapter sAdapter = new MySqlDataAdapter(sCommand);
                MySqlCommandBuilder sBuilder = new MySqlCommandBuilder(sAdapter);
                DataSet sDs = new DataSet();
                sAdapter.Fill(sDs, TableName);
                DataTable sTable = sDs.Tables[TableName];
                connection.Close();
                dataGridView1.DataSource = sDs.Tables[TableName];
                dataGridView1.ReadOnly = true;
                dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dataGridView1.Refresh();
            }
            
        }

        private void button3_Click(object sender, EventArgs e)
        {
            string Querry = "Insert into device_register(IMEI,SIM_No,Account_ID,Parent_ID,GMT_Drift,Status,Format_Type,Power_Curve,HTSC_No,Device_Name,Date_Stamp,LOC_No,WEG_No,Pocket_Length,Site_Location,DOC,Capacity,Contract_Status,Date_Of_Commission,State)Values('869988016655389','7574805062','93','53','0','1','8','750','3498','Inducto Cast#1','" + "2014-10-17 18:33:55" + "','32','1','62','Mothimatli','09/30/2014','750KW','1','09/30/2014','Gujarat')";
            insertData(Querry);
                

        }
        
        public bool insertData(string Query)
        {
            string myConnectionString = "SERVER=localhost;" + "DATABASE=" + "test" + ";" + "UID=" + "root" + ";" + "PASSWORD=" + "root" + ";";
            //string myConnectionString = "SERVER=localhost;" + "DATABASE=" + databaseName + ";" + "UID=" + userName + ";" + "PASSWORD=" + password + ";";
            try
            {

                MySqlConnection MyConn2 = new MySqlConnection(myConnectionString);
                MySqlCommand MyCommand2 = new MySqlCommand(Query, MyConn2);
                MySqlDataReader MyReader2;
                MyConn2.Open();
                MyReader2 = MyCommand2.ExecuteReader();
                MyConn2.Close();
                MessageBox.Show("Updated");
                return true;
            }
            catch (Exception ec)
            {
                MessageBox.Show(ec.ToString());
                return false;
            }
        }

        public string SelectData(string Query)
        {
            string myConnectionString = "SERVER=localhost;" + "DATABASE=" + databaseName + ";" + "UID=" + userName + ";" + "PASSWORD=" + password + ";";
            try
            {
                MySqlConnection MyConn2 = new MySqlConnection(myConnectionString);
                MySqlCommand MyCommand2 = new MySqlCommand(Query, MyConn2);

                MyConn2.Open();
                string type = "";
                MySqlDataReader reader = MyCommand2.ExecuteReader();
                while (reader.Read())
                {
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        type += (reader[i].ToString() + (i + 1 != reader.FieldCount ? "," : ""));
                    }
                }
                MyConn2.Close();
                MessageBox.Show("Updated");
                return type;
            }
            catch (Exception ec)
            {
                MessageBox.Show(ec.ToString());
                return "-1";
            }
        }
        public DataTable SelectDataTable(string Query)
        {
            string myConnectionString = "SERVER=localhost;" + "DATABASE=" + databaseName + ";" + "UID=" + userName + ";" + "PASSWORD=" + password + ";";
            DataTable dt = new DataTable();
            DataSet ds = new DataSet();
            try
            {
                MySqlConnection MyConn2 = new MySqlConnection(myConnectionString);
                MySqlCommand MyCommand2 = new MySqlCommand(Query, MyConn2);
                MyConn2.Open();
                MySqlDataAdapter dataAdapter = new MySqlDataAdapter(MyCommand2);
                dataAdapter.Fill(ds);
                dt = ds.Tables[0];
                MyConn2.Close();
                MessageBox.Show("Updated");
                return dt;
            }
            catch (Exception ec)
            {
                MessageBox.Show(ec.ToString());
                return null;
            }
        }
    }
}
