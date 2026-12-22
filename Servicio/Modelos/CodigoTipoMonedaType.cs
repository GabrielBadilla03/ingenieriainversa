using System.Xml.Serialization;

namespace NAVIUSXMLGeneratorServiceCR.DataModels
{
	public class CodigoTipoMonedaType
	{
		[XmlElement(Order = 1)]
		public string CodigoMoneda { get; set; }

		[XmlElement(Order = 2)]
		public decimal TipoCambio { get; set; }
	}
}
