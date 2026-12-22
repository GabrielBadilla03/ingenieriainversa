using System.Collections.Generic;
using System.Xml.Serialization;
using NAVIUSXMLGeneratorServiceCR.DataModels;

namespace NAVIUSXMLGeneratorService
{
	public class LineaDetalleExportacion
	{
		[XmlElement(Order = 1)]
		public long NumeroLinea;

		[XmlElement(Order = 2)]
		[XmlElement(Order = 3)]
		public string CodigoCABYS;

		[XmlElement(Order = 4)]
		public CodigoComercialType CodigoComercial;

		[XmlElement(Order = 5)]
		public decimal Cantidad;

		[XmlElement(Order = 6)]
		public string UnidadMedida;

		[XmlElement(Order = 7)]
		public string TipoTransaccion;

		[XmlElement(Order = 8)]
		public string UnidadMedidaComercial;

		[XmlElement(Order = 9)]
		public string Detalle;

		[XmlElement(Order = 10)]
		public string NumeroVINoSerie;

		[XmlElement(Order = 11)]
		public string RegistroMedicamento;

		[XmlElement(Order = 12)]
		public string FormaFarmaceutica;

		[XmlElement(Order = 14)]
		public decimal PrecioUnitario;

		[XmlElement(Order = 15)]
		public decimal MontoTotal;

		[XmlElement(Order = 16)]
		public Descuento Descuento;

		[XmlElement(Order = 17)]
		public decimal SubTotal;

		[XmlElement(Order = 20)]
		public Impuesto Impuesto;

		[XmlElement(Order = 24)]
		public string PartidaArancelaria;

		[XmlArray("DetalleSurtido", Order = 13)]
		[XmlArrayItem("LineaDetalleSurtido")]
		public List<LineaDetalleSurtido> DetalleSurtido { get; set; }

		[XmlElement(Order = 18)]
		public decimal? IVACobradoFabrica { get; set; }

		[XmlElement(Order = 19)]
		public decimal? BaseImponible { get; set; }

		[XmlElement(Order = 21)]
		public decimal? ImpuestoAsumidoEmisorFabrica { get; set; }

		[XmlElement(Order = 22)]
		public decimal? ImpuestoNeto { get; set; }

		[XmlElement(Order = 23)]
		public decimal? MontoTotalLinea { get; set; }

		public bool ShouldSerializeIVACobradoFabrica()
		{
			return IVACobradoFabrica.HasValue;
		}

		public bool ShouldSerializeBaseImponible()
		{
			return BaseImponible.HasValue;
		}

		public bool ShouldSerializeImpuestoAsumidoEmisorFabrica()
		{
			return ImpuestoAsumidoEmisorFabrica.HasValue;
		}

		public bool ShouldSerializeImpuestoNeto()
		{
			return ImpuestoNeto.HasValue;
		}

		public bool ShouldSerializeMontoTotalLineao()
		{
			return MontoTotalLinea.HasValue;
		}
	}
}
