using System.Xml.Serialization;

namespace NAVIUSXMLGeneratorService
{
	public class EmisorType
	{
		[XmlElement(Order = 1)]
		public string Nombre;

		[XmlElement(Order = 2)]
		public IdentificacionType Identificacion;

		[XmlElement(Order = 3)]
		public string Registrofiscal8707;

		[XmlElement(Order = 4)]
		public string NombreComercial;

		[XmlElement(Order = 5)]
		public UbicacionType Ubicacion;

		[XmlElement(Order = 6)]
		public string OtrasSenasExtranjero;

		[XmlElement(Order = 7)]
		public TelefonoType Telefono;

		[XmlElement(Order = 8)]
		public string CorreoElectronico;
	}
}
