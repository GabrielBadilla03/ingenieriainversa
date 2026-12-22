namespace NAVIUSXMLGeneratorServiceCR
{
	public class MensajeReceptor
	{
		public string Clave;

		public string NumeroCedulaEmisor;

		public string FechaEmisionDoc;

		public string Mensaje;

		public string DetalleMensaje;

		public decimal MontoTotalImpuesto;

		public string CodigoActividad;

		public string CondicionImpuesto;

		public decimal TotalFactura;

		public string NumeroCedulaReceptor;

		public string NumeroConsecutivoReceptor;

		public decimal? MontoTotalImpuestoAcreditar { get; set; }

		public decimal? MontoTotalDeGastoAplicable { get; set; }

		public bool ShouldSerializeMontoTotalImpuestoAcreditar()
		{
			return MontoTotalImpuestoAcreditar.HasValue;
		}

		public bool ShouldSerializeMontoTotalDeGastoAplicable()
		{
			return MontoTotalDeGastoAplicable.HasValue;
		}
	}
}
