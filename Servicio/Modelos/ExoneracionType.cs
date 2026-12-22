using System.Xml.Serialization;

namespace NAVIUSXMLGeneratorService
{
	public class ExoneracionType
	{
		[XmlElement(Order = 1)]
		public string TipoDocumentoEX1;

		[XmlElement(Order = 2)]
		public string TipoDocumentoOTRO;

		[XmlElement(Order = 3)]
		public string NumeroDocumento;

		[XmlElement(Order = 4)]
		public string Articulo;

		[XmlElement(Order = 5)]
		public string Inciso;

		[XmlElement(Order = 6)]
		public string NombreInstitucion;

		[XmlElement(Order = 7)]
		public string NombreInstitucionOtros;

		[XmlElement(Order = 8)]
		public string FechaEmisionEX;

		[XmlElement(Order = 9)]
		public int TarifaExonerada;

		[XmlElement(Order = 10)]
		public decimal MontoExoneracion;
	}
}
