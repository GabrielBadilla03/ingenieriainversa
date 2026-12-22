using System.Collections.Generic;
using NAVIUSXMLGeneratorServiceCR.DataModels;

namespace NAVIUSXMLGeneratorService
{
	public class FacturaElectronicaCompra
	{
		public string Clave;

		public string ProveedorSistemas;

		public string CodigoActividadEmisor;

		public string CodigoActividadReceptor;

		public string NumeroConsecutivo;

		public string FechaEmision;

		public EmisorType Emisor;

		public ReceptorType Receptor;

		public string CondicionVenta;

		public string PlazoCredito;

		public List<LineaDetalle> DetalleServicio;

		public ResumenFacturaTypeC ResumenFactura;

		public InformacionReferenciaType InformacionReferencia;

		public OtrosCargosType OtrosCargos;
	}
}
