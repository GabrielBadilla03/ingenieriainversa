using System.Collections.Generic;
using System.Xml.Serialization;
using NAVIUSXMLGeneratorServiceCR.DataModels;

namespace NAVIUSXMLGeneratorService
{
	public class ReciboElectronicoPago
	{
		public string Clave;

		public string ProveedorSistemas;

		public string NumeroConsecutivo;

		public string FechaEmision;

		public EmisorType Emisor;

		public ReceptorType Receptor;

		public string CondicionVenta;

		public string CondicionVentaOtros;

		[XmlArray("DetalleServicio")]
		[XmlArrayItem("LineaDetalle")]
		public List<LineaDetallePago> DetalleServicio;

		public ResumenPago ResumenFactura;

		public InformacionReferenciaType InformacionReferencia;

		public List<OtrosCargosType> OtrosCargos;

		public List<OtroTexto> Otros;
	}
}
