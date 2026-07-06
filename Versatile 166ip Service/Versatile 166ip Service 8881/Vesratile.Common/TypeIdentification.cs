using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Data.SqlClient;
using System.IO;

namespace Versatile.Common
{
    public class TypeIdentification
    {

        public void DatabaseProcess(string Devicedata, string Remote_IpAddress, string IMEI)
        {
            try
            {
                string[] SplitDevicedata = Devicedata.Split('#');

                int ignorelength = 1;
                if (SplitDevicedata != null && string.IsNullOrEmpty(SplitDevicedata[0]) != true)
                {
                    string[] SplitResult = SplitDevicedata[0].Split(',');
                   //@@ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + SplitResult.Length.ToString()+" "+ SplitDevicedata[0].ToString(), "Ok", "SERVICE");
                    if (Devicedata.Contains("WTV") == true)
                    {
						if (Devicedata.Contains("V00004") == true)
                        {
                            Type1_Vlen type = new Type1_Vlen();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type1VL_"+IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress, false);
                        }
                        if (SplitResult.Length == (38 - ignorelength))
                        {
                            //Ttype1 
                            Type1 type = new Type1();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type1_" + IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress,false,Devicedata);
                        }
                        if (SplitResult.Length == (39 - ignorelength))
                        {
                            //Ttype1 
                            Type1 type = new Type1();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type1_" + IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress,true,Devicedata);
                        }
                        else if (SplitResult.Length == (55 - ignorelength))
                        {
                            //Type 6
                            Type6 type = new Type6();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type6_" + IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress,Devicedata);
                        }
                        else if (SplitResult.Length == (42 - ignorelength))
                        {
                            //Type 10
                            Type10 type = new Type10();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type10_" + IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress,false,Devicedata);
                        }
                        else if (SplitResult.Length == (43 - ignorelength))
                        {
                            //Type 10
                            Type10 type = new Type10();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type10_" + IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress,true,Devicedata);
                        }
                        else if (SplitResult.Length == (8 - ignorelength) || SplitResult.Length == (9 - ignorelength) || SplitResult.Length == (10 - ignorelength))
                        {
                            //Type1 //Type 6 // Type 10
                            //
                            Type_Error_1_6_10 errorPacket = new Type_Error_1_6_10();
                            errorPacket.DataType(SplitResult, Remote_IpAddress,Devicedata);

                        }
                        else
                        {
                            ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.RemoteData, "$" + Devicedata, "Ok", IMEI + "_MismatchType");
                        }
                    }
                    else if (Devicedata.Contains("WTN") == true || Devicedata.Contains("WTP") == true || Devicedata.Contains("WTC") == true)
                    {
						if (Devicedata.Contains("N00004") == true || Devicedata.Contains("P00004") == true)
                        {
                            Type2_Vlength type = new Type2_Vlength();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type2VL_" + IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress, false);
                        }
                        if (SplitResult.Length == (31 - ignorelength) || SplitResult.Length == (32 - ignorelength))
                        {
                            //Type 2
                            Type2 type = new Type2();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type2_" + IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress,Devicedata);
                        }
                        else if (SplitResult.Length == (34 - ignorelength))
                        {
                            //Type 4
                            Type4 type = new Type4();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type4_" + IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress,Devicedata);
                        }
                        else if (SplitResult.Length == (8 - ignorelength) || SplitResult.Length == (10 - ignorelength))
                        {
                            //Type2 //Type 4 
                            Type_Error_2_4 errorPacket = new Type_Error_2_4();
                            errorPacket.DataType(SplitResult, Remote_IpAddress,Devicedata);
                        }
                        else
                        {
                            ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.RemoteData, "$" + Devicedata, "Ok", IMEI + "_MismatchType");
                        }
                    }
                    else if (Devicedata.Contains("WTM") == true)
                    {
                        if (SplitResult.Length == (57 - ignorelength))
                        {
                            //Type 3
                            Type3 type = new Type3();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type3_" + IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress,Devicedata);
                        }
                        else if (SplitResult.Length == (8 - ignorelength) || SplitResult.Length == (10 - ignorelength))
                        {
                            //Type 3
                            Type3 type = new Type3();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type3_" + IMEI);
                            type.DataType(SplitResult, true, Remote_IpAddress,Devicedata);
                        }
                        else
                        {
                            ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.RemoteData, "$" + Devicedata, "Ok", IMEI + "_MismatchType");
                        }
                    }
                    else if (Devicedata.Contains("WTD") == true)
                    {
                        if (SplitResult.Length == (78 - ignorelength))
                        {
                            //Type 9
                            Type9 type = new Type9();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type9_" + IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress, Devicedata);
                        }
                        else if(SplitResult.Length == (67 - ignorelength))
                        {
                            //Type 7
                            Type7 type = new Type7();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type7_" + IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress,Devicedata);
                        }
                        else if (SplitResult.Length == (64 - ignorelength))
                        {
                            //Type 8
                            Type8 type = new Type8();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type8_" + IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress,Devicedata);
                        }
                        else if (SplitResult.Length == (8 - ignorelength) || SplitResult.Length == (10 - ignorelength))
                        {
                            //Type 7// Type 8
                            //Type3 type = new Type3();
                            //type.DataType(SplitResult, true, Remote_IpAddress);
                            Type_Error_7_8 errorPacket = new Type_Error_7_8();
                            errorPacket.DataType(SplitResult, Remote_IpAddress,Devicedata);
                        }
                        else
                        {
                            ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.RemoteData, "$" + Devicedata, "Ok", IMEI + "_MismatchType");
                        }
                    }
                    else if (Devicedata.Contains("WTE") == true)
                    {
                        if (SplitResult.Length == (38 - ignorelength))
                        {
                            //Type 5
                            Type5 type = new Type5();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type5_" + IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress,Devicedata);
                        }
                        else if (SplitResult.Length == (8 - ignorelength) || SplitResult.Length == (10 - ignorelength))
                        {
                            //Type 5
                            Type5 type = new Type5();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type5_" + IMEI);
                            type.DataType(SplitResult, true, Remote_IpAddress,Devicedata);
                        }
                        else
                        {
                            ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.RemoteData, "$" + Devicedata, "Ok", IMEI + "_MismatchType");
                        }
                    }
                    else if (Devicedata.Contains("WTS") == true) // Type 11
                    {
                        if (SplitResult.Length == (88 - ignorelength) || SplitResult.Length > 80)
                        {
                            //Type 11
                            Type11 type = new Type11();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type11_" + IMEI);
                            type.DataType(SplitResult, false, Remote_IpAddress, Devicedata);
                        }
                        else if (SplitResult.Length == (8 - ignorelength) || SplitResult.Length == (10 - ignorelength))
                        {
                            //Type 11
                            Type5 type = new Type5();
                           ActionLog.Log(Remote_IpAddress.ToString(), EventLog_VS.RemoteData, "$" + Devicedata, "Ok", "Type11_" + IMEI);
                            type.DataType(SplitResult, true, Remote_IpAddress, Devicedata);
                        }
                        else
                        {
                           //@@ActionLog.Log(Remote_IpAddress.ToString(), EventLog_db.RemoteData, "$" + Devicedata, "Ok", IMEI + "_MismatchType");
                        }
                    }  //Type 5
                    else
                    {
                        //ActionLog_db.Log(Remote_IpAddress.ToString(), EventLog_db.RemoteData, "$" + Devicedata, "Ok", IMEI + "_ErrorData");
                    }


                }




            }
            catch (Exception ec)
            {
                ErrorLog_db.Log_Exception(ec, "DatabaseProcess : " + Devicedata);
            }

        }
       

    }





}

