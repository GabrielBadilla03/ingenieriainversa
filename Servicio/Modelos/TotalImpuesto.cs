using System.Xml.Serialization;

namespace NAVIUSXMLGeneratorServiceCR.DataModels
{
	public class TotalImpuesto
	{
		[XmlElement("Codigo")]
		public string Codigo { get; set; }

		[XmlElement("CodigoTarifaIVA")]
		public string CodigoTarifaIVA { get; set; }

		[XmlElement("TotalMontoImpuesto")]
		public decimal TotalMontoImpuesto { get; set; }
	}
}
