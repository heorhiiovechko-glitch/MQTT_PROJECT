using System;
using System.Collections;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.ServiceProcess;
using Versatile.Common;

namespace VersatileGPRSScada
{

    public class VersatileGPRSScada : System.ServiceProcess.ServiceBase
    {
        /// <summary> 
        

        private System.ComponentModel.Container components = null;
        private TCPServer server = null;

        public VersatileGPRSScada()
        {
            InitializeComponent();
           //@@ActionLog.Log(TCPServer.DEFAULT_SERVER.ToString(), EventLog_VS.LocalEndpoint, "VS Initialize Completed", "OK", "SERVICE");
        }

        // The main entry point for the process
        static void Main()
        {
           // Console.WriteLine("Main started");
            if (LicenseValidity.CheckLicense() == true)
            {
                try
                {
                    ServiceController sc = new ServiceController("VersatileWD");
                    if (sc.Status != ServiceControllerStatus.Running)
                    {
                        sc.Start();
                        sc.WaitForStatus(ServiceControllerStatus.Running);
                    }
                }
                catch (Exception ec)
                {
                   //@@ActionLog.Log(TCPServer.DEFAULT_SERVER.ToString(), EventLog_VS.ServiceError, ec.Message, "ER", "SERVICE");
                }

                System.ServiceProcess.ServiceBase[] ServicesToRun;
                ServicesToRun = new System.ServiceProcess.ServiceBase[] { new VersatileGPRSScada() };
                System.ServiceProcess.ServiceBase.Run(ServicesToRun);


            }
            else
            {
               //@@ActionLog.Log(TCPServer.DEFAULT_SERVER.ToString(), EventLog_VS.License, "LicenseError", "OK", "SERVICE");
            }
            
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            this.ServiceName = "VersatileGPRSScadaTest";
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (components != null)
                {
                    components.Dispose();
                }
            }
            base.Dispose(disposing);
        }


        protected override void OnStart(string[] args)
        {
            // Create the Server Object ans Start it.
            server = new TCPServer();
            server.StartServer();
           //@@ActionLog.Log(TCPServer.DEFAULT_SERVER.ToString(), EventLog_VS.LocalEndpoint, "VS Service started", "OK", "SERVICE");
           // LicenseValidity.popunitifier("VS Service Started", "Versatile Scada");

        }

        /// <summary>
        /// Stop this service.
        /// </summary>
        protected override void OnStop()
        {
            // Stop the Server. Release it.

            server.StopServer();
            server = null;
           //@@ActionLog.Log(TCPServer.DEFAULT_SERVER.ToString(), EventLog_VS.LocalEndpoint, "VS Service  stopped", "OK", "SERVICE");
           // LicenseValidity.popunitifier("VS Service Stopped", "Versatile Scada");

        }
    }
}
