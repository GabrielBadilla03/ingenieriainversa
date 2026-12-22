using System.Xml.Serialization;

namespace NAVIUSXMLGeneratorService
{
	public class Impuesto
	{
		[XmlElement(Order = 1)]
		public string Codigo;

		[XmlElement(Order = 2)]
		public string CodigoImpuestoOTRO;

		[XmlElement(Order = 3)]
		public string CodigoTarifaIVA;

		[XmlElement(Order = 6)]
		public decimal Monto;

		[XmlElement(Order = 7)]
		public ExoneracionType Exoneracion;

		[XmlElement(Order = 4)]
		public double? Tarifa { get; set; }

		[XmlElement(Order = 5)]
		public decimal? FactorCalculoIVA { get; set; }

		public bool ShouldSerializeTarifa()
		{
			return Tarifa.HasValue;
		}

		public bool ShouldSerializeFactorCalculoIVA()
		{
			return FactorCalculoIVA.HasValue;
		}
	}
}
