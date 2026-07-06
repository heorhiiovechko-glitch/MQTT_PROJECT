using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Versatile.Common;

namespace SRLicenseKeyGenerator
{
    public partial class ViewCustomerDeatils : Form
    {
        SqliteCommunication sqlite = new SqliteCommunication();
        string SelectDataTable = "Select * From CustomerLicense";
        int rowId = 0;
        public ViewCustomerDeatils()
        {
            InitializeComponent();
        }

        private void ViewCustomerDeatils_Load(object sender, EventArgs e)
        {
            DataTable CustomerDataTable = sqlite.SelectDataTable(SelectDataTable);
            dataGridView1.DataSource = CustomerDataTable;
            dataGridView1.Columns[0].Visible = false;
            dataGridView1.Refresh();
        }

        private void btn_add_Click(object sender, EventArgs e)
        {
            Form1 frm = new Form1(0);
            frm.ShowDialog();
            DataTable CustomerDataTable = sqlite.SelectDataTable(SelectDataTable);
            dataGridView1.DataSource = CustomerDataTable;
            dataGridView1.Columns[0].Visible = false;
            dataGridView1.Refresh();
        }

        private void btn_modify_Click(object sender, EventArgs e)
        {
            Form1 frm = new Form1(rowId);
            frm.ShowDialog();
            
            DataTable CustomerDataTable = sqlite.SelectDataTable(SelectDataTable);
            dataGridView1.DataSource = CustomerDataTable;
            dataGridView1.Columns[0].Visible = false;
            dataGridView1.Refresh();
        }

        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {

            try
            {
                rowId = Convert.ToInt32(dataGridView1.CurrentRow.Cells[0].Value); //SelectedRows[0].Cells[0].Value.ToString());
            }
            catch { rowId = -1; }
        }

        private void dataGridView1_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            
          
        }

        private void btn_generate_Click(object sender, EventArgs e)
        {
            try
            {
                if (rowId > 0)
                {
                    FolderBrowserDialog folderbrowse = new FolderBrowserDialog();
                    folderbrowse.ShowDialog();
                    string browswerPath = folderbrowse.SelectedPath;
                    string[] ss = sqlite.SelectData("Select * From CustomerLicense Where ID = '" + rowId + "'").Split(',');
                    string customerName = ss[2] + "_" + DateTime.Now.ToOADate();
                    License lic = new License();
                    lic.Create_License(browswerPath, ss[5], ss[6], Convert.ToInt32(ss[9]), Convert.ToInt32(ss[10]), customerName);
                    MessageBox.Show("License Genrated in the following folder " + "\r\n" + browswerPath + "\\"+ customerName + ".vlkey");
                }
            }
            catch { }
        }

        private void btn_delete_Click(object sender, EventArgs e)
        {

            string insert_Data = "delete from CustomerLicense Where ID = '" + rowId + "'";
            sqlite.insertData(insert_Data);
            DataTable CustomerDataTable = sqlite.SelectDataTable(SelectDataTable);
            dataGridView1.DataSource = CustomerDataTable;
            dataGridView1.Columns[0].Visible = false;
            dataGridView1.Refresh();
            MessageBox.Show("Selected Table deleted");
        }
    }
}
