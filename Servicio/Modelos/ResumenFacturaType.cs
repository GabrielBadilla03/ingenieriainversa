using System.Collections.Generic;
using System.Xml.Serialization;
using NAVIUSXMLGeneratorService.Data_Models;
using NAVIUSXMLGeneratorServiceCR.DataModels;

namespace NAVIUSXMLGeneratorService
{
	public class ResumenFacturaType
	{
		[XmlElement(Order = 1)]
		public CodigoTipoMonedaType CodigoTipoMoneda { get; set; }

		[XmlElement(Order = 2)]
		public decimal TotalServGravados { get; set; }

		[XmlElement(Order = 3)]
		public decimal TotalServExentos { get; set; }

		[XmlElement(Order = 4)]
		public decimal TotalServExonerado { get; set; }

		[XmlElement(Order = 5)]
		public decimal TotalServNoSujeto { get; set; }

		[XmlElement(Order = 6)]
		public decimal TotalMercanciasGravadas { get; set; }

		[XmlElement(Order = 7)]
		public decimal TotalMercanciasExentas { get; set; }

		[XmlElement(Order = 8)]
		public decimal TotalMercExonerada { get; set; }

		[XmlElement(Order = 9)]
		public decimal TotalMercNoSujeta { get; set; }

		[XmlElement(Order = 10)]
		public decimal TotalGravado { get; set; }

		[XmlElement(Order = 11)]
		public decimal TotalExento { get; set; }

		[XmlElement(Order = 12)]
		public decimal TotalExonerado { get; set; }

		[XmlElement(Order = 13)]
		public decimal TotalNoSujeto { get; set; }

		[XmlElement(Order = 14)]
		public decimal TotalVenta { get; set; }

		[XmlElement(Order = 15)]
		public decimal TotalDescuentos { get; set; }

		[XmlElement(Order = 16)]
		public decimal TotalVentaNeta { get; set; }

		[XmlElement("TotalDesgloseImpuesto", Order = 17)]
		public List<TotalImpuesto> TotalDesgloseImpuesto { get; set; }

		[XmlElement(Order = 18)]
		public decimal TotalImpuesto { get; set; }

		[XmlElement(Order = 19)]
		public decimal TotalImpAsumEmisorFabrica { get; set; }

		[XmlElement(Order = 20)]
		public decimal TotalIVADevuelto { get; set; }

		[XmlElement(Order = 21)]
		public decimal TotalOtrosCargos { get; set; }

		[XmlElement(Order = 22)]
		public List<MedioPagoType> MedioPago { get; set; }

		[XmlElement(Order = 23)]
		public decimal TotalComprobante { get; set; }
	}
}
