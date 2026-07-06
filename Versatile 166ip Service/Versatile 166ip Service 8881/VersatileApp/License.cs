using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Windows.Forms;
using System.IO;
using Versatile.Common;



namespace VersatileApp
{
    public class License
    {
        DataSet ds;
        string TotalMachine;
        string Validity;
        string ProductID;
        string ActivationKey;
        int remainingValidty;

        public void CreateLicesne(string FolderPath, string Activation_Key, string Product_ID, DateTime dt, string LicenseFileName)
        {
            string[] splitVal =( Activation_Key).Split('-');
            char[] c1 = "PMH".ToCharArray();
            char[] c2 = "VZH".ToCharArray();

            string[] machineSplit = splitVal[4].Split(c1,StringSplitOptions.RemoveEmptyEntries);
            TotalMachine = machineSplit[0];
            string[] ValiditySplit = splitVal[5].Split(c2, StringSplitOptions.RemoveEmptyEntries);
            Validity = ValiditySplit[0];
            ProductID = Product_ID;
            ActivationKey = Activation_Key;
            ADD_Modify_License(FolderPath, dt, dt, "A", LicenseFileName);
            remainingValidty = 0;
        }

        public void UpdateLicense(string FolderPath, string Activation_Key, string Product_ID,DateTime InstalledDateTime,DateTime Modified,int remaining_Validty,string LicenseFileName)
        {
            string[] splitVal = (Activation_Key).Split('-');
            char[] c1 = "PMH".ToCharArray();
            char[] c2 = "VZH".ToCharArray();

            string[] machineSplit = splitVal[4].Split(c1, StringSplitOptions.RemoveEmptyEntries);
            TotalMachine = machineSplit[0];
            string[] ValiditySplit = splitVal[5].Split(c2, StringSplitOptions.RemoveEmptyEntries);
            Validity = ValiditySplit[0];

            ProductID = Product_ID;
            ActivationKey = Activation_Key;

            string name = "License";// +"_" + DateTime.Now.ToString("dd-MMM-yy_hh-mmtt");
            string originalFile = FolderPath + "\\" + name + ".vlic";
            if (System.IO.File.Exists(originalFile))
            {
                File.Delete(originalFile);
            }
            ADD_Modify_License(FolderPath, InstalledDateTime, Modified, "M", LicenseFileName);


            remainingValidty = remaining_Validty;

        }


        private void ADD_Modify_License(string FolderPath, DateTime dt, DateTime Modified, string addORedit, string LicenseFileName)
        {
            DataTable DtLicense = new DataTable();
            DataRow drLicense;
            DtLicense.TableName = "tbl_license";

            DtLicense.Columns.Add(new DataColumn("ID", typeof(int)));
            DtLicense.Columns.Add(new DataColumn("DOI", typeof(DateTime)));
            DtLicense.Columns.Add(new DataColumn("DOM", typeof(DateTime)));
            DtLicense.Columns.Add(new DataColumn("DeviceMacID", typeof(string)));
            DtLicense.Columns.Add(new DataColumn("ActivationKey", typeof(string)));
            DtLicense.Columns.Add(new DataColumn("TotalMachine", typeof(int)));
            DtLicense.Columns.Add(new DataColumn("Validity", typeof(int)));
            DtLicense.Columns.Add(new DataColumn("LicenseFileName", typeof(string)));
            DtLicense.Columns.Add(new DataColumn("Status", typeof(int)));

            DtLicense.AcceptChanges();

            drLicense = DtLicense.NewRow();
            drLicense[0] = "1";
            drLicense[1] = dt;//Date oF install
            
            if(addORedit == "M")
                drLicense[2] = Convert.ToDateTime(Modified);//.ToString("dd/MM/yyyy hh:mm:ss tt");
            
            drLicense[3] = ProductID;
            drLicense[4] = ActivationKey;
            drLicense[5] = Convert.ToInt32(TotalMachine,16);
            drLicense[6] = (Convert.ToInt32(Validity, 16) + remainingValidty).ToString();
            drLicense[7] = LicenseFileName;
            drLicense[8] = "0";

            DtLicense.Rows.Add(drLicense);
            DtLicense.AcceptChanges();

            DataSet myDataSet = new DataSet();
            myDataSet.Tables.Add(DtLicense);

            if (DtLicense.Rows.Count > 0)
            {
                try
                {
                    string name = "License";// +"_" + DateTime.Now.ToString("dd-MMM-yy_hh-mmtt");
                    string originalFile = FolderPath + "//" + name + ".xml";
                    if (myDataSet != null)
                    {
                        // Change the filename's etension to ".tld(TrendzLogDownloadData)".
                        originalFile = originalFile.Replace(".xml", ".vlic");//changes 1 in archive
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
