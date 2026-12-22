using System.Collections.Generic;
using NAVIUSXMLGeneratorServiceCR.DataModels;

namespace NAVIUSXMLGeneratorService
{
	public class FacturaElectronicaExportacion
	{
		public string Clave;

		public string ProveedorSistemas;

		public string CodigoActividadEmisor;

		public string NumeroConsecutivo;

		public string FechaEmision;

		public EmisorType Emisor;

		public ReceptorType Receptor;

		public string CondicionVenta;

		public string PlazoCredito;

		public List<LineaDetalle> DetalleServicio;

		public ResumenFacturaTypeE ResumenFactura;

		public InformacionReferenciaType InformacionReferencia;

		public OtrosCargosType OtrosCargos;

		public List<OtroTexto> Otros;
	}
}
