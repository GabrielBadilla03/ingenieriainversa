using System.Collections.Generic;
using NAVIUSXMLGeneratorServiceCR.DataModels;

namespace NAVIUSXMLGeneratorService
{
	public class FacturaElectronica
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

		public string CondicionVentaOtros;

		public string PlazoCredito;

		public List<LineaDetalle> DetalleServicio;

		public ResumenFacturaType ResumenFactura;

		public InformacionReferenciaType InformacionReferencia;

		public List<OtrosCargosType> OtrosCargos;

		public List<OtroTexto> Otros;
	}
}
