using System.ComponentModel;
using System.Configuration.Install;
using System.ServiceProcess;

namespace NAVIUSXMLGeneratorService
{
	[RunInstaller(true)]
	public class ProjectInstaller : Installer
	{
		private IContainer components = null;

		private ServiceProcessInstaller ServiceProcessInstaller;

		private ServiceInstaller ServiceInstaller;

		public ProjectInstaller()
		{
			InitializeComponent();
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing && components != null)
			{
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		private void InitializeComponent()
		{
			ServiceProcessInstaller = new ServiceProcessInstaller();
			ServiceInstaller = new ServiceInstaller();
			ServiceProcessInstaller.Account = ServiceAccount.LocalService;
			ServiceProcessInstaller.Password = null;
			ServiceProcessInstaller.Username = null;
			ServiceInstaller.DisplayName = "NAVIUSXMLFECR";
			ServiceInstaller.ServiceName = "NAVIUSXMLFECR";
			ServiceInstaller.StartType = ServiceStartMode.Automatic;
			base.Installers.AddRange(new Installer[2] { ServiceProcessInstaller, ServiceInstaller });
		}
	}
}
