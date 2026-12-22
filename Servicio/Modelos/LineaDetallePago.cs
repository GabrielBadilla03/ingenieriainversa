namespace NAVIUSXMLGeneratorService
{
	public class LineaDetallePago
	{
		public long NumeroLinea;

		public string Detalle;

		public decimal MontoTotal;

		public decimal SubTotal;

		public Impuesto Impuesto;

		public decimal? ImpuestoNeto { get; set; }

		public decimal? MontoTotalLinea { get; set; }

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
