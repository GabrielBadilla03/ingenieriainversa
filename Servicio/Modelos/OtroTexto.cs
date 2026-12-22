using System.Xml.Serialization;

namespace NAVIUSXMLGeneratorService
{
	public class OtroTexto
	{
		[XmlAttribute("codigo")]
		public string codigo;

		[XmlText]
		public string Value;
	}
}
