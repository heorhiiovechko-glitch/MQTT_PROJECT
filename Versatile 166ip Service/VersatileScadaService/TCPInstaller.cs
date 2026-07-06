using System;
using System.Collections;
using System.ComponentModel;
using System.Configuration.Install;

namespace VersatileGPRSScada
{
	/// <summary>
	/// Summary description for TCPInstaller.
	/// </summary>
	[RunInstaller(true)]
	public class TCPInstaller : System.Configuration.Install.Installer
	{
		private System.ServiceProcess.ServiceProcessInstaller VersatileGPRSScadaProcessInstaller;
		private System.ServiceProcess.ServiceInstaller VersatileGPRSScadaInstaller;
		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.Container components = null;

		public TCPInstaller()
		{
			// This call is required by the Designer.
			InitializeComponent();

			// TODO: Add any initialization after the InitializeComponent call
		}

		/// <summary> 
		/// Clean up any resources being used.
		/// </summary>
		protected override void Dispose( bool disposing )
		{
			if( disposing )
			{
				if(components != null)
				{
					components.Dispose();
				}
			}
			base.Dispose( disposing );
		}


		#region Component Designer generated code
		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
            this.VersatileGPRSScadaProcessInstaller = new System.ServiceProcess.ServiceProcessInstaller();
            this.VersatileGPRSScadaInstaller = new System.ServiceProcess.ServiceInstaller();
            // 
            // VersatileGPRSScadaProcessInstaller
            // 
            this.VersatileGPRSScadaProcessInstaller.Account = System.ServiceProcess.ServiceAccount.LocalSystem;
            this.VersatileGPRSScadaProcessInstaller.Password = null;
            this.VersatileGPRSScadaProcessInstaller.Username = null;
            this.VersatileGPRSScadaProcessInstaller.AfterInstall += new System.Configuration.Install.InstallEventHandler(this.VersatileGPRSScadaProcessInstaller_AfterInstall);
            // 
            // VersatileGPRSScadaInstaller
            // 
            this.VersatileGPRSScadaInstaller.DisplayName = "VersatileGPRSScadaServiceTest";
            this.VersatileGPRSScadaInstaller.ServiceName = "VersatileGPRSScadaTest";
            this.VersatileGPRSScadaInstaller.StartType = System.ServiceProcess.ServiceStartMode.Automatic;
            // 
            // TCPInstaller
            // 
            this.Installers.AddRange(new System.Configuration.Install.Installer[] {
            this.VersatileGPRSScadaProcessInstaller,
            this.VersatileGPRSScadaInstaller});

		}
		#endregion

        private void VersatileGPRSScadaProcessInstaller_AfterInstall(object sender, InstallEventArgs e)
        {

        }
	}
}
