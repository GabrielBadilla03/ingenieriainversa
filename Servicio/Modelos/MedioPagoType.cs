using System.Xml.Serialization;

namespace NAVIUSXMLGeneratorService.Data_Models
{
	public class MedioPagoType
	{
		[XmlElement(Order = 1)]
		public string TipoMedioPago { get; set; }

		[XmlElement(Order = 2)]
		public string MedioPagoOtros { get; set; }

		[XmlElement(Order = 3)]
		public decimal TotalMedioPago { get; set; }
	}
}
