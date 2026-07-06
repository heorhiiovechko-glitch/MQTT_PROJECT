using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SRLicenseKeyGenerator
{
    class keyGeneratorClass
    {
        public string getProductID()
        {
            string str1 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            StringBuilder sb = new StringBuilder(4096);
            Random rnd = new Random();
            for (int i = 0; i < 16; i++)
            {               
                sb.Append(str1[(int)(rnd.NextDouble() * str1.Length)]);
            }
            string alpnum = sb.ToString();
            return alpnum;
        }
        public string disp()
        {
            string alp = getProductID();
            StringBuilder sb1 = new StringBuilder();
            foreach (char ch in alp)
            {

                sb1.Append(((Int32)ch).ToString("x"));
            }
            string alnm = sb1.ToString();
            string s1 = alnm.Substring(0, 4) + alnm.Substring(4, 4) + alnm.Substring(8, 4) + alnm.Substring(12, 4);
            return s1;
        }
        //public string getActivationCode()
        //{
        //    string st1 = disp();
        //    string st2 = getInstallationID();
        //    string strr1 = Convert.ToString(Convert.ToInt64(st1, 16));
        //    string strr2 = Convert.ToString(Convert.ToInt64(st2, 16));
        //    string strr3 = Convert.ToInt64(strr1 + strr2).ToString().Substring(0, 16);
        //    string st = Convert.ToString(Convert.ToInt64(strr3), 16);
        //    return st;
        //}
    }
}
