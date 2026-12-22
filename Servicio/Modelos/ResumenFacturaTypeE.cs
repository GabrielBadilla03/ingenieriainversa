using System.Collections.Generic;
using NAVIUSXMLGeneratorService.Data_Models;
using NAVIUSXMLGeneratorServiceCR.DataModels;

namespace NAVIUSXMLGeneratorService
{
	public class ResumenFacturaTypeE
	{
		public CodigoTipoMonedaType CodigoTipoMoneda;

		public decimal TotalServGravados;

		public decimal TotalServExentos;

		public decimal TotalMercanciasGravadas;

		public decimal TotalMercanciasExentas;

		public decimal TotalGravado;

		public decimal TotalExento;

		public decimal TotalVenta;

		public decimal TotalDescuentos;

		public decimal TotalVentaNeta;

		public decimal TotalImpuesto;

		public decimal TotalOtrosCargos;

		public decimal TotalComprobante;

		public List<MedioPagoType> MedioPago { get; set; }
	}
}
