using System.ServiceProcess;

namespace NAVIUSXMLGeneratorService
{
	internal static class Program
	{
		private static void Main()
		{
			ServiceBase[] ServicesToRun = new ServiceBase[1]
			{
				new NAVIUSXMLFECR()
			};
			ServiceBase.Run(ServicesToRun);
		}
	}
}
