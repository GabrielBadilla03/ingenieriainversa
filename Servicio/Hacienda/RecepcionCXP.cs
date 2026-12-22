using System;
using Newtonsoft.Json;

namespace NAVIUSXMLGeneratorServiceCR
{
	public class RecepcionCXP
	{
		public class Emisor
		{
			[JsonProperty("tipoIdentificacion")]
			public string tipoIdentificacion { get; set; }

			[JsonProperty("numeroIdentificacion")]
			public string numeroIdentificacion { get; set; }
		}

		public class Receptor
		{
			[JsonProperty("tipoIdentificacion")]
			public string RtipoIdentificacion { get; set; }

			[JsonProperty("numeroIdentificacion")]
			public string RnumeroIdentificacion { get; set; }
		}

		[JsonProperty("clave")]
		public string Clave { get; set; }

		[JsonProperty("fecha")]
		public DateTime fecha { get; set; }

		[JsonProperty("comprobanteXml")]
		public string comprobanteXml { get; set; }

		[JsonProperty("callbackUrl")]
		public string callbackurl { get; set; }

		[JsonProperty("consecutivoReceptor")]
		public string consecutivoReceptor { get; set; }
	}
}
