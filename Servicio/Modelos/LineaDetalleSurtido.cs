using System.Xml.Serialization;
using NAVIUSXMLGeneratorServiceCR;

namespace NAVIUSXMLGeneratorService
{
	public class LineaDetalleSurtido
	{
		[XmlElement(Order = 1)]
		public string CodigoCABYSSurtido;

		[XmlElement(Order = 2)]
		public CodigoComercialSurtido CodigoComercialSurtido;

		[XmlElement(Order = 3)]
		public decimal CantidadSurtido;

		[XmlElement(Order = 4)]
		public string UnidadMedidaSurtido;

		[XmlElement(Order = 5)]
		public string UnidadMedidaComercialSurtido;

		[XmlElement(Order = 6)]
		public string DetalleSurtido;

		[XmlElement(Order = 7)]
		public decimal PrecioUnitarioSurtido;

		[XmlElement(Order = 8)]
		public decimal MontoTotalSurtido;

		[XmlElement(Order = 9)]
		public DescuentoSurtido DescuentoSurtido;

		[XmlElement(Order = 10)]
		public decimal SubTotalSurtido;

		[XmlElement(Order = 13)]
		public ImpuestoSurtido ImpuestoSurtido;

		[XmlElement(Order = 11)]
		public decimal? IVACobradoFabricaSurtido { get; set; }

		[XmlElement(Order = 12)]
		public decimal? BaseImponibleSurtido { get; set; }

		public bool ShouldSerializeIVACobradoFabricaSurtido()
		{
			return IVACobradoFabricaSurtido.HasValue;
		}

		public bool ShouldSerializeBaseImponibleSurtido()
		{
			return BaseImponibleSurtido.HasValue;
		}
	}
}
