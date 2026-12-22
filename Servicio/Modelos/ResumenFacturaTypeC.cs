using System.Xml.Serialization;
using NAVIUSXMLGeneratorService.Data_Models;
using NAVIUSXMLGeneratorServiceCR.DataModels;

namespace NAVIUSXMLGeneratorService
{
	public class ResumenFacturaTypeC
	{
		[XmlElement(Order = 1)]
		public CodigoTipoMonedaType CodigoTipoMoneda;

		[XmlElement(Order = 2)]
		public decimal TotalServGravados;

		[XmlElement(Order = 3)]
		public decimal TotalServExentos;

		[XmlElement(Order = 4)]
		public decimal TotalServExonerado;

		[XmlElement(Order = 6)]
		public decimal TotalMercanciasGravadas;

		[XmlElement(Order = 7)]
		public decimal TotalMercanciasExentas;

		[XmlElement(Order = 8)]
		public decimal TotalMercExonerada;

		[XmlElement(Order = 10)]
		public decimal TotalGravado;

		[XmlElement(Order = 11)]
		public decimal TotalExento;

		[XmlElement(Order = 12)]
		public decimal TotalExonerado;

		[XmlElement(Order = 14)]
		public decimal TotalVenta;

		[XmlElement(Order = 15)]
		public decimal TotalDescuentos;

		[XmlElement(Order = 16)]
		public decimal TotalVentaNeta;

		[XmlElement(Order = 17)]
		public decimal TotalImpuesto;

		[XmlElement(Order = 18)]
		public decimal TotalOtrosCargos;

		[XmlElement(Order = 20)]
		public decimal TotalComprobante;

		[XmlElement(Order = 5)]
		public decimal? TotalServNoSujeto { get; set; }

		[XmlElement(Order = 9)]
		public decimal? TotalMercNoSujeta { get; set; }

		[XmlElement(Order = 13)]
		public decimal? TotalNoSujeto { get; set; }

		[XmlElement("MedioPago", Order = 19)]
		public MedioPagoType MedioPago { get; set; }

		public bool ShouldSerializeTotalServNoSujeto()
		{
			return TotalServNoSujeto.HasValue;
		}

		public bool ShouldSerializeTotalMercNoSujeta()
		{
			return TotalMercNoSujeta.HasValue;
		}

		public bool ShouldSerializeTotalNoSujeto()
		{
			return TotalNoSujeto.HasValue;
		}
	}
}
