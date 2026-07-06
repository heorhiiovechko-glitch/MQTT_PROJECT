using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using Versatile.Common;

namespace VersatileWD2
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        static void Main()
        {
           
            if (LicenseValidity.CheckLicense())
            {
                ServiceBase[] ServicesToRun;
                ServicesToRun = new ServiceBase[] { new VersatileWD2() };
                ServiceBase.Run(ServicesToRun);
            }
            else
            {
               //@@ActionLog.Log(LicenseValidity.LocalIPAddress(), EventLog_VS.License, "WDLicenseError", "OK", "SERVICE");
            }
        }
    }
}
