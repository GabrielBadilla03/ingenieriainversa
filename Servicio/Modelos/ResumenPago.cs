using System.Collections.Generic;
using System.Xml.Serialization;
using NAVIUSXMLGeneratorService.Data_Models;
using NAVIUSXMLGeneratorServiceCR.DataModels;

namespace NAVIUSXMLGeneratorService
{
	public class ResumenPago
	{
		[XmlElement(Order = 1)]
		public CodigoTipoMonedaType CodigoTipoMoneda { get; set; }

		[XmlElement(Order = 2)]
		public decimal TotalVenta { get; set; }

		[XmlElement(Order = 3)]
		public decimal TotalVentaNeta { get; set; }

		[XmlElement("TotalDesgloseImpuesto", Order = 4)]
		public List<TotalImpuesto> TotalDesgloseImpuesto { get; set; }

		[XmlElement(Order = 5)]
		public decimal TotalImpuesto { get; set; }

		[XmlElement(Order = 6)]
		public List<MedioPagoType> MedioPago { get; set; }

		[XmlElement(Order = 7)]
		public decimal TotalComprobante { get; set; }
	}
}
