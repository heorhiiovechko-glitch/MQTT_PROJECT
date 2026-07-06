using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Windows.Forms;
using System.IO;


namespace SRLicenseKeyGenerator
{
    public class License
    {
        public void Create_License(string FolderPath, string ProductID, string ActivationKey, int TotalMachine, int Validity,string companyname)
        {
            DataTable DtLicense = new DataTable();
            DataRow drLicense;
            DtLicense.TableName = "tbl_license";

            DtLicense.Columns.Add(new DataColumn("ID", typeof(int)));
            DtLicense.Columns.Add(new DataColumn("DOI", typeof(DateTime)));
            DtLicense.Columns.Add(new DataColumn("DeviceMacID", typeof(string)));
            DtLicense.Columns.Add(new DataColumn("ActivationKey", typeof(string)));
            DtLicense.Columns.Add(new DataColumn("TotalMachine", typeof(int)));
            DtLicense.Columns.Add(new DataColumn("Validity", typeof(int)));
            DtLicense.Columns.Add(new DataColumn("Status", typeof(int)));

            DtLicense.AcceptChanges();

            drLicense = DtLicense.NewRow();
            drLicense[0] = "1";
            drLicense[1] = DateTime.Now;//Date oF install
            drLicense[2] = ProductID;
            drLicense[3] = ActivationKey;
            drLicense[4] = Convert.ToInt32(TotalMachine);
            drLicense[5] = Convert.ToInt32(Validity);
            drLicense[6] = "0";

            DtLicense.Rows.Add(drLicense);
            DtLicense.AcceptChanges();

            DataSet myDataSet = new DataSet();
            myDataSet.Tables.Add(DtLicense);

            if (DtLicense.Rows.Count > 0)
            {
                try
                {
                    string originalFile = FolderPath + "//" + companyname + ".xml";
                    if (myDataSet != null)
                    {
                        // Change the filename's etension to ".tld(TrendzLogDownloadData)".
                        originalFile = originalFile.Replace(".xml", ".vlkey");//changes 1 in archive
                        XMLEncryptor enc = new XMLEncryptor("Versa", "Versa");
                        enc.WriteEncryptedXML(myDataSet, originalFile);
                    }

                    Application.DoEvents();
                }
                catch (Exception ex)
                {


                }
            }
        }

    }

}
