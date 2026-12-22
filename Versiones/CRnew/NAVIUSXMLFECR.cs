using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Formatting;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Serialization;
using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.Shared;
using FirmaXadesNet;
using FirmaXadesNet.Crypto;
using FirmaXadesNet.Signature;
using FirmaXadesNet.Signature.Parameters;
using NAVIUSXMLGeneratorService.Data_Models;
using NAVIUSXMLGeneratorServiceCR;
using NAVIUSXMLGeneratorServiceCR.DataModels;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oracle.DataAccess.Client;

namespace NAVIUSXMLGeneratorService
{
	public class NAVIUSXMLFECR : ServiceBase
	{
		private FacturaElectronica FE;

		private ReciboElectronicoPago PE;

		private TiqueteElectronico TE;

		private NotaCreditoElectronica NC;

		private NotaDebitoElectronica ND;

		private FacturaElectronicaCompra FC;

		private FacturaElectronicaExportacion FEE;

		private EmisorType Emisor;

		private ReceptorType Receptor;

		private IdentificacionType Identificacion;

		private UbicacionType Ubicacion;

		private TelefonoType Telefono;

		private FaxType Fax;

		private DetalleServicioType DetalleServicio;

		private LineaDetalle LineaDetalle;

		private LineaDetallePago LineaDetallePago;

		private CodigoComercialType CodigoComercial;

		private Impuesto Impuesto;

		private ExoneracionType Exoneracion;

		private ResumenFacturaType ResumenFactura;

		private ResumenPago Resumenpago;

		private InformacionReferenciaType InformacionReferencia;

		private NormativaType Normativa;

		private OtroTexto Otros;

		private MedioPagoType Medios;

		private CodigoQR codigoQR;

		private int Xpos = 0;

		private HttpClient _apiClient;

		private string JWT = string.Empty;

		private string workDir = string.Empty;

		private string vEstado = "";

		private System.Timers.Timer mytimer;

		private System.Timers.Timer estadoH;

		private System.Timers.Timer LogOutH;

		public string[,] tokens;

		public string[,] CORREOS;

		public int CIAS = 0;

		public int xCorreos = 0;

		public bool enviando = false;

		public bool consultando = false;

		public bool reimprimiendo = false;

		public bool enviandocxp = false;

		public bool reEnviandoFac = false;

		public bool imprimiendo = false;

		private IContainer components = null;

		private BackgroundWorker BackgroundWorker;

		private System.Windows.Forms.Timer timer1;

		public NAVIUSXMLFECR()
		{
			InitializeComponent();
			codigoQR = new CodigoQR();
			mytimer = new System.Timers.Timer();
			estadoH = new System.Timers.Timer();
			LogOutH = new System.Timers.Timer();
		}

		public void WriteMessageOnLog(string msg)
		{
			try
			{
				string text = ConfigurationManager.AppSettings["Ruta_Bitacora"].ToString();
				if (!Directory.Exists(text))
				{
					Directory.CreateDirectory(text);
				}
				text = Path.Combine(text, DateTime.Now.ToString("yyyy'-'MM'-'dd") + ".log");
				using (StreamWriter streamWriter = new StreamWriter(text, append: true))
				{
					streamWriter.WriteLine(DateTime.Now.ToString() + "    " + msg);
					streamWriter.Flush();
				}
				bool flag = Convert.ToBoolean(ConfigurationManager.AppSettings["WindowsEventLog"]);
			}
			catch (Exception)
			{
			}
		}

		private void ConsultaXML(object sender, ElapsedEventArgs e)
		{
			if (!consultando)
			{
				Consultar();
			}
		}

		private async void Consultar()
		{
			string pCia = "";
			try
			{
				if (consultando)
				{
					return;
				}
				consultando = true;
				WriteMessageOnLog(" CONSULTANDO ");
				DateTime.Now.ToString("yyyy-MM-dd");
				workDir = ConfigurationManager.AppSettings["XMLFilesOutputPath"].ToString();
				if (!Directory.Exists(workDir))
				{
					Directory.CreateDirectory(workDir);
				}
				OracleConnection oraConn = new OracleConnection();
				try
				{
					oraConn.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oraConn.Open();
					WriteMessageOnLog("Sesion ORACLE Client establecida Consulta.");
					for (int i = 1; i <= 10; i++)
					{
						string docType = "0" + i;
						if (i >= 10)
						{
							docType = i.ToString();
						}
						string sqlQry = "SELECT CIA, CLAVE, NUMEROCONSECUTIVO, \r\n                               FECHAEMISION, EMISOR_NOMBRE, EMISOR_ID_TIPO, \r\n                               EMISOR_ID_NUMERO, EMISOR_NOMBRECOMERCIAL, EMISOR_UBIC_PROVINCIA, \r\n                               EMISOR_UBIC_CANTON, EMISOR_UBIC_DISTRITO, EMISOR_UBIC_BARRIO, \r\n                               EMISOR_UBIC_OTRASSENAS, EMISOR_TEL_CODIGOPAIS, EMISOR_TEL_NUMTELEFONO, \r\n                               EMISOR_FAX_CODIGOPAIS, EMISOR_FAX_NUMTELEFONO, EMISOR_CORREOELECTRONICO, \r\n                               RECEPTOR_NOMBRE, RECEPTOR_ID_TIPO, RECEPTOR_ID_NUMERO, \r\n                               RECEPTOR_IDEXTRANJERO, RECEPTOR_NOMBRECOMERCIAL, RECEPTOR_UBIC_PROVINCIA, \r\n                               RECEPTOR_UBIC_CANTON, RECEPTOR_UBIC_DISTRITO, RECEPTOR_UBIC_BARRIO, \r\n                               RECEPTOR_UBIC_OTRASSENAS, RECEPTOR_TEL_CODIGOPAIS, RECEPTOR_TEL_NUMTELEFONO, \r\n                               RECEPTOR_FAX_CODIGOPAIS, RECEPTOR_FAX_NUMTELEFONO, RECEPTOR_CORREOELECTRONICO, \r\n                               CONDICIONVENTA, NVL(PLAZOCREDITO,0) PLAZOCREDITO, CODIGOMONEDA, \r\n                               TIPOCAMBIO, NVL(TOTALSERVGRAVADOS, 0) TOTALSERVGRAVADOS, NVL(TOTALSERVEXENTOS, 0) TOTALSERVEXENTOS, \r\n                               NVL(TOTALMERCANCIASGRAVADAS, 0) TOTALMERCANCIASGRAVADAS, NVL(TOTALMERCANCIASEXENTAS, 0) TOTALMERCANCIASEXENTAS, NVL(TOTALGRAVADO, 0) TOTALGRAVADO, \r\n                               NVL(TOTALEXENTO, 0) TOTALEXENTO, NVL(TOTALVENTA, 0) TOTALVENTA, NVL(TOTALDESCUENTOS, 0) TOTALDESCUENTOS, \r\n                               NVL(TOTALVENTANETA, 0) TOTALVENTANETA, NVL(TOTALCOMPROBANTE, 0) TOTALCOMPROBANTE, INFOREF_TIPODOC, \r\n                               INFOREF_NUMERO, INFOREF_FECHAEMISION, INFOREF_CODIGO, \r\n                               INFOREF_RAZON, NORMAVIGENTE_NUMRESOLUCION, NORMAVIGENTE_FECHARESOLUCION, \r\n                               DOCUMENTO, ESTADO, NVL(TOTALIMPUESTO,0) TOTALIMPUESTO, \r\n                               IMPRESO, MENSAJE_HACIENDA, ESTADO_CLIENTE, \r\n                               INFOREF_DOC, TIPODOC, C.CERTIFICADO,C.PIN_CERTIFICADO,C.CONTRA_HACIENDA,C.USUARIO_HACIENDA,OBSERVACION,C.PROD FROM VENDOCENCFED,GEN_COMPANIA C WHERE  C.COD_CIA=VENDOCENCFED.CIA AND SUBSTR(NumeroConsecutivo, 9, 2) = '" + docType + "' AND ESTADO IN ('E','O') AND rownum <=25  order by clave";
						OracleCommand oraCommFE = oraConn.CreateCommand();
						oraCommFE.CommandText = sqlQry;
						OracleDataReader oraReader = oraCommFE.ExecuteReader();
						new XmlDocument();
						Recepcion recepcion = new Recepcion();
						Recepcion.Emisor emisor = new Recepcion.Emisor();
						Recepcion.Receptor receptor = new Recepcion.Receptor();
						while (oraReader.Read())
						{
							await Task.Run(delegate
							{
								string text = "";
								string text2 = "";
								pCia = oraReader["CIA"].ToString();
								text = oraReader["RECEPTOR_CORREOELECTRONICO"].ToString();
								text2 = oraReader["EMISOR_CORREOELECTRONICO"].ToString();
								string text3 = oraReader["CERTIFICADO"].ToString();
								string text4 = oraReader["PIN_CERTIFICADO"].ToString();
								string pUsuario = oraReader["USUARIO_HACIENDA"].ToString();
								string pPassword = oraReader["CONTRA_HACIENDA"].ToString();
								string pProd = oraReader["PROD"].ToString();
								recepcion.Clave = oraReader["CLAVE"].ToString();
								recepcion.fecha = DateTime.Now;
								recepcion.callbackurl = ConfigurationManager.AppSettings["CallBackURL"].ToString();
								vEstado = "";
								actualiza_estado(recepcion.Clave, "C", "", "", oraConn);
								ConsultaH(recepcion, emisor, receptor, text2, text, pCia, pUsuario, pPassword, pProd, oraConn);
							});
						}
						oraReader.Close();
					}
					oraConn.Close();
				}
				finally
				{
					if (oraConn != null)
					{
						((IDisposable)oraConn).Dispose();
					}
				}
				consultando = false;
			}
			catch (Exception ex)
			{
				Exception ex2 = ex;
				consultando = false;
				WriteMessageOnLog("ERROR EN Consultar: " + ex2.Message);
			}
		}

		public void actualiza_estado(string pClave, string pEstado, string pMensaje, string pIndEstado, OracleConnection OC)
		{
			string text = "";
			try
			{
				using (OracleConnection oracleConnection = new OracleConnection())
				{
					oracleConnection.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oracleConnection.Open();
					if (oracleConnection.State == ConnectionState.Closed)
					{
						oracleConnection.Open();
					}
					text = "UPDATE VENDOCENCFED set estado='" + pEstado + "',MENSAJE_HACIENDA=:pMensaje,ESTADO_HACIENDA='" + pIndEstado + "' where clave='" + pClave + "'";
					OracleCommand oracleCommand = new OracleCommand();
					oracleCommand.Connection = oracleConnection;
					oracleCommand.CommandText = text;
					if (pMensaje.Length > 3000)
					{
						oracleCommand.Parameters.Add("pMensaje", OracleDbType.Varchar2).Value = pMensaje.Substring(0, 3000);
					}
					else
					{
						oracleCommand.Parameters.Add("pMensaje", OracleDbType.Varchar2).Value = pMensaje;
					}
					oracleCommand.ExecuteNonQuery();
					oracleConnection.Close();
				}
			}
			catch (Exception ex)
			{
				WriteMessageOnLog("Error al actualizar estado. " + ex.Message);
			}
		}

		private async void Ejecutar()
		{
			try
			{
				WriteMessageOnLog(" GENERANDO XML ");
				DateTime.Now.ToString("yyyy-MM-dd");
				workDir = ConfigurationManager.AppSettings["XMLFilesOutputPath"].ToString();
				if (!Directory.Exists(workDir))
				{
					Directory.CreateDirectory(workDir);
				}
				OracleConnection oraConn = new OracleConnection();
				try
				{
					enviando = true;
					oraConn.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oraConn.Open();
					for (int i = 1; i <= 10; i++)
					{
						string docType = "0" + i;
						if (i >= 10)
						{
							docType = i.ToString();
						}
						string sqlQry = "SELECT CIA, CLAVE, NUMEROCONSECUTIVO, FECHAEMISION, EMISOR_NOMBRE, EMISOR_ID_TIPO, \r\n                               EMISOR_ID_NUMERO, EMISOR_NOMBRECOMERCIAL, EMISOR_UBIC_PROVINCIA, \r\n                               EMISOR_UBIC_CANTON, EMISOR_UBIC_DISTRITO, EMISOR_UBIC_BARRIO, \r\n                               EMISOR_UBIC_OTRASSENAS, EMISOR_TEL_CODIGOPAIS, EMISOR_TEL_NUMTELEFONO, \r\n                               EMISOR_FAX_CODIGOPAIS, EMISOR_FAX_NUMTELEFONO, EMISOR_CORREOELECTRONICO, \r\n                               RECEPTOR_NOMBRE, RECEPTOR_ID_TIPO, RECEPTOR_ID_NUMERO, \r\n                               RECEPTOR_IDEXTRANJERO, RECEPTOR_NOMBRECOMERCIAL, RECEPTOR_UBIC_PROVINCIA, \r\n                               RECEPTOR_UBIC_CANTON, RECEPTOR_UBIC_DISTRITO, RECEPTOR_UBIC_BARRIO, \r\n                               RECEPTOR_UBIC_OTRASSENAS, RECEPTOR_TEL_CODIGOPAIS, RECEPTOR_TEL_NUMTELEFONO, \r\n                               RECEPTOR_FAX_CODIGOPAIS, RECEPTOR_FAX_NUMTELEFONO, RECEPTOR_CORREOELECTRONICO, \r\n                               CONDICIONVENTA, NVL(PLAZOCREDITO,0) PLAZOCREDITO, CODIGOMONEDA, \r\n                               NVL(TIPOCAMBIO,1) TIPOCAMBIO, NVL(TOTALSERVGRAVADOS, 0) TOTALSERVGRAVADOS, NVL(TOTALSERVEXENTOS, 0) TOTALSERVEXENTOS, \r\n                               NVL(TOTALMERCANCIASGRAVADAS, 0) TOTALMERCANCIASGRAVADAS, NVL(TOTALMERCANCIASEXENTAS, 0) TOTALMERCANCIASEXENTAS, NVL(TOTALGRAVADO, 0) TOTALGRAVADO, \r\n                               NVL(TOTALEXENTO, 0) TOTALEXENTO, NVL(TOTALVENTA, 0) TOTALVENTA, NVL(trunc(TOTALDESCUENTOS,5), 0) TOTALDESCUENTOS, \r\n                               NVL(TOTALVENTANETA, 0) TOTALVENTANETA, NVL(TOTALCOMPROBANTE, 0) TOTALCOMPROBANTE, INFOREF_TIPODOC, \r\n                               INFOREF_NUMERO, INFOREF_FECHAEMISION, INFOREF_CODIGO, \r\n                               INFOREF_RAZON, NORMAVIGENTE_NUMRESOLUCION, NORMAVIGENTE_FECHARESOLUCION, \r\n                               DOCUMENTO, ESTADO, NVL(TOTALIMPUESTO,0) TOTALIMPUESTO, \r\n                               EXPORTADO, MENSAJE_HACIENDA, ESTADO_CLIENTE, \r\n                               INFOREF_DOC, TIPODOC,OBSERVACION, CERTIFICADO,PIN_CERTIFICADO,CONTRA_HACIENDA,USUARIO_HACIENDA,PROD,COD_ACTIVIDAD,NVL(TOTALSERVEXONERADO,0) TOTALSERVEXONERADO,\r\n                               NVL(TOTALMERCEXONERADA,0) TOTALMERCEXONERADA,NVL(TOTALEXONERADO,0) TOTALEXONERADO,NVL(TOTALIVADEVUELTO,0) TOTALIVADEVUELTO,NVL(TOTALOTROSCARGOS,0) TOTALOTROSCARGOS,\r\n                               PROVEEDOR_SISTEMAS,NVL(TOTALSERVNOSUJETO,0) TOTALSERVNOSUJETO,NVL(TOTALMERCNOSUJETA,0) TOTALMERCNOSUJETA,NVL(TOTALNOSUJETO,0) TOTALNOSUJETO,RECEPTOR_COD_ACTIVIDAD FROM ( SELECT CIA, CLAVE, NUMEROCONSECUTIVO, \r\n                               FECHAEMISION, EMISOR_NOMBRE, EMISOR_ID_TIPO, \r\n                               EMISOR_ID_NUMERO, EMISOR_NOMBRECOMERCIAL, EMISOR_UBIC_PROVINCIA, \r\n                               EMISOR_UBIC_CANTON, EMISOR_UBIC_DISTRITO, EMISOR_UBIC_BARRIO, \r\n                               EMISOR_UBIC_OTRASSENAS, EMISOR_TEL_CODIGOPAIS, EMISOR_TEL_NUMTELEFONO, \r\n                               EMISOR_FAX_CODIGOPAIS, EMISOR_FAX_NUMTELEFONO, EMISOR_CORREOELECTRONICO, \r\n                               RECEPTOR_NOMBRE, RECEPTOR_ID_TIPO, RECEPTOR_ID_NUMERO, \r\n                               RECEPTOR_IDEXTRANJERO, RECEPTOR_NOMBRECOMERCIAL, RECEPTOR_UBIC_PROVINCIA, \r\n                               RECEPTOR_UBIC_CANTON, RECEPTOR_UBIC_DISTRITO, RECEPTOR_UBIC_BARRIO, \r\n                               RECEPTOR_UBIC_OTRASSENAS, RECEPTOR_TEL_CODIGOPAIS, RECEPTOR_TEL_NUMTELEFONO, \r\n                               RECEPTOR_FAX_CODIGOPAIS, RECEPTOR_FAX_NUMTELEFONO, RECEPTOR_CORREOELECTRONICO, \r\n                               CONDICIONVENTA, NVL(PLAZOCREDITO,0) PLAZOCREDITO, CODIGOMONEDA, \r\n                               NVL(TIPOCAMBIO,1) TIPOCAMBIO, NVL(TOTALSERVGRAVADOS, 0) TOTALSERVGRAVADOS, NVL(TOTALSERVEXENTOS, 0) TOTALSERVEXENTOS, \r\n                               NVL(TOTALMERCANCIASGRAVADAS, 0) TOTALMERCANCIASGRAVADAS, NVL(TOTALMERCANCIASEXENTAS, 0) TOTALMERCANCIASEXENTAS, NVL(TOTALGRAVADO, 0) TOTALGRAVADO, \r\n                               NVL(TOTALEXENTO, 0) TOTALEXENTO, NVL(TOTALVENTA, 0) TOTALVENTA, NVL(TOTALDESCUENTOS, 0) TOTALDESCUENTOS, \r\n                               NVL(TOTALVENTANETA, 0) TOTALVENTANETA, NVL(TOTALCOMPROBANTE, 0) TOTALCOMPROBANTE, INFOREF_TIPODOC, \r\n                               INFOREF_NUMERO, INFOREF_FECHAEMISION, INFOREF_CODIGO, \r\n                               INFOREF_RAZON, NORMAVIGENTE_NUMRESOLUCION, NORMAVIGENTE_FECHARESOLUCION, \r\n                               DOCUMENTO, ESTADO, NVL(TOTALIMPUESTO,0) TOTALIMPUESTO, \r\n                               'N' EXPORTADO, MENSAJE_HACIENDA, ESTADO_CLIENTE, \r\n                               INFOREF_DOC, TIPODOC,OBSERVACION, C.CERTIFICADO,C.PIN_CERTIFICADO,C.CONTRA_HACIENDA,C.USUARIO_HACIENDA,C.PROD,\r\n                               nvl(EMISOR_COD_ACTIVIDAD, documentodigital.CodigoActividad(C.COD_CIA,VENDOCENCFED.tipo_doc,NVL(VENDOCENCFED.cod_cliente,VENDOCENCFED.COD_PROVEEDOR))) COD_ACTIVIDAD,NVL(TOTALSERVEXONERADO,0) TOTALSERVEXONERADO,\r\n                               NVL(TOTALMERCEXONERADA,0) TOTALMERCEXONERADA,NVL(TOTALEXONERADO,0) TOTALEXONERADO,NVL(TOTALIVADEVUELTO,0) TOTALIVADEVUELTO,NVL(TOTALOTROSCARGOS,0) TOTALOTROSCARGOS,PROVEEDOR_SISTEMAS,\r\n                               NVL(TOTALSERVNOSUJETO,0) TOTALSERVNOSUJETO,NVL(TOTALMERCNOSUJETA,0) TOTALMERCNOSUJETA,NVL(TOTALNOSUJETO,0) TOTALNOSUJETO,RECEPTOR_COD_ACTIVIDAD \r\n                               FROM VENDOCENCFED,GEN_COMPANIA C WHERE C.COD_CIA=VENDOCENCFED.CIA AND SUBSTR(NumeroConsecutivo, 9, 2) = '" + docType + "' AND ESTADO in ('P','G') AND EXPORTADO='S' ) WHERE rownum <=25\r\n                               UNION ALL\r\n                               SELECT CIA, CLAVE, NUMEROCONSECUTIVO,\r\n                               FECHAEMISION, EMISOR_NOMBRE, EMISOR_ID_TIPO,\r\n                               EMISOR_ID_NUMERO, EMISOR_NOMBRECOMERCIAL, EMISOR_UBIC_PROVINCIA,\r\n                               EMISOR_UBIC_CANTON, EMISOR_UBIC_DISTRITO, EMISOR_UBIC_BARRIO,\r\n                               EMISOR_UBIC_OTRASSENAS, EMISOR_TEL_CODIGOPAIS, EMISOR_TEL_NUMTELEFONO,\r\n                               EMISOR_FAX_CODIGOPAIS, EMISOR_FAX_NUMTELEFONO, EMISOR_CORREOELECTRONICO,\r\n                               RECEPTOR_NOMBRE, RECEPTOR_ID_TIPO, RECEPTOR_ID_NUMERO,\r\n                               RECEPTOR_IDEXTRANJERO, RECEPTOR_NOMBRECOMERCIAL, RECEPTOR_UBIC_PROVINCIA,\r\n                               RECEPTOR_UBIC_CANTON, RECEPTOR_UBIC_DISTRITO, RECEPTOR_UBIC_BARRIO,\r\n                               RECEPTOR_UBIC_OTRASSENAS, RECEPTOR_TEL_CODIGOPAIS, RECEPTOR_TEL_NUMTELEFONO,\r\n                               RECEPTOR_FAX_CODIGOPAIS, RECEPTOR_FAX_NUMTELEFONO, RECEPTOR_CORREOELECTRONICO,\r\n                               CONDICIONVENTA, NVL(PLAZOCREDITO,0) PLAZOCREDITO, CODIGOMONEDA,\r\n                               NVL(TIPOCAMBIO,1) TIPOCAMBIO, NVL(TOTALSERVGRAVADOS, 0) TOTALSERVGRAVADOS, NVL(TOTALSERVEXENTOS, 0) TOTALSERVEXENTOS, \r\n                               NVL(TOTALMERCANCIASGRAVADAS, 0) TOTALMERCANCIASGRAVADAS, NVL(TOTALMERCANCIASEXENTAS, 0) TOTALMERCANCIASEXENTAS, NVL(TOTALGRAVADO, 0) TOTALGRAVADO, \r\n                               NVL(TOTALEXENTO, 0) TOTALEXENTO, NVL(TOTALVENTA, 0) TOTALVENTA, NVL(TOTALDESCUENTOS, 0) TOTALDESCUENTOS, \r\n                               NVL(TOTALVENTANETA, 0) TOTALVENTANETA, NVL(TOTALCOMPROBANTE, 0) TOTALCOMPROBANTE, INFOREF_TIPODOC, \r\n                               INFOREF_NUMERO, INFOREF_FECHAEMISION, INFOREF_CODIGO, \r\n                               INFOREF_RAZON, NORMAVIGENTE_NUMRESOLUCION, NORMAVIGENTE_FECHARESOLUCION, \r\n                               DOCUMENTO, ESTADO, NVL(TOTALIMPUESTO, 0) TOTALIMPUESTO, \r\n                               EXPORTADO, MENSAJE_HACIENDA, ESTADO_CLIENTE, \r\n                               INFOREF_DOC, TIPODOC,OBSERVACION, C.CERTIFICADO,C.PIN_CERTIFICADO,C.CONTRA_HACIENDA,C.USUARIO_HACIENDA,C.PROD,\r\n                               nvl(EMISOR_COD_ACTIVIDAD, documentodigital.CodigoActividad(C.COD_CIA,VENDOCENCFED.tipo_doc,NVL(VENDOCENCFED.cod_cliente,VENDOCENCFED.COD_PROVEEDOR))) COD_ACTIVIDAD,NVL(TOTALSERVEXONERADO,0) TOTALSERVEXONERADO,\r\n                               NVL(TOTALMERCEXONERADA,0) TOTALMERCEXONERADA,NVL(TOTALEXONERADO,0) TOTALEXONERADO,NVL(TOTALIVADEVUELTO,0) TOTALIVADEVUELTO,NVL(TOTALOTROSCARGOS,0) TOTALOTROSCARGOS,PROVEEDOR_SISTEMAS\r\n                               ,NVL(TOTALSERVNOSUJETO,0) TOTALSERVNOSUJETO,NVL(TOTALMERCNOSUJETA,0) TOTALMERCNOSUJETA,NVL(TOTALNOSUJETO,0) TOTALNOSUJETO,RECEPTOR_COD_ACTIVIDAD \r\n                               FROM VENDOCENCFED,GEN_COMPANIA C WHERE C.COD_CIA = VENDOCENCFED.CIA AND SUBSTR(NumeroConsecutivo, 9, 2) = '" + docType + "' AND ESTADO = 'P' AND EXPORTADO = 'N' and rownum <=25 order by 2";
						OracleCommand oraCommFE = oraConn.CreateCommand();
						oraCommFE.CommandText = sqlQry;
						OracleDataReader oraReader = oraCommFE.ExecuteReader();
						XmlDocument xmlDoc = new XmlDocument();
						string xmlFilename = "";
						string tipo = "";
						while (oraReader.Read())
						{
							await Task.Run(delegate
							{
								string pUsuario = oraReader["USUARIO_HACIENDA"].ToString();
								string pPassword = oraReader["CONTRA_HACIENDA"].ToString();
								string pProd = oraReader["PROD"].ToString();
								string pcia = oraReader["CIA"].ToString();
								string vPIN = oraReader["PIN_CERTIFICADO"].ToString();
								string vCertificado = oraReader["CERTIFICADO"].ToString();
								string pImp = oraReader["EXPORTADO"].ToString();
								Recepcion recepcion = new Recepcion();
								Recepcion.Emisor emisor = new Recepcion.Emisor();
								Recepcion.Receptor receptor = new Recepcion.Receptor();
								switch (docType)
								{
								case "01":
									tipo = "01";
									LoadValuesToFE(oraConn, oraReader);
									recepcion.Clave = FE.Clave;
									recepcion.fecha = DateTime.Now;
									recepcion.callbackurl = ConfigurationManager.AppSettings["CallBackURL"].ToString();
									emisor.numeroIdentificacion = FE.Emisor.Identificacion.Numero;
									emisor.tipoIdentificacion = FE.Emisor.Identificacion.Tipo;
									if (FE.Receptor != null)
									{
										receptor.RnumeroIdentificacion = FE.Receptor.Identificacion.Numero;
										receptor.RtipoIdentificacion = FE.Receptor.Identificacion.Tipo;
									}
									else
									{
										receptor = null;
									}
									vEstado = "";
									break;
								case "04":
									tipo = "04";
									LoadValuesToTE(oraConn, oraReader);
									recepcion.Clave = TE.Clave;
									recepcion.fecha = DateTime.Now;
									recepcion.callbackurl = ConfigurationManager.AppSettings["CallBackURL"].ToString();
									emisor.numeroIdentificacion = TE.Emisor.Identificacion.Numero;
									emisor.tipoIdentificacion = TE.Emisor.Identificacion.Tipo;
									if (TE.Receptor != null)
									{
										receptor.RnumeroIdentificacion = TE.Receptor.Identificacion.Numero;
										receptor.RtipoIdentificacion = TE.Receptor.Identificacion.Tipo;
									}
									else
									{
										receptor = null;
									}
									break;
								case "03":
									tipo = "03";
									LoadValuesToNC(oraConn, oraReader);
									recepcion.Clave = NC.Clave;
									recepcion.fecha = DateTime.Now;
									recepcion.callbackurl = ConfigurationManager.AppSettings["CallBackURL"].ToString();
									emisor.numeroIdentificacion = NC.Emisor.Identificacion.Numero;
									emisor.tipoIdentificacion = NC.Emisor.Identificacion.Tipo;
									if (NC.Receptor != null)
									{
										receptor.RnumeroIdentificacion = NC.Receptor.Identificacion.Numero;
										receptor.RtipoIdentificacion = NC.Receptor.Identificacion.Tipo;
									}
									else
									{
										receptor = null;
									}
									vEstado = "";
									break;
								case "02":
									tipo = "02";
									LoadValuesToND(oraConn, oraReader);
									recepcion.Clave = ND.Clave;
									recepcion.fecha = DateTime.Now;
									recepcion.callbackurl = ConfigurationManager.AppSettings["CallBackURL"].ToString();
									emisor.numeroIdentificacion = ND.Emisor.Identificacion.Numero;
									emisor.tipoIdentificacion = ND.Emisor.Identificacion.Tipo;
									if (ND.Receptor != null)
									{
										receptor.RnumeroIdentificacion = ND.Receptor.Identificacion.Numero;
										receptor.RtipoIdentificacion = ND.Receptor.Identificacion.Tipo;
									}
									else
									{
										receptor = null;
									}
									break;
								case "08":
									tipo = "08";
									LoadValuesToFC(oraConn, oraReader);
									recepcion.Clave = FC.Clave;
									recepcion.fecha = DateTime.Now;
									recepcion.callbackurl = ConfigurationManager.AppSettings["CallBackURL"].ToString();
									emisor.numeroIdentificacion = FC.Emisor.Identificacion.Numero;
									emisor.tipoIdentificacion = FC.Emisor.Identificacion.Tipo;
									if (FC.Receptor != null)
									{
										receptor.RnumeroIdentificacion = FC.Receptor.Identificacion.Numero;
										receptor.RtipoIdentificacion = FC.Receptor.Identificacion.Tipo;
									}
									else
									{
										receptor = null;
									}
									break;
								case "09":
									tipo = "09";
									LoadValuesToFEE(oraConn, oraReader);
									recepcion.Clave = FEE.Clave;
									recepcion.fecha = DateTime.Now;
									recepcion.callbackurl = ConfigurationManager.AppSettings["CallBackURL"].ToString();
									emisor.numeroIdentificacion = FEE.Emisor.Identificacion.Numero;
									emisor.tipoIdentificacion = FEE.Emisor.Identificacion.Tipo;
									if (FEE.Receptor != null)
									{
										receptor.RnumeroIdentificacion = FEE.Receptor.Identificacion.Numero;
										receptor.RtipoIdentificacion = FEE.Receptor.Identificacion.Tipo;
									}
									else
									{
										receptor = null;
									}
									break;
								case "10":
									tipo = "10";
									LoadValuesToPE(oraConn, oraReader);
									recepcion.Clave = PE.Clave;
									recepcion.fecha = DateTime.Now;
									recepcion.callbackurl = ConfigurationManager.AppSettings["CallBackURL"].ToString();
									emisor.numeroIdentificacion = PE.Emisor.Identificacion.Numero;
									emisor.tipoIdentificacion = PE.Emisor.Identificacion.Tipo;
									if (PE.Receptor != null)
									{
										receptor.RnumeroIdentificacion = PE.Receptor.Identificacion.Numero;
										receptor.RtipoIdentificacion = PE.Receptor.Identificacion.Tipo;
									}
									else
									{
										receptor = null;
									}
									vEstado = "";
									break;
								}
								if (oraReader["EXPORTADO"].ToString().Equals("N"))
								{
									GenerateXML(i, recepcion.Clave, vCertificado, vPIN);
									actualiza_estado(recepcion.Clave, "G", "", "", oraConn);
									generaPDF(recepcion.Clave, tipo, pImp, oraConn);
								}
								xmlFilename = Path.Combine(workDir, recepcion.Clave + ".xml");
								if (VerifyXmlFile(xmlFilename))
								{
									xmlDoc.Load(xmlFilename);
									byte[] bytes = Encoding.UTF8.GetBytes(xmlDoc.OuterXml);
									string comprobanteXml = Convert.ToBase64String(bytes);
									recepcion.comprobanteXml = comprobanteXml;
									RequestAccessToken(recepcion, emisor, receptor, pUsuario, pPassword, pProd, pcia);
									actualiza_estado(recepcion.Clave, "E", "", "", oraConn);
								}
								else
								{
									WriteMessageOnLog("ERROR AL EN FIRMA " + recepcion.Clave);
								}
								vEstado = "";
								recepcion = null;
								emisor = null;
								receptor = null;
							});
						}
						oraReader.Close();
					}
					oraConn.Close();
				}
				finally
				{
					if (oraConn != null)
					{
						((IDisposable)oraConn).Dispose();
					}
				}
				enviando = false;
				WriteMessageOnLog("A CONSULTAR ");
				Consultar();
			}
			catch (Exception ex)
			{
				Exception ex2 = ex;
				enviando = false;
				WriteMessageOnLog("ERROR AL INICIAR 0: " + ex2.Message);
			}
		}

		private void CrearXML(object sender, ElapsedEventArgs e)
		{
			if (!enviando)
			{
				Ejecutar();
			}
		}

		private void RefrescaToken(object sender, ElapsedEventArgs e)
		{
			consultando = false;
			enviando = false;
			refrescar();
		}

		private string TokenCIA(string pCia)
		{
			string result = "";
			for (int i = 0; i < CIAS; i++)
			{
				if (tokens[i, 0].Equals(pCia))
				{
					result = tokens[i, 1];
					break;
				}
			}
			return result;
		}

		private void actualizatoken(string pCia, string ptoken, string rtoken)
		{
			int num = 0;
			for (int i = 0; i < CIAS; i++)
			{
				if (tokens[i, 0] != null && tokens[i, 0].Equals(pCia))
				{
					tokens[i, 1] = ptoken;
					tokens[i, 2] = rtoken;
					num = 1;
					break;
				}
			}
			if (num != 0)
			{
				return;
			}
			for (int j = 0; j < CIAS; j++)
			{
				if (tokens[j, 0] == null)
				{
					tokens[j, 0] = pCia;
					tokens[j, 1] = ptoken;
					tokens[j, 2] = rtoken;
					num = 1;
					break;
				}
			}
		}

		private void CreaTokens()
		{
			string text = "";
			string text2 = "";
			string text3 = "";
			string text4 = "";
			try
			{
				using (OracleConnection oracleConnection = new OracleConnection())
				{
					oracleConnection.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oracleConnection.Open();
					OracleCommand oracleCommand = oracleConnection.CreateCommand();
					oracleCommand.CommandText = "SELECT COD_CIA,PROD,CONTRA_HACIENDA,USUARIO_HACIENDA FROM GEN_COMPANIA WHERE CERTIFICADO IS NOT NULL";
					OracleDataReader oracleDataReader = oracleCommand.ExecuteReader();
					while (oracleDataReader.Read())
					{
						ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
						text4 = oracleDataReader["PROD"].ToString();
						if (text4.Equals("N"))
						{
							text2 = ConfigurationManager.AppSettings["IdentityProvider"].ToString();
							text = ConfigurationManager.AppSettings["ClientID"].ToString();
							text3 = ConfigurationManager.AppSettings["APISanbox"].ToString();
						}
						else
						{
							text2 = ConfigurationManager.AppSettings["IdentityProviderPord"].ToString();
							text = ConfigurationManager.AppSettings["ClientIDPord"].ToString();
							text3 = ConfigurationManager.AppSettings["APIProd"].ToString();
						}
						string text5 = text2;
						Token token = new Token();
						using (HttpClient httpClient = new HttpClient())
						{
							Dictionary<string, string> nameValueCollection = new Dictionary<string, string>
							{
								{ "grant_type", "password" },
								{
									"username",
									oracleDataReader["USUARIO_HACIENDA"].ToString()
								},
								{
									"password",
									oracleDataReader["CONTRA_HACIENDA"].ToString()
								},
								{ "client_id", text }
							};
							ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
							HttpResponseMessage result = httpClient.PostAsync(text5 + "token", new FormUrlEncodedContent(nameValueCollection)).Result;
							string result2 = result.Content.ReadAsStringAsync().Result;
							token = result.Content.ReadAsAsync<Token>(new JsonMediaTypeFormatter[1]
							{
								new JsonMediaTypeFormatter()
							}).Result;
							if (string.IsNullOrEmpty(token.Error))
							{
								actualizatoken(oracleDataReader["COD_CIA"].ToString(), token.AccessToken, token.RefreshToken);
								continue;
							}
							WriteMessageOnLog("Autenticación fallida para CIA " + oracleDataReader["COD_CIA"].ToString());
						}
					}
					oracleDataReader.Close();
					oracleConnection.Close();
				}
			}
			catch (Exception ex)
			{
				WriteMessageOnLog("ERROR EN CREA TOKEN" + ex.Message);
			}
		}

		private void refrescar()
		{
			string text = "";
			string text2 = "";
			string text3 = "";
			string text6 = "";
			try
			{
				using (OracleConnection oracleConnection = new OracleConnection())
				{
					oracleConnection.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oracleConnection.Open();
					OracleCommand oracleCommand = oracleConnection.CreateCommand();
					oracleCommand.CommandText = "SELECT COD_CIA,PROD,CONTRA_HACIENDA,USUARIO_HACIENDA FROM GEN_COMPANIA WHERE CERTIFICADO IS NOT NULL";
					OracleDataReader oracleDataReader = oracleCommand.ExecuteReader();
					while (oracleDataReader.Read())
					{
						text6 = oracleDataReader["PROD"].ToString();
						for (int i = 0; i < CIAS; i++)
						{
							if (tokens[i, 0].Equals(oracleDataReader["COD_CIA"].ToString()))
							{
								if (text6.Equals("N"))
								{
									text2 = ConfigurationManager.AppSettings["IdentityProvider"].ToString();
									text = ConfigurationManager.AppSettings["ClientID"].ToString();
									text3 = ConfigurationManager.AppSettings["APISanbox"].ToString();
								}
								else
								{
									text2 = ConfigurationManager.AppSettings["IdentityProviderPord"].ToString();
									text = ConfigurationManager.AppSettings["ClientIDPord"].ToString();
									text3 = ConfigurationManager.AppSettings["APIProd"].ToString();
								}
								string text7 = text2;
								Token token = new Token();
								using (HttpClient httpClient = new HttpClient())
								{
									Dictionary<string, string> nameValueCollection = new Dictionary<string, string>
									{
										{ "grant_type", "password" },
										{
											"username",
											oracleDataReader["USUARIO_HACIENDA"].ToString()
										},
										{
											"password",
											oracleDataReader["CONTRA_HACIENDA"].ToString()
										},
										{ "client_id", text },
										{
											"refresh_token",
											tokens[i, 2]
										}
									};
									ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
									HttpResponseMessage result = httpClient.PostAsync(text7 + "logout", new FormUrlEncodedContent(nameValueCollection)).Result;
									httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("bearer", tokens[i, 1]);
									token = result.Content.ReadAsAsync<Token>(new JsonMediaTypeFormatter[1]
									{
										new JsonMediaTypeFormatter()
									}).Result;
								}
							}
						}
					}
					oracleDataReader.Close();
					oracleConnection.Close();
				}
				CreaTokens();
			}
			catch (Exception ex)
			{
				WriteMessageOnLog("ERROR EN REFRESCAR " + ex.Message);
				CreaTokens();
			}
		}

		protected override void OnStart(string[] args)
		{
			WriteMessageOnLog("INICIANDO");
			try
			{
				CIAS = 0;
				enviando = false;
				consultando = false;
				using (OracleConnection oracleConnection = new OracleConnection())
				{
					oracleConnection.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oracleConnection.Open();
					OracleCommand oracleCommand = oracleConnection.CreateCommand();
					string text = "";
					text = "SELECT COUNT(COD_CIA) CIAS FROM GEN_COMPANIA WHERE CERTIFICADO IS NOT NULL";
					oracleCommand.CommandText = text;
					OracleDataReader oracleDataReader = oracleCommand.ExecuteReader();
					while (oracleDataReader.Read())
					{
						CIAS = int.Parse(oracleDataReader["CIAS"].ToString());
					}
					oracleDataReader.Close();
					text = "SELECT COUNT(USUARIO) CIAS FROM CXC_CORREO ";
					oracleCommand.CommandText = text;
					oracleDataReader = oracleCommand.ExecuteReader();
					while (oracleDataReader.Read())
					{
						xCorreos = int.Parse(oracleDataReader["CIAS"].ToString());
					}
					oracleDataReader.Close();
					CORREOS = new string[xCorreos, 8];
					if (xCorreos > 0)
					{
						text = " SELECT COD_CIA, USUARIO, PASSWORD,  SERVIDOR_SMTP, PUERTO_SMTP,  SSL_SMTP,STARTTLS FROM CXC_CORREO ";
						oracleCommand.CommandText = text;
						oracleDataReader = oracleCommand.ExecuteReader();
						int num = 0;
						while (oracleDataReader.Read())
						{
							CORREOS[num, 0] = oracleDataReader["COD_CIA"].ToString();
							CORREOS[num, 1] = oracleDataReader["USUARIO"].ToString();
							CORREOS[num, 2] = oracleDataReader["PASSWORD"].ToString();
							CORREOS[num, 3] = oracleDataReader["SERVIDOR_SMTP"].ToString();
							CORREOS[num, 4] = oracleDataReader["PUERTO_SMTP"].ToString();
							CORREOS[num, 5] = oracleDataReader["SSL_SMTP"].ToString();
							CORREOS[num, 6] = "N";
							CORREOS[num, 7] = oracleDataReader["STARTTLS"].ToString();
							num++;
						}
						oracleDataReader.Close();
					}
					else
					{
						WriteMessageOnLog("SIN CORREO DE RESPALDO ");
					}
					oracleConnection.Close();
				}
				int result = 5;
				int.TryParse(ConfigurationManager.AppSettings["Intervalo"].ToString(), out result);
				tokens = new string[CIAS, 3];
				CreaTokens();
				((ISupportInitialize)mytimer).BeginInit();
				mytimer.Enabled = true;
				mytimer.Interval = 1000 * result;
				mytimer.Elapsed += CrearXML;
				((ISupportInitialize)mytimer).EndInit();
				((ISupportInitialize)LogOutH).BeginInit();
				LogOutH.Enabled = true;
				LogOutH.Interval = 230000.0;
				LogOutH.Elapsed += RefrescaToken;
				((ISupportInitialize)LogOutH).EndInit();
				WriteMessageOnLog("INICIO PROCESO");
			}
			catch (Exception)
			{
			}
		}

		protected override void OnStop()
		{
			refrescar();
			WriteMessageOnLog("NAVIUS XML Generator Service stopped successfully.");
		}

		private void generaPDF(string clave, string tipo, string pImp, OracleConnection OC)
		{
			string text = "";
			string text2 = "N";
			string text3 = "00";
			string text4 = "DCR";
			string text5 = "01";
			string text6 = "";
			string text7 = "";
			string text8 = "";
			string text9 = "N";
			string text10 = "";
			string text11 = "";
			string text12 = "";
			string text13 = "";
			string text14 = "";
			string text15 = "";
			string text16 = "";
			try
			{
				OracleCommand oracleCommand = OC.CreateCommand();
				oracleCommand.Connection = OC;
				oracleCommand.CommandText = "select EXPORTADO,INFOREF_CODIGO,OBSERVACION,NVL(PLAZOCREDITO,0) PLAZOCREDITO,NVL(TIPO_DOC,'FAC') TIPO_DOC,TIPODOC,TRAMITAFACTURA,NVL(INFOREF_TIPODOC,'X') INFOREF_TIPODOC, \r\n                                              REP_FACTURA, REP_NOTACREDITO, \r\n                                              REP_NOTADEBITO, REP_TIQUETE, REP_EXPORTACION, \r\n                                              REP_DEVTIQUETE, REP_FACTSIMPLI from VENDOCENCFED,GEN_COMPANIA where CIA = COD_CIA and clave='" + clave + "'";
				oracleCommand.CommandType = CommandType.Text;
				OracleDataReader oracleDataReader = oracleCommand.ExecuteReader();
				while (oracleDataReader.Read())
				{
					text2 = oracleDataReader["EXPORTADO"].ToString();
					text3 = oracleDataReader["INFOREF_CODIGO"].ToString();
					text6 = oracleDataReader["OBSERVACION"].ToString();
					text7 = oracleDataReader["PLAZOCREDITO"].ToString();
					text4 = oracleDataReader["TIPO_DOC"].ToString();
					text5 = oracleDataReader["TIPODOC"].ToString();
					text9 = oracleDataReader["TRAMITAFACTURA"].ToString();
					text8 = oracleDataReader["INFOREF_TIPODOC"].ToString();
					text10 = oracleDataReader["REP_FACTURA"].ToString();
					text11 = oracleDataReader["REP_NOTACREDITO"].ToString();
					text12 = oracleDataReader["REP_NOTADEBITO"].ToString();
					text13 = oracleDataReader["REP_TIQUETE"].ToString();
					text14 = oracleDataReader["REP_EXPORTACION"].ToString();
					text15 = oracleDataReader["REP_DEVTIQUETE"].ToString();
					text16 = oracleDataReader["REP_FACTSIMPLI"].ToString();
				}
				oracleDataReader.Close();
				oracleCommand.Dispose();
				oracleCommand = null;
			}
			catch (Exception ex)
			{
				WriteMessageOnLog("error impreso: " + clave + " " + ex.Message);
			}
			if (!text2.Equals("N"))
			{
				return;
			}
			try
			{
				ReportDocument reportDocument = null;
				reportDocument = new ReportDocument();
				TableLogOnInfos tableLogOnInfos = new TableLogOnInfos();
				ConnectionInfo connectionInfo = new ConnectionInfo();
				try
				{
					byte[] buffer = codigoQR.GeneraCodigoQR(ConfigurationManager.AppSettings["URL"].ToString() + clave);
					ImageConverter imageConverter = new ImageConverter();
					using (Image image = Image.FromStream(new MemoryStream(buffer)))
					{
						image.Save(ConfigurationManager.AppSettings["Reporte"].ToString() + "output.PNG", System.Drawing.Imaging.ImageFormat.Png);
					}
				}
				catch (Exception ex2)
				{
					WriteMessageOnLog("Error QR: " + clave + " " + ex2.Message);
				}
				string text18 = ConfigurationManager.AppSettings["Copias"].ToString();
				int num2 = int.Parse(ConfigurationManager.AppSettings["Copias"].ToString());
				int num3 = int.Parse(ConfigurationManager.AppSettings["CopiasDev"].ToString());
				text = ConfigurationManager.AppSettings["Impresora"].ToString();
				int num4 = num2;
				if (tipo.Equals("01"))
				{
					reportDocument.Load(ConfigurationManager.AppSettings["Reporte"].ToString() + text10);
				}
				if (tipo.Equals("09"))
				{
					reportDocument.Load(ConfigurationManager.AppSettings["Reporte"].ToString() + text14);
				}
				if (tipo.Equals("08"))
				{
					reportDocument.Load(ConfigurationManager.AppSettings["Reporte"].ToString() + text16);
				}
				if (tipo.Equals("04"))
				{
					reportDocument.Load(ConfigurationManager.AppSettings["Reporte"].ToString() + text13);
				}
				if (tipo.Equals("02"))
				{
					reportDocument.Load(ConfigurationManager.AppSettings["Reporte"].ToString() + text12);
				}
				if (tipo.Equals("03"))
				{
					if (ConfigurationManager.AppSettings["TipDev"].ToString().Equals("TQ"))
					{
						reportDocument.Load(ConfigurationManager.AppSettings["Reporte"].ToString() + text15);
					}
					else
					{
						reportDocument.Load(ConfigurationManager.AppSettings["Reporte"].ToString() + text11);
						text = ConfigurationManager.AppSettings["ImpDev"].ToString();
					}
					if (text7.Equals("0") && (text4.Equals("NCG") || text4.Equals("DCR")))
					{
						num4 = 0;
					}
					else if (text5.Equals("03") || text4.Equals("DCR"))
					{
						num4 = num3;
					}
				}
				Database database = reportDocument.Database;
				Tables tables = database.Tables;
				connectionInfo.UserID = ConfigurationManager.AppSettings["USUARIO"].ToString();
				connectionInfo.Password = ConfigurationManager.AppSettings["PASSWORD"].ToString();
				connectionInfo.ServerName = ConfigurationManager.AppSettings["SID"].ToString();
				connectionInfo.DatabaseName = ConfigurationManager.AppSettings["SID"].ToString();
				connectionInfo.Type = ConnectionInfoType.CRQE;
				tables = reportDocument.Database.Tables;
				foreach (Table table in reportDocument.Database.Tables)
				{
					table.LogOnInfo.ConnectionInfo = connectionInfo;
					TableLogOnInfo logOnInfo = table.LogOnInfo;
					logOnInfo.ReportName = reportDocument.Name;
					logOnInfo.TableName = table.Name;
					table.ApplyLogOnInfo(logOnInfo);
				}
				try
				{
					reportDocument.SetDatabaseLogon(ConfigurationManager.AppSettings["USUARIO"].ToString(), ConfigurationManager.AppSettings["PASSWORD"].ToString(), ConfigurationManager.AppSettings["SID"].ToString(), "", ignoreCase: true);
					reportDocument.VerifyDatabase();
				}
				catch (Exception)
				{
				}
				reportDocument.Refresh();
				reportDocument.SetDatabaseLogon(ConfigurationManager.AppSettings["USUARIO"].ToString(), ConfigurationManager.AppSettings["PASSWORD"].ToString(), ConfigurationManager.AppSettings["SID"].ToString(), "", ignoreCase: false);
				reportDocument.SetParameterValue("pclave", clave);
				reportDocument.SetParameterValue("pruta", ConfigurationManager.AppSettings["Reporte"].ToString());
				reportDocument.SetParameterValue("pcopia", "1");
				reportDocument.SetParameterValue("pqr", "output.PNG");
				int num5 = 0;
				try
				{
					DiskFileDestinationOptions diskFileDestinationOptions = new DiskFileDestinationOptions();
					PdfRtfWordFormatOptions formatOptions = new PdfRtfWordFormatOptions();
					diskFileDestinationOptions.DiskFileName = ConfigurationManager.AppSettings["PDF"].ToString() + clave + ".pdf";
					ExportOptions exportOptions = reportDocument.ExportOptions;
					exportOptions.ExportDestinationType = ExportDestinationType.DiskFile;
					exportOptions.ExportFormatType = ExportFormatType.PortableDocFormat;
					exportOptions.DestinationOptions = diskFileDestinationOptions;
					exportOptions.FormatOptions = formatOptions;
					reportDocument.Export();
					num5 = 0;
				}
				catch (Exception ex4)
				{
					num5 = 1;
					WriteMessageOnLog("error en generapdf: " + clave + " " + ex4.ToString());
				}
				if (num5 == 0)
				{
					OracleCommand oracleCommand2 = OC.CreateCommand();
					OracleCommand oracleCommand3 = new OracleCommand("", OC);
					oracleCommand3.CommandText = "UPDATE VENDOCENCFED SET EXPORTADO='S' WHERE CLAVE='" + clave + "' ";
					oracleCommand3.CommandType = CommandType.Text;
					oracleCommand3.ExecuteNonQuery();
					oracleCommand3.Dispose();
					oracleCommand3 = null;
				}
				reportDocument.Dispose();
				reportDocument = null;
			}
			catch (Exception ex5)
			{
				WriteMessageOnLog("error en generapdf: " + clave + " " + ex5.ToString());
			}
		}

		private void EnvioContin(string FilePatch, string correo, string clave, string pCia)
		{
			string text6 = "";
			try
			{
				text6 = "1";
				EnviarConting(FilePatch, correo, clave, pCia, Xpos);
			}
			catch (Exception)
			{
				WriteMessageOnLog("ERROR EnvioContin" + Xpos + "    " + text6);
			}
		}

		private bool EnviarConting(string FilePatch, string correo, string clave, string pCia, int Xpos)
		{
			string text = "";
			bool result = false;
			try
			{
				WriteMessageOnLog(" EnviarConting ");
				string text2 = "";
				string text3 = "";
				string text4 = "";
				string text5 = "";
				string subject = ConfigurationManager.AppSettings["AsuntoCorreo"].ToString();
				string body = ConfigurationManager.AppSettings["MensajeCorreo"].ToString();
				string text6 = "";
				string text7 = "";
				string text8 = null;
				text = "1";
				text2 = CORREOS[Xpos, 3].ToString();
				text3 = CORREOS[Xpos, 4].ToString();
				text4 = CORREOS[Xpos, 1].ToString();
				text5 = CORREOS[Xpos, 2].ToString();
				text6 = CORREOS[Xpos, 5].ToString();
				text7 = CORREOS[Xpos, 7].ToString();
				text = "3";
				using (OracleConnection oracleConnection = new OracleConnection())
				{
					text = "4";
					oracleConnection.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oracleConnection.Open();
					OracleCommand oracleCommand = oracleConnection.CreateCommand();
					text = "5";
					oracleCommand.CommandText = "SELECT C.EMAIL from GEN_CLIE_CORREOS C, VENDOCENCFED F,gen_cliente CL where c.cod_cia = f.cia and CL.COD_CLIENTE = F.COD_CLIENTE AND C.COD_CLIENTE = CL.COD_CLIENTE AND F.CIA = CL.COD_CIA AND C.TIPO = 'FE' and C.COD_CLIENTE = F.COD_CLIENTE AND F.clave = '" + clave + "'";
					OracleDataReader oracleDataReader = oracleCommand.ExecuteReader();
					while (oracleDataReader.Read())
					{
						text = "6";
						text8 = ((text8 != null) ? (text8 + "," + oracleDataReader["EMAIL"].ToString()) : oracleDataReader["EMAIL"].ToString());
						text = "7";
					}
					oracleDataReader.Close();
					oracleConnection.Close();
				}
				text = "8";
				string text9 = "A";
				using (OracleConnection oracleConnection2 = new OracleConnection())
				{
					text = "9";
					oracleConnection2.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oracleConnection2.Open();
					OracleCommand oracleCommand2 = oracleConnection2.CreateCommand();
					text = "10";
					oracleCommand2.CommandText = "select estado from VENDOCENCFED where clave in (select INFOREF_NUMERO from VENDOCENCFED where clave = '" + clave + "') and rownum = 1 ";
					text = "11";
					OracleDataReader oracleDataReader2 = oracleCommand2.ExecuteReader();
					while (oracleDataReader2.Read())
					{
						text9 = oracleDataReader2["estado"].ToString();
					}
					text = "12";
					oracleDataReader2.Close();
					oracleConnection2.Close();
				}
				text = "13";
				string text10 = "S";
				if (text2.Trim().Length > 0 && text9.Equals("A"))
				{
					text = "14";
					if (text8 != null && text8.Trim().Length > 0 && text10.Equals("S"))
					{
						MailMessage mailMessage = new MailMessage();
						SmtpClient smtpClient = new SmtpClient(text2);
						mailMessage.From = new MailAddress(text4);
						if (text8.Trim().Length > 0)
						{
							mailMessage.To.Add(text8);
						}
						mailMessage.Subject = subject;
						string text11 = "<html><p> Seleccion una de la opciones.</p><table style = *height: 57px;  width=486px;*><tr style = *height: 52.4px;*><td style = *width: 153.6px; height: 52.4px; background-color: #0e5293; text-align: center;*><a style = *color: #ffffff;* href = *" + ConfigurationManager.AppSettings["URLMensaje"].ToString() + "&estado=1&clave=" + clave + "*> ACEPTAR </a></td><td style = *width: 156px; height: 52.4px; background-color: #0e5293; text-align: center;* ><a style = *color: #ffffff;* href = *" + ConfigurationManager.AppSettings["URLMensaje"].ToString() + "&estado=2&clave=" + clave + "*> ACEPTAR PARCIALMENTE </a></td><td style = *width: 156px; height: 52.4px; background-color: #0e5293; text-align: center;*><a style = *color: #ffffff;* href = *" + ConfigurationManager.AppSettings["URLMensaje"].ToString() + "&estado=3&clave=" + clave + "*> RECHAZAR </a></td></tr></table></html>";
						mailMessage.IsBodyHtml = false;
						mailMessage.Body = body;
						try
						{
							Attachment item = new Attachment(FilePatch);
							mailMessage.Attachments.Add(item);
						}
						catch (Exception)
						{
							WriteMessageOnLog("No se encontro el archivo: " + FilePatch);
						}
						string fileName = FilePatch.Replace(".pdf", ".xml");
						try
						{
							Attachment item = new Attachment(fileName);
							mailMessage.Attachments.Add(item);
						}
						catch (Exception)
						{
							WriteMessageOnLog("No se encontro el archivo: " + FilePatch);
						}
						try
						{
							Attachment item = new Attachment(ConfigurationManager.AppSettings["PDF"].ToString() + "H" + clave + ".xml");
							mailMessage.Attachments.Add(item);
						}
						catch (Exception)
						{
							WriteMessageOnLog("No se encontro el archivo: " + ConfigurationManager.AppSettings["PDF"].ToString() + "H" + clave + ".xml");
						}
						ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
						smtpClient.Port = int.Parse(text3);
						if (text7.Equals("S"))
						{
							smtpClient.TargetName = "STARTTLS/" + text2;
						}
						if (text6.Equals("S"))
						{
							smtpClient.EnableSsl = true;
						}
						else
						{
							smtpClient.EnableSsl = false;
						}
						smtpClient.DeliveryMethod = SmtpDeliveryMethod.Network;
						smtpClient.UseDefaultCredentials = false;
						smtpClient.Credentials = new NetworkCredential(text4, text5);
						smtpClient.Send(mailMessage);
						using (OracleConnection oracleConnection3 = new OracleConnection())
						{
							oracleConnection3.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
							oracleConnection3.Open();
							string commandText = "UPDATE VENDOCENCFED set ENVIO_CORREO='S' where CLAVE='" + clave + "' and CIA='" + pCia + "'";
							OracleCommand oracleCommand3 = new OracleCommand();
							oracleCommand3.Connection = oracleConnection3;
							oracleCommand3.CommandText = commandText;
							oracleCommand3.ExecuteNonQuery();
							oracleConnection3.Close();
							oracleConnection3.Dispose();
						}
						smtpClient.Dispose();
						smtpClient = null;
						mailMessage.Dispose();
						mailMessage = null;
						result = true;
					}
				}
				return result;
			}
			catch (Exception ex4)
			{
				WriteMessageOnLog("EnviarConting Error " + text + " " + ex4.Message);
				if (ex4.Message.ToUpper().Contains("LIMIT"))
				{
					Xpos = ((Xpos < xCorreos) ? (Xpos + 1) : 0);
					EnvioContin(FilePatch, correo, clave, pCia);
				}
				else if (!ex4.Message.ToLower().Contains("specified"))
				{
					using (OracleConnection oracleConnection4 = new OracleConnection())
					{
						oracleConnection4.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
						oracleConnection4.Open();
						string commandText2 = "UPDATE VENDOCENCFED set ENVIO_CORREO=DECODE(ENVIO_CORREO,'E','X','E') where CLAVE='" + clave + "' and CIA='" + pCia + "'";
						OracleCommand oracleCommand4 = new OracleCommand();
						oracleCommand4.Connection = oracleConnection4;
						oracleCommand4.CommandText = commandText2;
						oracleCommand4.ExecuteNonQuery();
						oracleConnection4.Close();
						oracleConnection4.Dispose();
					}
				}
				return false;
			}
		}

		private bool Enviar(string FilePatch, string correo, string clave, string pCia)
		{
			string text = "";
			bool result = false;
			string text2 = "";
			string text3 = "";
			string s = "";
			string text4 = "";
			string text5 = "";
			string password = "";
			try
			{
				WriteMessageOnLog("ENVIANDO CORREO..." + clave);
				string text6 = "";
				string text7 = "";
				string text8 = "";
				string text9 = "";
				string text10 = ConfigurationManager.AppSettings["AsuntoCorreo"].ToString();
				string body = ConfigurationManager.AppSettings["MensajeCorreo"].ToString();
				string text11 = null;
				text = "1";
				using (OracleConnection oracleConnection = new OracleConnection())
				{
					oracleConnection.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oracleConnection.Open();
					OracleCommand oracleCommand = oracleConnection.CreateCommand();
					text = "2";
					oracleCommand.CommandText = "SELECT A.SERVIDOR_SMTP,A.PUERTO_STMP,A.USUARIO,A.PASSWORD,A.SSL,B.DES_NOMCOMERCIAL,A.STARTTLS FROM GEN_SENDMAIL A,GEN_COMPANIA B \r\n                                              WHERE A.COD_CIA = B.COD_CIA AND A.COD_MAIL = 'FAC' AND A.COD_CIA = '" + pCia + "'";
					OracleDataReader oracleDataReader = oracleCommand.ExecuteReader();
					while (oracleDataReader.Read())
					{
						text = "02";
						text3 = oracleDataReader["SERVIDOR_SMTP"].ToString();
						s = oracleDataReader["PUERTO_STMP"].ToString();
						text2 = oracleDataReader["USUARIO"].ToString();
						password = oracleDataReader["PASSWORD"].ToString();
						text4 = oracleDataReader["SSL"].ToString();
						text5 = oracleDataReader["STARTTLS"].ToString();
						text6 = oracleDataReader["DES_NOMCOMERCIAL"].ToString();
					}
					oracleDataReader.Close();
					oracleConnection.Close();
				}
				text = "3";
				using (OracleConnection oracleConnection2 = new OracleConnection())
				{
					text = "4";
					oracleConnection2.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oracleConnection2.Open();
					OracleCommand oracleCommand2 = oracleConnection2.CreateCommand();
					text = "5";
					oracleCommand2.CommandText = "SELECT C.EMAIL,F.NUMEROCONSECUTIVO,TO_CHAR(SYSDATE,'DD/MM/YYYY') FECHA ,CL.DES_RAZSOCIAL from GEN_CLIE_CORREOS C, VENDOCENCFED F,gen_cliente CL where lower(C.EMAIL) not like '%sincorreo%' and  c.cod_cia=f.cia and CL.COD_CLIENTE=F.COD_CLIENTE AND C.COD_CLIENTE=CL.COD_CLIENTE AND F.CIA=CL.COD_CIA AND C.TIPO='FE' and C.COD_CLIENTE=F.COD_CLIENTE AND  F.clave ='" + clave + "'";
					OracleDataReader oracleDataReader2 = oracleCommand2.ExecuteReader();
					while (oracleDataReader2.Read())
					{
						text7 = oracleDataReader2["FECHA"].ToString();
						text8 = oracleDataReader2["NUMEROCONSECUTIVO"].ToString();
						text9 = oracleDataReader2["DES_RAZSOCIAL"].ToString();
						text = "6";
						text11 = ((text11 != null) ? (text11 + "," + oracleDataReader2["EMAIL"].ToString()) : oracleDataReader2["EMAIL"].ToString());
						text = "7";
					}
					oracleDataReader2.Close();
					oracleConnection2.Close();
				}
				text = "8";
				string text12 = "A";
				using (OracleConnection oracleConnection3 = new OracleConnection())
				{
					text = "9";
					oracleConnection3.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oracleConnection3.Open();
					OracleCommand oracleCommand3 = oracleConnection3.CreateCommand();
					text = "10";
					oracleCommand3.CommandText = "select estado,tipodoc from VENDOCENCFED where clave in (select INFOREF_NUMERO from VENDOCENCFED where clave = '" + clave + "') and tipodoc in('03','02') and rownum = 1 ";
					text = "11";
					OracleDataReader oracleDataReader3 = oracleCommand3.ExecuteReader();
					while (oracleDataReader3.Read())
					{
						text12 = oracleDataReader3["estado"].ToString();
						if (oracleDataReader3["tipodoc"].ToString().Equals("08"))
						{
							text12 = "R";
						}
					}
					text = "12";
					oracleDataReader3.Close();
					oracleConnection3.Close();
				}
				text = "13";
				string text13 = "S";
				if (text3.Trim().Length > 0 && text12.Equals("A") && text11 != null)
				{
					text = "14";
					if (text11 != null && text11.Trim().Length > 0 && text13.Equals("S"))
					{
						MailMessage mailMessage = new MailMessage();
						SmtpClient smtpClient = new SmtpClient(text3);
						mailMessage.From = new MailAddress(text2);
						if (text11.Trim().Length > 0)
						{
							mailMessage.To.Add(text11);
						}
						mailMessage.Subject = "Doc Electronico consecutivo " + text8 + " del " + text7 + " emitida por " + text6 + " para " + text9;
						mailMessage.Body = body;
						try
						{
							Attachment item = new Attachment(FilePatch);
							mailMessage.Attachments.Add(item);
						}
						catch (Exception)
						{
							WriteMessageOnLog("No se encontro el archivo: " + FilePatch);
						}
						string fileName = FilePatch.Replace(".pdf", ".xml");
						try
						{
							Attachment item = new Attachment(fileName);
							mailMessage.Attachments.Add(item);
						}
						catch (Exception)
						{
							WriteMessageOnLog("No se encontro el archivo: " + FilePatch);
						}
						try
						{
							Attachment item = new Attachment(ConfigurationManager.AppSettings["PDF"].ToString() + "H" + clave + ".xml");
							mailMessage.Attachments.Add(item);
						}
						catch (Exception)
						{
							WriteMessageOnLog("No se encontro el archivo: " + ConfigurationManager.AppSettings["PDF"].ToString() + "H" + clave + ".xml");
						}
						ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
						smtpClient.Port = int.Parse(s);
						if (text5.Equals("S"))
						{
							smtpClient.TargetName = "STARTTLS/" + text3;
						}
						if (text4.Equals("S"))
						{
							smtpClient.EnableSsl = true;
						}
						else
						{
							smtpClient.EnableSsl = false;
						}
						smtpClient.DeliveryMethod = SmtpDeliveryMethod.Network;
						smtpClient.UseDefaultCredentials = false;
						smtpClient.Credentials = new NetworkCredential(text2, password);
						text = "15";
						WriteMessageOnLog("ENVIO CORREO " + clave);
						smtpClient.Send(mailMessage);
						text = "155";
						using (OracleConnection oracleConnection4 = new OracleConnection())
						{
							oracleConnection4.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
							oracleConnection4.Open();
							string commandText = "UPDATE VENDOCENCFED set ENVIO_CORREO='S' where CLAVE='" + clave + "' and CIA='" + pCia + "'";
							OracleCommand oracleCommand4 = new OracleCommand();
							oracleCommand4.Connection = oracleConnection4;
							oracleCommand4.CommandText = commandText;
							oracleCommand4.ExecuteNonQuery();
							oracleConnection4.Close();
							oracleConnection4.Dispose();
						}
						text = "16";
						smtpClient.Dispose();
						smtpClient = null;
						mailMessage.Dispose();
						mailMessage = null;
						result = true;
					}
				}
				return result;
			}
			catch (Exception ex4)
			{
				if ((xCorreos > 1 && ex4.Message.ToUpper().Contains("LIMIT")) || ex4.Message.ToUpper().Contains("OUT") || ex4.Message.ToUpper().Contains("INCO") || text.Equals("15"))
				{
					if (Xpos < xCorreos)
					{
						Xpos++;
					}
					else
					{
						Xpos = 0;
					}
					EnvioContin(FilePatch, correo, clave, pCia);
				}
				else if (!ex4.Message.ToLower().Contains("specified") || xCorreos == 1)
				{
					using (OracleConnection oracleConnection5 = new OracleConnection())
					{
						oracleConnection5.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
						oracleConnection5.Open();
						string commandText2 = "UPDATE VENDOCENCFED set ENVIO_CORREO=DECODE(ENVIO_CORREO,'E','X','E') where CLAVE='" + clave + "' and CIA='" + pCia + "'";
						OracleCommand oracleCommand5 = new OracleCommand();
						oracleCommand5.Connection = oracleConnection5;
						oracleCommand5.CommandText = commandText2;
						oracleCommand5.ExecuteNonQuery();
						oracleConnection5.Close();
						oracleConnection5.Dispose();
					}
				}
				return false;
			}
		}

		private bool EnviarRechazo(string FilePatch, string correo, string clave, string pCia)
		{
			bool result = false;
			try
			{
				string text = "";
				string s = "";
				string text2 = "";
				string password = "";
				string subject = "RECHAZO HACIENDA";
				string text3 = ConfigurationManager.AppSettings["MensajeCorreo"].ToString();
				string text4 = "";
				using (OracleConnection oracleConnection = new OracleConnection())
				{
					oracleConnection.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oracleConnection.Open();
					OracleCommand oracleCommand = oracleConnection.CreateCommand();
					oracleCommand.CommandText = "SELECT SERVIDOR_SMTP,PUERTO_STMP,USUARIO,PASSWORD,SSL FROM GEN_SENDMAIL WHERE COD_MAIL='FAC' AND COD_CIA='" + pCia + "'";
					OracleDataReader oracleDataReader = oracleCommand.ExecuteReader();
					while (oracleDataReader.Read())
					{
						text = oracleDataReader["SERVIDOR_SMTP"].ToString();
						s = oracleDataReader["PUERTO_STMP"].ToString();
						text2 = oracleDataReader["USUARIO"].ToString();
						password = oracleDataReader["PASSWORD"].ToString();
						text4 = oracleDataReader["SSL"].ToString();
					}
					oracleDataReader.Close();
					oracleConnection.Close();
				}
				string text5 = "";
				using (OracleConnection oracleConnection2 = new OracleConnection())
				{
					oracleConnection2.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oracleConnection2.Open();
					OracleCommand oracleCommand2 = oracleConnection2.CreateCommand();
					oracleCommand2.CommandText = "SELECT EMISOR_CORREOELECTRONICO from VENDOCENCFED where clave ='" + clave + "'";
					OracleDataReader oracleDataReader2 = oracleCommand2.ExecuteReader();
					while (oracleDataReader2.Read())
					{
						text5 = oracleDataReader2["EMISOR_CORREOELECTRONICO"].ToString();
					}
					oracleDataReader2.Close();
					oracleConnection2.Close();
				}
				string text6 = "S";
				if (text.Trim().Length > 0 && text5.Trim().Length > 0 && text6.Equals("S"))
				{
					MailMessage mailMessage = new MailMessage();
					SmtpClient smtpClient = new SmtpClient(text);
					mailMessage.From = new MailAddress(text2);
					if (text5.Trim().Length > 0)
					{
						mailMessage.To.Add(text5);
					}
					mailMessage.Subject = subject;
					mailMessage.Body = "HACIENDA RECHAZO EL DOCUMENTO REVISAR EL XML PARA EVALUAR LOS MOTIVOS DE RECHAZO";
					Attachment item = new Attachment(FilePatch);
					mailMessage.Attachments.Add(item);
					smtpClient.Port = int.Parse(s);
					smtpClient.Credentials = new NetworkCredential(text2, password);
					if (text4.Equals("S"))
					{
						smtpClient.EnableSsl = true;
					}
					else
					{
						smtpClient.EnableSsl = false;
					}
					smtpClient.Send(mailMessage);
					smtpClient.Dispose();
					smtpClient = null;
					mailMessage.Dispose();
					mailMessage = null;
					result = true;
				}
				return result;
			}
			catch (Exception ex)
			{
				WriteMessageOnLog("Mandar Correo Error " + ex.Message);
				return false;
			}
		}

		private void GenerateXML(int docType, string docKey, string vCertificado, string vPIN)
		{
			try
			{
				bool append = false;
				Encoding encoding = Encoding.GetEncoding("UTF-8");
				XmlDocument xmlDocument = new XmlDocument();
				string text = Path.Combine(workDir, docKey + ".xml");
				try
				{
					if (File.Exists(text))
					{
						File.Delete(text);
					}
				}
				catch (Exception ex)
				{
					WriteMessageOnLog("GenerateXML Delete " + ex.Message);
				}
				switch (docType)
				{
				case 1:
				{
					XmlSerializer xmlSerializer7 = new XmlSerializer(FE.GetType());
					using (StreamWriter textWriter7 = new StreamWriter(text, append, encoding))
					{
						XmlSerializerNamespaces xmlSerializerNamespaces7 = new XmlSerializerNamespaces();
						xmlSerializerNamespaces7.Add("ds", "http://www.w3.org/2000/09/xmldsig#");
						xmlSerializerNamespaces7.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
						xmlSerializer7.Serialize(textWriter7, FE, xmlSerializerNamespaces7);
					}
					break;
				}
				case 2:
				{
					XmlSerializer xmlSerializer6 = new XmlSerializer(ND.GetType());
					using (StreamWriter textWriter6 = new StreamWriter(text, append, encoding))
					{
						XmlSerializerNamespaces xmlSerializerNamespaces6 = new XmlSerializerNamespaces();
						xmlSerializerNamespaces6.Add("ds", "http://www.w3.org/2000/09/xmldsig#");
						xmlSerializerNamespaces6.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
						xmlSerializer6.Serialize(textWriter6, ND, xmlSerializerNamespaces6);
					}
					break;
				}
				case 3:
				{
					XmlSerializer xmlSerializer5 = new XmlSerializer(NC.GetType());
					using (StreamWriter textWriter5 = new StreamWriter(text, append, encoding))
					{
						XmlSerializerNamespaces xmlSerializerNamespaces5 = new XmlSerializerNamespaces();
						xmlSerializerNamespaces5.Add("ds", "http://www.w3.org/2000/09/xmldsig#");
						xmlSerializerNamespaces5.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
						xmlSerializer5.Serialize(textWriter5, NC, xmlSerializerNamespaces5);
					}
					break;
				}
				case 4:
				{
					XmlSerializer xmlSerializer4 = new XmlSerializer(TE.GetType());
					using (StreamWriter textWriter4 = new StreamWriter(text, append, encoding))
					{
						XmlSerializerNamespaces xmlSerializerNamespaces4 = new XmlSerializerNamespaces();
						xmlSerializerNamespaces4.Add("ds", "http://www.w3.org/2000/09/xmldsig#");
						xmlSerializerNamespaces4.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
						xmlSerializer4.Serialize(textWriter4, TE, xmlSerializerNamespaces4);
					}
					break;
				}
				case 8:
				{
					XmlSerializer xmlSerializer3 = new XmlSerializer(FC.GetType());
					using (StreamWriter textWriter3 = new StreamWriter(text, append, encoding))
					{
						XmlSerializerNamespaces xmlSerializerNamespaces3 = new XmlSerializerNamespaces();
						xmlSerializerNamespaces3.Add("ds", "http://www.w3.org/2000/09/xmldsig#");
						xmlSerializerNamespaces3.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
						xmlSerializer3.Serialize(textWriter3, FC, xmlSerializerNamespaces3);
					}
					break;
				}
				case 9:
				{
					XmlSerializer xmlSerializer2 = new XmlSerializer(FEE.GetType());
					using (StreamWriter textWriter2 = new StreamWriter(text, append, encoding))
					{
						XmlSerializerNamespaces xmlSerializerNamespaces2 = new XmlSerializerNamespaces();
						xmlSerializerNamespaces2.Add("ds", "http://www.w3.org/2000/09/xmldsig#");
						xmlSerializerNamespaces2.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
						xmlSerializer2.Serialize(textWriter2, FEE, xmlSerializerNamespaces2);
					}
					break;
				}
				case 10:
				{
					XmlSerializer xmlSerializer = new XmlSerializer(PE.GetType());
					using (StreamWriter textWriter = new StreamWriter(text, append, encoding))
					{
						XmlSerializerNamespaces xmlSerializerNamespaces = new XmlSerializerNamespaces();
						xmlSerializerNamespaces.Add("ds", "http://www.w3.org/2000/09/xmldsig#");
						xmlSerializerNamespaces.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
						xmlSerializer.Serialize(textWriter, PE, xmlSerializerNamespaces);
					}
					break;
				}
				}
				X509Certificate2 uidCert = new X509Certificate2(ConfigurationManager.AppSettings["Certificado"].ToString() + vCertificado, vPIN, X509KeyStorageFlags.DefaultKeySet);
				xmlDocument.Load(text);
				xmlDocument.PreserveWhitespace = true;
				switch (docType)
				{
				case 1:
				{
					XmlAttribute xmlAttribute13 = xmlDocument.CreateAttribute("xsi", "schemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
					xmlAttribute13.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/facturaElectronica";
					xmlDocument.DocumentElement.SetAttributeNode(xmlAttribute13);
					XmlAttribute xmlAttribute14 = xmlDocument.CreateAttribute("", "xmlns", "http://www.w3.org/2000/xmlns/");
					xmlAttribute14.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/facturaElectronica";
					xmlDocument.DocumentElement.SetAttributeNode(xmlAttribute14);
					break;
				}
				case 2:
				{
					XmlAttribute xmlAttribute11 = xmlDocument.CreateAttribute("xsi", "schemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
					xmlAttribute11.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/notaDebitoElectronica";
					xmlDocument.DocumentElement.SetAttributeNode(xmlAttribute11);
					XmlAttribute xmlAttribute12 = xmlDocument.CreateAttribute("", "xmlns", "http://www.w3.org/2000/xmlns/");
					xmlAttribute12.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/notaDebitoElectronica";
					xmlDocument.DocumentElement.SetAttributeNode(xmlAttribute12);
					break;
				}
				case 3:
				{
					XmlAttribute xmlAttribute9 = xmlDocument.CreateAttribute("xsi", "schemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
					xmlAttribute9.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/notaCreditoElectronica";
					xmlDocument.DocumentElement.SetAttributeNode(xmlAttribute9);
					XmlAttribute xmlAttribute10 = xmlDocument.CreateAttribute("", "xmlns", "http://www.w3.org/2000/xmlns/");
					xmlAttribute10.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/notaCreditoElectronica";
					xmlDocument.DocumentElement.SetAttributeNode(xmlAttribute10);
					break;
				}
				case 4:
				{
					XmlAttribute xmlAttribute7 = xmlDocument.CreateAttribute("xsi", "schemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
					xmlAttribute7.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/tiqueteElectronico";
					xmlDocument.DocumentElement.SetAttributeNode(xmlAttribute7);
					XmlAttribute xmlAttribute8 = xmlDocument.CreateAttribute("", "xmlns", "http://www.w3.org/2000/xmlns/");
					xmlAttribute8.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/tiqueteElectronico";
					xmlDocument.DocumentElement.SetAttributeNode(xmlAttribute8);
					break;
				}
				case 8:
				{
					XmlAttribute xmlAttribute5 = xmlDocument.CreateAttribute("xsi", "schemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
					xmlAttribute5.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/facturaElectronicaCompra";
					xmlDocument.DocumentElement.SetAttributeNode(xmlAttribute5);
					XmlAttribute xmlAttribute6 = xmlDocument.CreateAttribute("", "xmlns", "http://www.w3.org/2000/xmlns/");
					xmlAttribute6.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/facturaElectronicaCompra";
					xmlDocument.DocumentElement.SetAttributeNode(xmlAttribute6);
					break;
				}
				case 9:
				{
					XmlAttribute xmlAttribute3 = xmlDocument.CreateAttribute("xsi", "schemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
					xmlAttribute3.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/facturaElectronicaExportacion";
					xmlDocument.DocumentElement.SetAttributeNode(xmlAttribute3);
					XmlAttribute xmlAttribute4 = xmlDocument.CreateAttribute("", "xmlns", "http://www.w3.org/2000/xmlns/");
					xmlAttribute4.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/facturaElectronicaExportacion";
					xmlDocument.DocumentElement.SetAttributeNode(xmlAttribute4);
					break;
				}
				case 10:
				{
					XmlAttribute xmlAttribute = xmlDocument.CreateAttribute("xsi", "schemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
					xmlAttribute.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/reciboElectronicoPago";
					xmlDocument.DocumentElement.SetAttributeNode(xmlAttribute);
					XmlAttribute xmlAttribute2 = xmlDocument.CreateAttribute("", "xmlns", "http://www.w3.org/2000/xmlns/");
					xmlAttribute2.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/reciboElectronicoPago";
					xmlDocument.DocumentElement.SetAttributeNode(xmlAttribute2);
					break;
				}
				}
				xmlDocument.Save(text);
				SignXml(text, uidCert);
			}
			catch (Exception ex2)
			{
				WriteMessageOnLog("GenerateXML ERROR: " + ex2.Message);
			}
		}

		private SignatureParameters ObtenerParametrosFirma()
		{
			SignatureParameters signatureParameters = new SignatureParameters();
			signatureParameters.SignatureMethod = SignatureMethod.RSAwithSHA256;
			signatureParameters.SigningDate = DateTime.Now;
			SignatureCommitment item = new SignatureCommitment(SignatureCommitmentType.ProofOfOrigin);
			signatureParameters.SignatureCommitments.Add(item);
			return signatureParameters;
		}

		private SignaturePolicyInfo ObtenerPolitica()
		{
			SignaturePolicyInfo signaturePolicyInfo = new SignaturePolicyInfo();
			signaturePolicyInfo.PolicyIdentifier = "https://atv.hacienda.go.cr/ATV/ComprobanteElectronico/docs/esquemas/2024/v4.4/Resolucion_General_sobre_disposiciones_tecnicas_comprobantes_electronicos_para_efectos_tributarios.pdf";
			signaturePolicyInfo.PolicyHash = "DWxin1xWOeI8OuWQXazh4VjLWAaCLAA954em7DMh0h8=";
			return signaturePolicyInfo;
		}

		public bool VerifyXmlFileYa(string Name)
		{
			bool flag = false;
			XmlDocument xmlDocument = new XmlDocument();
			try
			{
				if (Name == null)
				{
					throw new ArgumentNullException("Name");
				}
				xmlDocument.PreserveWhitespace = true;
				xmlDocument.Load(Name);
				SignedXml signedXml = new SignedXml(xmlDocument);
				XmlNodeList elementsByTagName = xmlDocument.GetElementsByTagName("ds:Signature");
				signedXml.LoadXml((XmlElement)elementsByTagName[0]);
				if (elementsByTagName.Count <= 0)
				{
					flag = false;
				}
				if (elementsByTagName.Count >= 1)
				{
					flag = true;
				}
				flag = signedXml.CheckSignature();
				xmlDocument = null;
				return flag;
			}
			catch (Exception ex)
			{
				WriteMessageOnLog("VerifyXmlFile Ya ERROR: " + ex.Message);
				xmlDocument = null;
				return false;
			}
		}

		public bool VerifyXmlFile(string Name)
		{
			bool flag = false;
			XmlDocument xmlDocument = new XmlDocument();
			try
			{
				if (Name == null)
				{
					throw new ArgumentNullException("Name");
				}
				xmlDocument.PreserveWhitespace = true;
				xmlDocument.Load(Name);
				SignedXml signedXml = new SignedXml(xmlDocument);
				XmlNodeList elementsByTagName = xmlDocument.GetElementsByTagName("ds:Signature");
				signedXml.LoadXml((XmlElement)elementsByTagName[0]);
				if (elementsByTagName.Count <= 0)
				{
					flag = false;
					throw new CryptographicException("Verification failed: No Signature was found in the document.");
				}
				if (elementsByTagName.Count >= 2)
				{
					flag = false;
					throw new CryptographicException("Verification failed: More that one signature was found for the document.");
				}
				if (elementsByTagName.Count == 1)
				{
					flag = true;
				}
				flag = signedXml.CheckSignature();
				xmlDocument = null;
				return flag;
			}
			catch (Exception ex)
			{
				WriteMessageOnLog("VerifyXmlFile ERROR: " + ex.Message);
				xmlDocument = null;
				return false;
			}
		}

		public void SignXml(string xmlDoc, X509Certificate2 uidCert)
		{
			XadesService xadesService = new XadesService();
			SignatureParameters signatureParameters = ObtenerParametrosFirma();
			signatureParameters.SignaturePolicyInfo = ObtenerPolitica();
			signatureParameters.SignaturePackaging = SignaturePackaging.ENVELOPED;
			signatureParameters.SignerRole = new SignerRole();
			signatureParameters.SignerRole.ClaimedRoles.Add("ObligadoTributario");
			signatureParameters.DataFormat = new DataFormat();
			signatureParameters.DataFormat.MimeType = "text/xml";
			Signer signer = (signatureParameters.Signer = new Signer(uidCert));
			SignatureDocument signatureDocument;
			using (signer)
			{
				if (signatureParameters.SignaturePackaging != SignaturePackaging.EXTERNALLY_DETACHED)
				{
					using (FileStream input = new FileStream(xmlDoc, FileMode.Open))
					{
						signatureDocument = xadesService.Sign(input, signatureParameters);
					}
				}
				else
				{
					signatureDocument = xadesService.Sign(null, signatureParameters);
				}
			}
			signatureDocument.Save(xmlDoc);
		}

		public void lee_respuesta(string pCia, string pClave, string pArchivo, string CorreoReceptor, string correoEmisor, OracleConnection OC)
		{
			try
			{
				XmlDocument xmlDocument = new XmlDocument();
				xmlDocument.Load(pArchivo);
				XmlNodeList elementsByTagName = xmlDocument.GetElementsByTagName("Mensaje");
				string innerText = elementsByTagName[0].InnerText;
				elementsByTagName = xmlDocument.GetElementsByTagName("DetalleMensaje");
				string innerText2 = elementsByTagName[0].InnerText;
				if (innerText.Equals("1"))
				{
					actualiza_estado(pClave, "A", innerText2, innerText, OC);
					if (CorreoReceptor != null && CorreoReceptor.Trim().Length > 0)
					{
						Enviar(ConfigurationManager.AppSettings["PDF"].ToString() + pClave + ".pdf", CorreoReceptor, pClave, pCia);
					}
					else
					{
						WriteMessageOnLog("RECEPTOR SIN CORREO...");
					}
				}
				else if (innerText.Equals("3"))
				{
					actualiza_estado(pClave, "R", innerText2, innerText, OC);
				}
			}
			catch (Exception ex)
			{
				WriteMessageOnLog("error leer respuesta: " + ex.Message);
			}
		}

		private async void ConsultaH(Recepcion recepcion, Recepcion.Emisor emisor, Recepcion.Receptor receptor, string correoEmisor, string correoReceptor, string Pcia, string pUsuario, string pPassword, string pProd, OracleConnection OC)
		{
			string URLApi;
			if (pProd.Equals("N"))
			{
				ConfigurationManager.AppSettings["IdentityProvider"].ToString();
				ConfigurationManager.AppSettings["ClientID"].ToString();
				URLApi = ConfigurationManager.AppSettings["APISanbox"].ToString();
			}
			else
			{
				ConfigurationManager.AppSettings["IdentityProviderPord"].ToString();
				ConfigurationManager.AppSettings["ClientIDPord"].ToString();
				URLApi = ConfigurationManager.AppSettings["APIProd"].ToString();
			}
			try
			{
				using (HttpClient httpClient = new HttpClient())
				{
					string Ctoken = TokenCIA(Pcia);
					ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
					httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("bearer", Ctoken);
					HttpResponseMessage httpResponse = await httpClient.GetAsync(URLApi + recepcion.Clave);
					if (httpResponse.IsSuccessStatusCode)
					{
						string message = await httpResponse.Content.ReadAsStringAsync();
						WriteMessageOnLog("Respuesta de Hacienda recibida para " + recepcion.Clave);
						new JavaScriptSerializer();
						JObject JSON = JObject.Parse(message);
						if ((string)JSON["respuesta-xml"] != null)
						{
							byte[] datas = Convert.FromBase64String((string)JSON["respuesta-xml"]);
							string decodedString = Encoding.UTF8.GetString(datas);
							try
							{
								File.WriteAllText(ConfigurationManager.AppSettings["PDF"].ToString() + "H" + (string)JSON["clave"] + ".xml", decodedString);
								lee_respuesta(Pcia, (string)JSON["clave"], ConfigurationManager.AppSettings["PDF"].ToString() + "H" + (string)JSON["clave"] + ".xml", correoReceptor, correoEmisor, OC);
							}
							catch (Exception ex)
							{
								Exception ex2 = ex;
								WriteMessageOnLog("ERROR GUARDANDO RESPUESTA: " + ex2.Message);
							}
						}
					}
					else
					{
						string message = await httpResponse.Content.ReadAsStringAsync();
						string xerror = "";
						try
						{
							IEnumerable<string> responseContent = httpResponse.Headers.GetValues("X-Error-Cause");
							xerror = responseContent.ToString();
						}
						catch (Exception)
						{
						}
						actualiza_estado(recepcion.Clave, "P", "", "", OC);
						WriteMessageOnLog("Error de consulta " + xerror + " " + recepcion.Clave);
					}
				}
			}
			catch (Exception ex4)
			{
				WriteMessageOnLog("Consulta H ERROR: " + ex4.Message);
			}
		}

		private async void RequestAccessToken(Recepcion recepcion, Recepcion.Emisor emisor, Recepcion.Receptor receptor, string pUsuario, string pPassword, string pProd, string Pcia)
		{
			string URLApi;
			if (pProd.Equals("N"))
			{
				ConfigurationManager.AppSettings["IdentityProvider"].ToString();
				ConfigurationManager.AppSettings["ClientID"].ToString();
				URLApi = ConfigurationManager.AppSettings["APISanbox"].ToString();
			}
			else
			{
				ConfigurationManager.AppSettings["IdentityProviderPord"].ToString();
				ConfigurationManager.AppSettings["ClientIDPord"].ToString();
				URLApi = ConfigurationManager.AppSettings["APIProd"].ToString();
			}
			try
			{
				JsonSerializerSettings jsettins = new JsonSerializerSettings
				{
					MaxDepth = 2,
					Formatting = Newtonsoft.Json.Formatting.Indented,
					DateFormatString = "yyyy-MM-dd'T'HH:mm:ssZ"
				};
				new JObject();
				new JObject();
				new JObject();
				JObject jobjeto = JObject.Parse(JsonConvert.SerializeObject(recepcion, jsettins));
				JObject J2 = JObject.Parse(JsonConvert.SerializeObject(emisor, jsettins));
				jobjeto.Add("emisor", J2);
				if (receptor != null)
				{
					JObject J3 = JObject.Parse(JsonConvert.SerializeObject(receptor, jsettins));
					jobjeto.Add("receptor", J3);
				}
				StringContent content = new StringContent(jobjeto.ToString(), Encoding.UTF8, "application/json");
				using (HttpClient httpClient = new HttpClient())
				{
					string Ctoken = TokenCIA(Pcia);
					httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("bearer", Ctoken);
					ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
					_ = (await httpClient.PostAsync(URLApi, content)).Content.ReadAsStringAsync().Result;
				}
			}
			catch (Exception ex)
			{
				WriteMessageOnLog("RequestAccessToken ERROR: " + ex.Message);
			}
		}

		private void Initialize_DataModels(string pTipo)
		{
			if (pTipo.Equals("01"))
			{
				FE = new FacturaElectronica();
			}
			if (pTipo.Equals("04"))
			{
				TE = new TiqueteElectronico();
			}
			if (pTipo.Equals("03"))
			{
				NC = new NotaCreditoElectronica();
			}
			if (pTipo.Equals("02"))
			{
				ND = new NotaDebitoElectronica();
			}
			if (pTipo.Equals("08"))
			{
				FC = new FacturaElectronicaCompra();
			}
			if (pTipo.Equals("05"))
			{
				FEE = new FacturaElectronicaExportacion();
			}
			if (pTipo.Equals("10"))
			{
				PE = new ReciboElectronicoPago();
			}
			Emisor = new EmisorType();
			Receptor = new ReceptorType();
			Identificacion = new IdentificacionType();
			Ubicacion = new UbicacionType();
			Telefono = new TelefonoType();
			Fax = new FaxType();
			DetalleServicio = new DetalleServicioType();
			LineaDetalle = new LineaDetalle();
			CodigoComercial = new CodigoComercialType();
			Impuesto = new Impuesto();
			Exoneracion = new ExoneracionType();
			ResumenFactura = new ResumenFacturaType();
			InformacionReferencia = new InformacionReferenciaType();
			Normativa = new NormativaType();
			Otros = new OtroTexto();
			Medios = new MedioPagoType();
		}

		private void LoadValuesToFE(OracleConnection oc, OracleDataReader orFE)
		{
			try
			{
				Initialize_DataModels("01");
				FE.Clave = orFE["Clave"].ToString();
				FE.NumeroConsecutivo = orFE["NumeroConsecutivo"].ToString();
				FE.FechaEmision = orFE["FechaEmision"].ToString();
				FE.CodigoActividadEmisor = orFE["COD_ACTIVIDAD"].ToString();
				if (orFE["RECEPTOR_COD_ACTIVIDAD"].ToString() != null && orFE["RECEPTOR_COD_ACTIVIDAD"].ToString().Trim().Length > 0)
				{
					FE.CodigoActividadReceptor = orFE["RECEPTOR_COD_ACTIVIDAD"].ToString().Trim();
				}
				FE.ProveedorSistemas = orFE["PROVEEDOR_SISTEMAS"].ToString();
				Emisor.Nombre = orFE["Emisor_Nombre"].ToString();
				Identificacion.Tipo = orFE["Emisor_Id_Tipo"].ToString();
				Identificacion.Numero = orFE["Emisor_Id_Numero"].ToString();
				Emisor.Identificacion = Identificacion;
				Emisor.NombreComercial = orFE["Emisor_NombreComercial"].ToString();
				Ubicacion.Provincia = orFE["Emisor_Ubic_Provincia"].ToString();
				Ubicacion.Canton = orFE["Emisor_Ubic_Canton"].ToString();
				Ubicacion.Distrito = orFE["Emisor_Ubic_Distrito"].ToString();
				Ubicacion.OtrasSenas = orFE["Emisor_Ubic_OtrasSenas"].ToString();
				Emisor.Ubicacion = Ubicacion;
				Telefono.CodigoPais = orFE["Emisor_Tel_CodigoPais"].ToString();
				Telefono.NumTelefono = orFE["Emisor_Tel_NumTelefono"].ToString();
				Emisor.Telefono = Telefono;
				Fax.CodigoPais = orFE["Emisor_Fax_CodigoPais"].ToString();
				Fax.NumTelefono = orFE["Emisor_Fax_NumTelefono"].ToString();
				Emisor.CorreoElectronico = orFE["Emisor_CorreoElectronico"].ToString();
				FE.Emisor = Emisor;
				Identificacion = new IdentificacionType();
				Ubicacion = new UbicacionType();
				Telefono = new TelefonoType();
				Fax = new FaxType();
				Receptor.Nombre = orFE["Receptor_Nombre"].ToString();
				Identificacion.Tipo = orFE["Receptor_Id_Tipo"].ToString();
				Identificacion.Numero = orFE["Receptor_Id_Numero"].ToString();
				Receptor.Identificacion = Identificacion;
				Receptor.NombreComercial = orFE["Receptor_NombreComercial"].ToString();
				Ubicacion.Provincia = orFE["Receptor_Ubic_Provincia"].ToString();
				Ubicacion.Canton = orFE["Receptor_Ubic_Canton"].ToString();
				Ubicacion.Distrito = orFE["Receptor_Ubic_Distrito"].ToString();
				Ubicacion.OtrasSenas = orFE["Receptor_Ubic_OtrasSenas"].ToString();
				Receptor.Ubicacion = Ubicacion;
				if (!string.IsNullOrEmpty(orFE["Receptor_Tel_NumTelefono"].ToString()))
				{
					Telefono.CodigoPais = orFE["Receptor_Tel_CodigoPais"].ToString();
					Telefono.NumTelefono = orFE["Receptor_Tel_NumTelefono"].ToString();
					Receptor.Telefono = Telefono;
				}
				else
				{
					Receptor.Telefono = null;
				}
				Fax.CodigoPais = orFE["Receptor_Fax_CodigoPais"].ToString();
				Fax.NumTelefono = orFE["Receptor_Fax_NumTelefono"].ToString();
				Receptor.CorreoElectronico = orFE["Receptor_CorreoElectronico"].ToString();
				if (string.IsNullOrEmpty(orFE["Receptor_CorreoElectronico"].ToString()) || string.IsNullOrEmpty(orFE["Receptor_Id_Numero"].ToString()))
				{
					Receptor.CorreoElectronico = "sincorreo@correo.sin";
					if (string.IsNullOrEmpty(orFE["Receptor_Id_Numero"].ToString()))
					{
						Receptor.Identificacion.Numero = "11111111111";
						Receptor.Identificacion.Tipo = "01";
					}
					FE.Receptor = Receptor;
					FE.CondicionVenta = "01";
				}
				else
				{
					FE.Receptor = Receptor;
					FE.CondicionVenta = orFE["CondicionVenta"].ToString();
					if (!string.IsNullOrEmpty(orFE["PlazoCredito"].ToString()) && Math.Round(decimal.Parse(orFE["PlazoCredito"].ToString()), 5) > 0m)
					{
						FE.PlazoCredito = orFE["PlazoCredito"].ToString();
					}
				}
				short num = 1;
				try
				{
					string commandText = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO_TIPO, CODIGO_COD, CANTIDAD, \r\n                                       UNIDADMEDIDA, UNIDADMEDIDACOMERCIAL, DETALLE, \r\n                                       PRECIOUNITARIO, MONTOTOTAL, MONTODESCUENTO, \r\n                                       NATURALEZADESCUENTO, SUBTOTAL, TOTALIMPUESTOS, \r\n                                       MONTOTOTALLINEA, SUGERIDO, MED_IMP, \r\n                                       PRECIO_IMP, BASEIMPONIBLE, PARTIDAARANCELARIA, \r\n                                       CLASIFICACION, COD_CABYS,CODIGO_DESCUENTO,IVACOBRADOFABRICA,IVAASUMIDOEMISOR,\r\n                                       REG_MEDICAMENTO,FOR_FARMACEUTICA,CODIGO_COMBO,CODIGO_BONIF,LINEACOMBO FROM VENDOCDETFED \r\n                                       WHERE (CODIGO_COMBO IS NULL OR CODIGO_COD=CODIGO_COMBO OR CODIGO_BONIF IS NOT NULL) AND CLAVE = '" + FE.Clave + "' ORDER BY LINEADETALLE";
					OracleCommand oracleCommand = oc.CreateCommand();
					oracleCommand.CommandText = commandText;
					OracleDataReader oracleDataReader = oracleCommand.ExecuteReader();
					List<LineaDetalle> list = new List<LineaDetalle>();
					while (oracleDataReader.Read())
					{
						List<LineaDetalleSurtido> list2 = null;
						LineaDetalle = new LineaDetalle();
						LineaDetalle.NumeroLinea = num;
						if (oracleDataReader["COD_CABYS"].ToString() != null && oracleDataReader["COD_CABYS"].ToString().Trim().Length > 0)
						{
							LineaDetalle.CodigoCABYS = oracleDataReader["COD_CABYS"].ToString().Trim();
						}
						if (oracleDataReader["REG_MEDICAMENTO"].ToString() != null && oracleDataReader["REG_MEDICAMENTO"].ToString().Trim().Length > 0)
						{
							LineaDetalle.RegistroMedicamento = oracleDataReader["REG_MEDICAMENTO"].ToString().Trim();
						}
						if (oracleDataReader["FOR_FARMACEUTICA"].ToString() != null && oracleDataReader["FOR_FARMACEUTICA"].ToString().Trim().Length > 0)
						{
							LineaDetalle.FormaFarmaceutica = oracleDataReader["FOR_FARMACEUTICA"].ToString().Trim();
						}
						LineaDetalle.Cantidad = decimal.Parse(oracleDataReader["CANTIDAD"].ToString());
						LineaDetalle.UnidadMedida = oracleDataReader["UNIDADMEDIDA"].ToString();
						LineaDetalle.Detalle = oracleDataReader["DETALLE"].ToString();
						LineaDetalle.PrecioUnitario = Math.Round(decimal.Parse(oracleDataReader["PRECIOUNITARIO"].ToString()), 5);
						if (!string.IsNullOrEmpty(oracleDataReader["CODIGO_COMBO"].ToString()) && string.IsNullOrEmpty(oracleDataReader["CODIGO_BONIF"].ToString()))
						{
							string commandText2 = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO_TIPO, CODIGO_COD, CANTIDAD, \r\n                                       UNIDADMEDIDA, UNIDADMEDIDACOMERCIAL, DETALLE, \r\n                                       PRECIOUNITARIO, MONTOTOTAL, MONTODESCUENTO, \r\n                                       NATURALEZADESCUENTO, SUBTOTAL, TOTALIMPUESTOS, \r\n                                       MONTOTOTALLINEA, SUGERIDO, MED_IMP, \r\n                                       PRECIO_IMP, BASEIMPONIBLE, PARTIDAARANCELARIA, \r\n                                       CLASIFICACION, COD_CABYS,CODIGO_DESCUENTO,IVACOBRADOFABRICA,IVAASUMIDOEMISOR,\r\n                                       REG_MEDICAMENTO,FOR_FARMACEUTICA,CODIGO_COMBO,CODIGO_BONIF,LINEACOMBO FROM VENDOCDETFED \r\n                                       WHERE CODIGO_COD<>CODIGO_COMBO AND (CODIGO_COMBO ='" + oracleDataReader["CODIGO_COMBO"].ToString() + "' and CODIGO_BONIF IS  NULL) AND CLAVE = '" + FE.Clave + "' ORDER BY LINEADETALLE";
							LineaDetalle.Cantidad = 1m;
							OracleCommand oracleCommand2 = oc.CreateCommand();
							oracleCommand2.CommandText = commandText2;
							OracleDataReader oracleDataReader2 = oracleCommand2.ExecuteReader();
							CodigoComercialSurtido codigoComercialSurtido = null;
							decimal value = default(decimal);
							decimal num2 = default(decimal);
							decimal subTotal = default(decimal);
							decimal num3 = default(decimal);
							decimal value2 = default(decimal);
							decimal num4 = default(decimal);
							decimal num5 = default(decimal);
							while (oracleDataReader2.Read())
							{
								LineaDetalleSurtido lineaDetalleSurtido = new LineaDetalleSurtido();
								codigoComercialSurtido = null;
								codigoComercialSurtido = new CodigoComercialSurtido();
								codigoComercialSurtido.CodigoSurtido = oracleDataReader2["CODIGO_COD"].ToString();
								codigoComercialSurtido.TipoSurtido = oracleDataReader2["CODIGO_TIPO"].ToString();
								lineaDetalleSurtido.CodigoComercialSurtido = codigoComercialSurtido;
								if (oracleDataReader2["COD_CABYS"].ToString() != null && oracleDataReader2["COD_CABYS"].ToString().Trim().Length > 0)
								{
									lineaDetalleSurtido.CodigoCABYSSurtido = oracleDataReader2["COD_CABYS"].ToString().Trim();
								}
								lineaDetalleSurtido.CantidadSurtido = decimal.Parse(oracleDataReader2["CANTIDAD"].ToString());
								lineaDetalleSurtido.UnidadMedidaSurtido = oracleDataReader2["UNIDADMEDIDA"].ToString();
								lineaDetalleSurtido.DetalleSurtido = oracleDataReader2["DETALLE"].ToString();
								lineaDetalleSurtido.PrecioUnitarioSurtido = Math.Round(decimal.Parse(oracleDataReader2["PRECIOUNITARIO"].ToString()), 5);
								num4 += lineaDetalleSurtido.PrecioUnitarioSurtido * lineaDetalleSurtido.CantidadSurtido;
								value2 += Math.Round(decimal.Parse(oracleDataReader2["MONTOTOTALLINEA"].ToString()), 5);
								lineaDetalleSurtido.MontoTotalSurtido = Math.Round(decimal.Parse(oracleDataReader2["MONTOTOTAL"].ToString()), 5);
								num2 += lineaDetalleSurtido.MontoTotalSurtido;
								lineaDetalleSurtido.SubTotalSurtido = Math.Round(decimal.Parse(oracleDataReader2["SUBTOTAL"].ToString()), 5);
								subTotal += lineaDetalleSurtido.SubTotalSurtido;
								if (Math.Round(decimal.Parse(oracleDataReader2["BASEIMPONIBLE"].ToString()), 5) > 0m)
								{
									lineaDetalleSurtido.BaseImponibleSurtido = Math.Round(decimal.Parse(oracleDataReader2["BASEIMPONIBLE"].ToString()), 5);
									value += lineaDetalleSurtido.BaseImponibleSurtido.Value;
								}
								if (Math.Round(decimal.Parse(oracleDataReader2["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
								{
									lineaDetalleSurtido.IVACobradoFabricaSurtido = Math.Round(decimal.Parse(oracleDataReader2["IVACOBRADOFABRICA"].ToString()), 5);
								}
								DescuentoSurtido descuentoSurtido = null;
								if (!string.IsNullOrEmpty(oracleDataReader2["MONTODESCUENTO"].ToString()) && Math.Round(decimal.Parse(oracleDataReader2["MONTODESCUENTO"].ToString()), 5) > 0m)
								{
									descuentoSurtido = new DescuentoSurtido();
									descuentoSurtido.MontoDescuentoSurtido = Math.Round(decimal.Parse(oracleDataReader2["MONTODESCUENTO"].ToString()), 5);
									num5 += descuentoSurtido.MontoDescuentoSurtido;
									descuentoSurtido.CodigoDescuentoSurtido = oracleDataReader2["CODIGO_DESCUENTO"].ToString();
									lineaDetalleSurtido.DescuentoSurtido = descuentoSurtido;
									descuentoSurtido = null;
								}
								try
								{
									string commandText3 = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO, TARIFA, MONTO, \r\n                                       EXONERA_TIPODOC, EXONERA_NUMDOC, EXONERA_NOMINSTIT, \r\n                                       EXONERA_FECHAEMISION, EXONERA_MONTOIMP, EXONERA_PORCCOMPRA, \r\n                                       CODIGOTARIFA, FACTORIVA FROM VENDOCDETIMPFED WHERE Clave = '" + FE.Clave + "' AND LineaDetalle = " + oracleDataReader2["LINEADETALLE"].ToString();
									OracleCommand oracleCommand3 = oc.CreateCommand();
									oracleCommand3.CommandText = commandText3;
									OracleDataReader oracleDataReader3 = oracleCommand3.ExecuteReader();
									ImpuestoSurtido impuestoSurtido = null;
									ImpuestoSurtido impuestoSurtido2 = null;
									while (oracleDataReader3.Read())
									{
										impuestoSurtido2 = new ImpuestoSurtido();
										impuestoSurtido2.CodigoImpuestoSurtido = oracleDataReader3["CODIGO"].ToString();
										impuestoSurtido2.CodigoTarifaIVASurtido = oracleDataReader3["CODIGOTARIFA"].ToString();
										if (!string.IsNullOrEmpty(oracleDataReader3["TARIFA"].ToString()))
										{
											impuestoSurtido2.TarifaSurtido = Math.Round(Convert.ToDouble(oracleDataReader3["TARIFA"]), 5);
										}
										impuestoSurtido2.MontoImpuestoSurtido = Math.Round(decimal.Parse(oracleDataReader3["MONTO"].ToString()), 5);
										num3 += impuestoSurtido2.MontoImpuestoSurtido;
										if (impuestoSurtido2 != null)
										{
											impuestoSurtido = impuestoSurtido2;
										}
									}
									lineaDetalleSurtido.ImpuestoSurtido = impuestoSurtido;
									oracleDataReader3.Close();
								}
								catch (Exception ex)
								{
									WriteMessageOnLog("ERROR orivaSurt: " + ex.Message);
								}
								if (list2 == null)
								{
									list2 = new List<LineaDetalleSurtido>();
								}
								list2.Add(lineaDetalleSurtido);
							}
							LineaDetalle.BaseImponible = value;
							LineaDetalle.MontoTotal = num2 - num5;
							LineaDetalle.SubTotal = subTotal;
							LineaDetalle.PrecioUnitario = num4 - num5;
							Impuesto impuesto = null;
							impuesto = new Impuesto();
							impuesto.Codigo = "01";
							impuesto.Monto = num3;
							LineaDetalle.Impuesto = impuesto;
							LineaDetalle.ImpuestoNeto = num3;
							LineaDetalle.MontoTotalLinea = value2;
							LineaDetalle.ImpuestoAsumidoEmisorFabrica = default(decimal);
							if (list2 != null)
							{
								LineaDetalle.DetalleSurtido = list2;
							}
							CodigoComercial = null;
							CodigoComercial = new CodigoComercialType();
							CodigoComercial.Codigo = oracleDataReader["CODIGO_COD"].ToString();
							CodigoComercial.Tipo = "03";
							LineaDetalle.CodigoComercial = CodigoComercial;
						}
						else
						{
							CodigoComercial = null;
							CodigoComercial = new CodigoComercialType();
							CodigoComercial.Codigo = oracleDataReader["CODIGO_COD"].ToString();
							CodigoComercial.Tipo = oracleDataReader["CODIGO_TIPO"].ToString();
							LineaDetalle.CodigoComercial = CodigoComercial;
							LineaDetalle.MontoTotal = Math.Round(decimal.Parse(oracleDataReader["MONTOTOTAL"].ToString()), 5);
							LineaDetalle.SubTotal = Math.Round(decimal.Parse(oracleDataReader["SUBTOTAL"].ToString()), 5);
							if (Math.Round(decimal.Parse(oracleDataReader["BASEIMPONIBLE"].ToString()), 5) > 0m)
							{
								LineaDetalle.BaseImponible = Math.Round(decimal.Parse(oracleDataReader["BASEIMPONIBLE"].ToString()), 5);
							}
							if (Math.Round(decimal.Parse(oracleDataReader["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
							{
								LineaDetalle.IVACobradoFabrica = Math.Round(decimal.Parse(oracleDataReader["IVACOBRADOFABRICA"].ToString()), 5);
							}
							if (Math.Round(decimal.Parse(oracleDataReader["IVAASUMIDOEMISOR"].ToString()), 5) >= 0m)
							{
								LineaDetalle.ImpuestoAsumidoEmisorFabrica = Math.Round(decimal.Parse(oracleDataReader["IVAASUMIDOEMISOR"].ToString()), 5);
							}
							Descuento descuento = null;
							if (!string.IsNullOrEmpty(oracleDataReader["MONTODESCUENTO"].ToString()) && Math.Round(decimal.Parse(oracleDataReader["MONTODESCUENTO"].ToString()), 5) > 0m)
							{
								descuento = new Descuento();
								descuento.MontoDescuento = Math.Round(decimal.Parse(oracleDataReader["MONTODESCUENTO"].ToString()), 5);
								descuento.NaturalezaDescuento = oracleDataReader["NATURALEZADESCUENTO"].ToString();
								descuento.CodigoDescuento = oracleDataReader["CODIGO_DESCUENTO"].ToString();
								LineaDetalle.Descuento = descuento;
								descuento = null;
							}
						}
						if (string.IsNullOrEmpty(oracleDataReader["CODIGO_COMBO"].ToString()) || !string.IsNullOrEmpty(oracleDataReader["CODIGO_BONIF"].ToString()))
						{
							try
							{
								commandText = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO, TARIFA, MONTO, \r\n                                       EXONERA_TIPODOC, EXONERA_NUMDOC, EXONERA_NOMINSTIT, \r\n                                       EXONERA_FECHAEMISION, EXONERA_MONTOIMP, EXONERA_PORCCOMPRA, \r\n                                       CODIGOTARIFA, FACTORIVA FROM VENDOCDETIMPFED WHERE Clave = '" + FE.Clave + "' AND LineaDetalle = " + oracleDataReader["LINEADETALLE"].ToString();
								OracleCommand oracleCommand4 = oc.CreateCommand();
								oracleCommand4.CommandText = commandText;
								OracleDataReader oracleDataReader4 = oracleCommand4.ExecuteReader();
								decimal value3 = default(decimal);
								Impuesto impuesto2 = null;
								bool flag2 = false;
								while (oracleDataReader4.Read())
								{
									Impuesto = new Impuesto();
									Impuesto.Codigo = oracleDataReader4["CODIGO"].ToString();
									Impuesto.CodigoTarifaIVA = oracleDataReader4["CODIGOTARIFA"].ToString();
									if (!string.IsNullOrEmpty(oracleDataReader4["TARIFA"].ToString()))
									{
										Impuesto.Tarifa = Math.Round(Convert.ToDouble(oracleDataReader4["TARIFA"]), 5);
									}
									Impuesto.Monto = Math.Round(decimal.Parse(oracleDataReader4["MONTO"].ToString()), 5);
									value3 += Impuesto.Monto;
									Exoneracion = null;
									flag2 = false;
									if (!string.IsNullOrEmpty(oracleDataReader4["EXONERA_TIPODOC"].ToString()))
									{
										Exoneracion = new ExoneracionType();
										Exoneracion.TipoDocumentoEX1 = oracleDataReader4["EXONERA_TIPODOC"].ToString();
										Exoneracion.NumeroDocumento = oracleDataReader4["EXONERA_NUMDOC"].ToString();
										Exoneracion.NombreInstitucion = oracleDataReader4["EXONERA_NOMINSTIT"].ToString();
										Exoneracion.FechaEmisionEX = oracleDataReader4["EXONERA_FECHAEMISION"].ToString();
										if (!string.IsNullOrEmpty(oracleDataReader4["EXONERA_MONTOIMP"].ToString()))
										{
											Exoneracion.MontoExoneracion = Math.Round(decimal.Parse(oracleDataReader4["EXONERA_MONTOIMP"].ToString()), 5);
										}
										if (!string.IsNullOrEmpty(oracleDataReader4["EXONERA_PORCCOMPRA"].ToString()))
										{
											Exoneracion.TarifaExonerada = Convert.ToInt16(oracleDataReader4["EXONERA_PORCCOMPRA"]);
										}
										flag2 = true;
										value3 -= Exoneracion.MontoExoneracion;
									}
									if (flag2)
									{
										Impuesto.Exoneracion = Exoneracion;
									}
									if (Impuesto != null)
									{
										impuesto2 = Impuesto;
									}
								}
								LineaDetalle.Impuesto = impuesto2;
								LineaDetalle.ImpuestoNeto = value3;
								LineaDetalle.MontoTotalLinea = Math.Round(decimal.Parse(oracleDataReader["MONTOTOTALLINEA"].ToString()), 5);
								oracleDataReader4.Close();
							}
							catch (Exception ex2)
							{
								WriteMessageOnLog("ERROR orFEDETTAX: " + ex2.Message);
							}
						}
						list.Add(LineaDetalle);
						num++;
					}
					FE.DetalleServicio = list;
					oracleDataReader.Close();
				}
				catch (Exception ex3)
				{
					WriteMessageOnLog("ERROR orFEDET: " + ex3.Message);
				}
				CodigoTipoMonedaType codigoTipoMonedaType = new CodigoTipoMonedaType();
				codigoTipoMonedaType.CodigoMoneda = orFE["CodigoMoneda"].ToString();
				codigoTipoMonedaType.TipoCambio = Math.Round(decimal.Parse(orFE["TipoCambio"].ToString()), 5);
				ResumenFactura.CodigoTipoMoneda = codigoTipoMonedaType;
				if (!string.IsNullOrEmpty(orFE["TotalServGravados"].ToString()))
				{
					ResumenFactura.TotalServGravados = Math.Round(decimal.Parse(orFE["TotalServGravados"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFE["TOTALSERVEXENTOS"].ToString()))
				{
					ResumenFactura.TotalServExentos = Math.Round(decimal.Parse(orFE["TOTALSERVEXENTOS"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFE["TotalMercanciasGravadas"].ToString()))
				{
					ResumenFactura.TotalMercanciasGravadas = Math.Round(decimal.Parse(orFE["TotalMercanciasGravadas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFE["TotalMercanciasExentas"].ToString()))
				{
					ResumenFactura.TotalMercanciasExentas = Math.Round(decimal.Parse(orFE["TotalMercanciasExentas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFE["TotalGravado"].ToString()))
				{
					ResumenFactura.TotalGravado = Math.Round(decimal.Parse(orFE["TotalGravado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFE["TotalExento"].ToString()))
				{
					ResumenFactura.TotalExento = Math.Round(decimal.Parse(orFE["TotalExento"].ToString()), 5);
				}
				ResumenFactura.TotalVenta = Math.Round(decimal.Parse(orFE["TotalVenta"].ToString()), 5);
				if (!string.IsNullOrEmpty(orFE["TotalDescuentos"].ToString()))
				{
					ResumenFactura.TotalDescuentos = Math.Round(Math.Round(decimal.Parse(orFE["TotalDescuentos"].ToString()), 6), 5);
					ResumenFactura.TotalDescuentos = Math.Round(ResumenFactura.TotalDescuentos, 5);
				}
				ResumenFactura.TotalVentaNeta = Math.Round(decimal.Parse(orFE["TotalVentaNeta"].ToString()), 5);
				List<TotalImpuesto> list3 = null;
				try
				{
					string commandText4 = "SELECT  CODIGO, CODIGOTARIFA, sum(MONTO-EXONERA_MONTOIMP) monto FROM VENDOCDETIMPFED WHERE Clave = '" + FE.Clave + "' group by CODIGO, CODIGOTARIFA ORDER BY CODIGO, CODIGOTARIFA";
					OracleCommand oracleCommand5 = oc.CreateCommand();
					oracleCommand5.CommandText = commandText4;
					OracleDataReader oracleDataReader5 = oracleCommand5.ExecuteReader();
					list3 = new List<TotalImpuesto>();
					TotalImpuesto totalImpuesto = null;
					while (oracleDataReader5.Read())
					{
						totalImpuesto = new TotalImpuesto();
						totalImpuesto.Codigo = oracleDataReader5["CODIGO"].ToString();
						totalImpuesto.CodigoTarifaIVA = oracleDataReader5["CODIGOTARIFA"].ToString();
						totalImpuesto.TotalMontoImpuesto = Math.Round(decimal.Parse(oracleDataReader5["MONTO"].ToString()), 5);
						list3.Add(totalImpuesto);
					}
				}
				catch (Exception ex4)
				{
					WriteMessageOnLog("ERROR orFEREMIMP: " + ex4.Message);
				}
				ResumenFactura.TotalDesgloseImpuesto = new List<TotalImpuesto>();
				ResumenFactura.TotalDesgloseImpuesto = list3;
				if (!string.IsNullOrEmpty(orFE["TotalImpuesto"].ToString()))
				{
					ResumenFactura.TotalImpuesto = Math.Round(decimal.Parse(orFE["TotalImpuesto"].ToString()), 5);
				}
				List<MedioPagoType> list4 = null;
				try
				{
					string commandText5 = "SELECT CLAVE, CONCEPTO, nvl(TOTAL_MEDIO_PAGO,0) TOTAL_MEDIO_PAGO FROM VENDOCMEDIOSPAGO WHERE Clave = '" + FE.Clave + "'";
					OracleCommand oracleCommand6 = oc.CreateCommand();
					oracleCommand6.CommandText = commandText5;
					OracleDataReader oracleDataReader6 = oracleCommand6.ExecuteReader();
					while (oracleDataReader6.Read())
					{
						MedioPagoType medioPagoType = new MedioPagoType();
						medioPagoType.TipoMedioPago = oracleDataReader6["CONCEPTO"].ToString();
						medioPagoType.TotalMedioPago = Math.Round(Convert.ToDecimal(orFE["TotalComprobante"].ToString()), 5);
						if (list4 == null)
						{
							list4 = new List<MedioPagoType>();
						}
						if (medioPagoType.TotalMedioPago > 0m)
						{
							list4.Add(medioPagoType);
						}
					}
				}
				catch (Exception ex5)
				{
					WriteMessageOnLog("ERROR oraCommFEMEDPAGOS: " + ex5.Message);
				}
				if (list4 != null)
				{
					ResumenFactura.MedioPago = new List<MedioPagoType>();
					ResumenFactura.MedioPago = list4;
				}
				ResumenFactura.TotalComprobante = Math.Round(Convert.ToDecimal(orFE["TotalComprobante"].ToString()), 5);
				if (!string.IsNullOrEmpty(orFE["TotalExonerado"].ToString()))
				{
					ResumenFactura.TotalExonerado = Math.Round(decimal.Parse(orFE["TotalExonerado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFE["TotalIVADevuelto"].ToString()))
				{
					ResumenFactura.TotalIVADevuelto = Math.Round(decimal.Parse(orFE["TotalIVADevuelto"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFE["TotalServExonerado"].ToString()))
				{
					ResumenFactura.TotalServExonerado = Math.Round(decimal.Parse(orFE["TotalServExonerado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFE["TotalMercExonerada"].ToString()))
				{
					ResumenFactura.TotalMercExonerada = Math.Round(decimal.Parse(orFE["TotalMercExonerada"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFE["TotalOtrosCargos"].ToString()))
				{
					ResumenFactura.TotalOtrosCargos = Math.Round(decimal.Parse(orFE["TotalOtrosCargos"].ToString()), 5);
				}
				if (Math.Round(decimal.Parse(orFE["TOTALSERVNOSUJETO"].ToString()), 5) > 0m && !string.IsNullOrEmpty(orFE["TOTALSERVNOSUJETO"].ToString()))
				{
					ResumenFactura.TotalServNoSujeto = Math.Round(decimal.Parse(orFE["TOTALSERVNOSUJETO"].ToString()), 5);
				}
				if (Math.Round(decimal.Parse(orFE["TOTALMERCNOSUJETA"].ToString()), 5) > 0m && !string.IsNullOrEmpty(orFE["TOTALMERCNOSUJETA"].ToString()))
				{
					ResumenFactura.TotalMercNoSujeta = Math.Round(decimal.Parse(orFE["TOTALMERCNOSUJETA"].ToString()), 5);
				}
				if (Math.Round(decimal.Parse(orFE["TOTALNOSUJETO"].ToString()), 5) > 0m && !string.IsNullOrEmpty(orFE["TOTALNOSUJETO"].ToString()))
				{
					ResumenFactura.TotalNoSujeto = Math.Round(decimal.Parse(orFE["TOTALNOSUJETO"].ToString()), 5);
				}
				FE.ResumenFactura = ResumenFactura;
				ResumenFactura = null;
				bool flag3 = false;
				if (!string.IsNullOrEmpty(orFE["INFOREF_NUMERO"].ToString()))
				{
					InformacionReferencia.TipoDocIR = orFE["InfoRef_TipoDoc"].ToString();
					InformacionReferencia.Numero = orFE["InfoRef_Numero"].ToString();
					InformacionReferencia.FechaEmisionIR = orFE["InfoRef_FechaEmision"].ToString();
					InformacionReferencia.Codigo = orFE["InfoRef_Codigo"].ToString();
					InformacionReferencia.Razon = orFE["InfoRef_Razon"].ToString();
					flag3 = true;
				}
				if (flag3)
				{
					FE.InformacionReferencia = InformacionReferencia;
				}
				try
				{
					string commandText6 = "SELECT * FROM vendocotrfed WHERE Clave = '" + FE.Clave + "' ORDER BY LINEADETALLE";
					OracleCommand oracleCommand7 = oc.CreateCommand();
					oracleCommand7.CommandText = commandText6;
					OracleDataReader oracleDataReader7 = oracleCommand7.ExecuteReader();
					List<OtroTexto> list5 = new List<OtroTexto>();
					while (oracleDataReader7.Read())
					{
						OtroTexto otroTexto = new OtroTexto();
						otroTexto.codigo = oracleDataReader7["NOMBRECAMPO"].ToString();
						otroTexto.Value = oracleDataReader7["valorcampo"].ToString();
						list5.Add(otroTexto);
					}
					if (!string.IsNullOrEmpty(orFE["OBSERVACION"].ToString()))
					{
						OtroTexto otroTexto2 = new OtroTexto();
						otroTexto2.Value = orFE["OBSERVACION"].ToString();
						list5.Add(otroTexto2);
						otroTexto2 = null;
					}
					if (list5.Count > 0)
					{
						FE.Otros = list5;
					}
				}
				catch (Exception ex6)
				{
					WriteMessageOnLog("ERROR orFEDETOTROS: " + ex6.Message);
				}
			}
			catch (Exception ex7)
			{
				WriteMessageOnLog("ERROR LoadValuesToFE: " + ex7.Message);
			}
		}

		private void LoadValuesToTE(OracleConnection oc, OracleDataReader orTE)
		{
			try
			{
				Initialize_DataModels("04");
				TE.Clave = orTE["Clave"].ToString();
				TE.NumeroConsecutivo = orTE["NumeroConsecutivo"].ToString();
				TE.FechaEmision = orTE["FechaEmision"].ToString();
				TE.CodigoActividadEmisor = orTE["COD_ACTIVIDAD"].ToString();
				TE.ProveedorSistemas = orTE["PROVEEDOR_SISTEMAS"].ToString();
				Emisor.Nombre = orTE["Emisor_Nombre"].ToString();
				Identificacion.Tipo = orTE["Emisor_Id_Tipo"].ToString();
				Identificacion.Numero = orTE["Emisor_Id_Numero"].ToString();
				Emisor.Identificacion = Identificacion;
				Emisor.NombreComercial = orTE["Emisor_NombreComercial"].ToString();
				Ubicacion.Provincia = orTE["Emisor_Ubic_Provincia"].ToString();
				Ubicacion.Canton = orTE["Emisor_Ubic_Canton"].ToString();
				Ubicacion.Distrito = orTE["Emisor_Ubic_Distrito"].ToString();
				Ubicacion.OtrasSenas = orTE["Emisor_Ubic_OtrasSenas"].ToString();
				Emisor.Ubicacion = Ubicacion;
				Telefono.CodigoPais = orTE["Emisor_Tel_CodigoPais"].ToString();
				Telefono.NumTelefono = orTE["Emisor_Tel_NumTelefono"].ToString();
				Emisor.Telefono = Telefono;
				Fax.CodigoPais = orTE["Emisor_Fax_CodigoPais"].ToString();
				Fax.NumTelefono = orTE["Emisor_Fax_NumTelefono"].ToString();
				Emisor.CorreoElectronico = orTE["Emisor_CorreoElectronico"].ToString();
				TE.Emisor = Emisor;
				Identificacion = new IdentificacionType();
				Ubicacion = new UbicacionType();
				Telefono = new TelefonoType();
				Fax = new FaxType();
				Receptor.Nombre = orTE["Receptor_Nombre"].ToString();
				Identificacion.Tipo = orTE["Receptor_Id_Tipo"].ToString();
				Identificacion.Numero = orTE["Receptor_Id_Numero"].ToString();
				Receptor.Identificacion = Identificacion;
				Receptor.NombreComercial = orTE["Receptor_NombreComercial"].ToString();
				Ubicacion.Provincia = orTE["Receptor_Ubic_Provincia"].ToString();
				Ubicacion.Canton = orTE["Receptor_Ubic_Canton"].ToString();
				Ubicacion.Distrito = orTE["Receptor_Ubic_Distrito"].ToString();
				Ubicacion.OtrasSenas = orTE["Receptor_Ubic_OtrasSenas"].ToString();
				Receptor.Ubicacion = Ubicacion;
				if (!string.IsNullOrEmpty(orTE["Receptor_Tel_NumTelefono"].ToString()))
				{
					Telefono.CodigoPais = orTE["Receptor_Tel_CodigoPais"].ToString();
					Telefono.NumTelefono = orTE["Receptor_Tel_NumTelefono"].ToString();
					Receptor.Telefono = Telefono;
				}
				else
				{
					Receptor.Telefono = null;
				}
				Fax.CodigoPais = orTE["Receptor_Fax_CodigoPais"].ToString();
				Fax.NumTelefono = orTE["Receptor_Fax_NumTelefono"].ToString();
				Receptor.CorreoElectronico = orTE["Receptor_CorreoElectronico"].ToString();
				if (string.IsNullOrEmpty(orTE["Receptor_CorreoElectronico"].ToString()) || string.IsNullOrEmpty(orTE["Receptor_Id_Numero"].ToString()))
				{
					TE.Receptor = null;
				}
				else
				{
					TE.Receptor = Receptor;
				}
				TE.CondicionVenta = orTE["CondicionVenta"].ToString();
				if (!string.IsNullOrEmpty(orTE["PlazoCredito"].ToString()) && Math.Round(decimal.Parse(orTE["PlazoCredito"].ToString()), 5) > 0m)
				{
					TE.PlazoCredito = orTE["PlazoCredito"].ToString();
				}
				short num = 1;
				try
				{
					string commandText = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO_TIPO, CODIGO_COD, CANTIDAD, \r\n                                       UNIDADMEDIDA, UNIDADMEDIDACOMERCIAL, DETALLE, \r\n                                       PRECIOUNITARIO, MONTOTOTAL, MONTODESCUENTO, \r\n                                       NATURALEZADESCUENTO, SUBTOTAL, TOTALIMPUESTOS, \r\n                                       MONTOTOTALLINEA, SUGERIDO, MED_IMP, \r\n                                       PRECIO_IMP, BASEIMPONIBLE, PARTIDAARANCELARIA, \r\n                                       CLASIFICACION, COD_CABYS,CODIGO_DESCUENTO,IVACOBRADOFABRICA,IVAASUMIDOEMISOR,\r\n                                       REG_MEDICAMENTO,FOR_FARMACEUTICA,CODIGO_COMBO,CODIGO_BONIF,LINEACOMBO FROM VENDOCDETFED \r\n                                       WHERE (CODIGO_COMBO IS NULL OR CODIGO_COD=CODIGO_COMBO OR CODIGO_BONIF IS NOT NULL) AND CLAVE = '" + TE.Clave + "' ORDER BY LINEADETALLE";
					OracleCommand oracleCommand = oc.CreateCommand();
					oracleCommand.CommandText = commandText;
					OracleDataReader oracleDataReader = oracleCommand.ExecuteReader();
					List<LineaDetalle> list = new List<LineaDetalle>();
					while (oracleDataReader.Read())
					{
						List<LineaDetalleSurtido> list2 = null;
						LineaDetalle = new LineaDetalle();
						LineaDetalle.NumeroLinea = num;
						if (oracleDataReader["COD_CABYS"].ToString() != null && oracleDataReader["COD_CABYS"].ToString().Trim().Length > 0)
						{
							LineaDetalle.CodigoCABYS = oracleDataReader["COD_CABYS"].ToString().Trim();
						}
						if (oracleDataReader["REG_MEDICAMENTO"].ToString() != null && oracleDataReader["REG_MEDICAMENTO"].ToString().Trim().Length > 0)
						{
							LineaDetalle.RegistroMedicamento = oracleDataReader["REG_MEDICAMENTO"].ToString().Trim();
						}
						if (oracleDataReader["FOR_FARMACEUTICA"].ToString() != null && oracleDataReader["FOR_FARMACEUTICA"].ToString().Trim().Length > 0)
						{
							LineaDetalle.FormaFarmaceutica = oracleDataReader["FOR_FARMACEUTICA"].ToString().Trim();
						}
						LineaDetalle.Cantidad = decimal.Parse(oracleDataReader["CANTIDAD"].ToString());
						LineaDetalle.UnidadMedida = oracleDataReader["UNIDADMEDIDA"].ToString();
						LineaDetalle.Detalle = oracleDataReader["DETALLE"].ToString();
						LineaDetalle.PrecioUnitario = Math.Round(decimal.Parse(oracleDataReader["PRECIOUNITARIO"].ToString()), 5);
						if (!string.IsNullOrEmpty(oracleDataReader["CODIGO_COMBO"].ToString()) && string.IsNullOrEmpty(oracleDataReader["CODIGO_BONIF"].ToString()))
						{
							string commandText2 = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO_TIPO, CODIGO_COD, CANTIDAD, \r\n                                       UNIDADMEDIDA, UNIDADMEDIDACOMERCIAL, DETALLE, \r\n                                       PRECIOUNITARIO, MONTOTOTAL, MONTODESCUENTO, \r\n                                       NATURALEZADESCUENTO, SUBTOTAL, TOTALIMPUESTOS, \r\n                                       MONTOTOTALLINEA, SUGERIDO, MED_IMP, \r\n                                       PRECIO_IMP, BASEIMPONIBLE, PARTIDAARANCELARIA, \r\n                                       CLASIFICACION, COD_CABYS,CODIGO_DESCUENTO,IVACOBRADOFABRICA,IVAASUMIDOEMISOR,\r\n                                       REG_MEDICAMENTO,FOR_FARMACEUTICA,CODIGO_COMBO,CODIGO_BONIF,LINEACOMBO FROM VENDOCDETFED \r\n                                       WHERE CODIGO_COD<>CODIGO_COMBO AND (CODIGO_COMBO ='" + oracleDataReader["CODIGO_COMBO"].ToString() + "' and CODIGO_BONIF IS  NULL) AND CLAVE = '" + TE.Clave + "' ORDER BY LINEADETALLE";
							LineaDetalle.Cantidad = 1m;
							OracleCommand oracleCommand2 = oc.CreateCommand();
							oracleCommand2.CommandText = commandText2;
							OracleDataReader oracleDataReader2 = oracleCommand2.ExecuteReader();
							CodigoComercialSurtido codigoComercialSurtido = null;
							decimal value = default(decimal);
							decimal num2 = default(decimal);
							decimal subTotal = default(decimal);
							decimal num3 = default(decimal);
							decimal value2 = default(decimal);
							decimal num4 = default(decimal);
							decimal num5 = default(decimal);
							while (oracleDataReader2.Read())
							{
								LineaDetalleSurtido lineaDetalleSurtido = new LineaDetalleSurtido();
								codigoComercialSurtido = null;
								codigoComercialSurtido = new CodigoComercialSurtido();
								codigoComercialSurtido.CodigoSurtido = oracleDataReader2["CODIGO_COD"].ToString();
								codigoComercialSurtido.TipoSurtido = oracleDataReader2["CODIGO_TIPO"].ToString();
								lineaDetalleSurtido.CodigoComercialSurtido = codigoComercialSurtido;
								if (oracleDataReader2["COD_CABYS"].ToString() != null && oracleDataReader2["COD_CABYS"].ToString().Trim().Length > 0)
								{
									lineaDetalleSurtido.CodigoCABYSSurtido = oracleDataReader2["COD_CABYS"].ToString().Trim();
								}
								lineaDetalleSurtido.CantidadSurtido = decimal.Parse(oracleDataReader2["CANTIDAD"].ToString());
								lineaDetalleSurtido.UnidadMedidaSurtido = oracleDataReader2["UNIDADMEDIDA"].ToString();
								lineaDetalleSurtido.DetalleSurtido = oracleDataReader2["DETALLE"].ToString();
								lineaDetalleSurtido.PrecioUnitarioSurtido = Math.Round(decimal.Parse(oracleDataReader2["PRECIOUNITARIO"].ToString()), 5);
								num4 += lineaDetalleSurtido.PrecioUnitarioSurtido * lineaDetalleSurtido.CantidadSurtido;
								value2 += Math.Round(decimal.Parse(oracleDataReader2["MONTOTOTALLINEA"].ToString()), 5);
								lineaDetalleSurtido.MontoTotalSurtido = Math.Round(decimal.Parse(oracleDataReader2["MONTOTOTAL"].ToString()), 5);
								num2 += lineaDetalleSurtido.MontoTotalSurtido;
								lineaDetalleSurtido.SubTotalSurtido = Math.Round(decimal.Parse(oracleDataReader2["SUBTOTAL"].ToString()), 5);
								subTotal += lineaDetalleSurtido.SubTotalSurtido;
								if (Math.Round(decimal.Parse(oracleDataReader2["BASEIMPONIBLE"].ToString()), 5) > 0m)
								{
									lineaDetalleSurtido.BaseImponibleSurtido = Math.Round(decimal.Parse(oracleDataReader2["BASEIMPONIBLE"].ToString()), 5);
									value += lineaDetalleSurtido.BaseImponibleSurtido.Value;
								}
								if (Math.Round(decimal.Parse(oracleDataReader2["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
								{
									lineaDetalleSurtido.IVACobradoFabricaSurtido = Math.Round(decimal.Parse(oracleDataReader2["IVACOBRADOFABRICA"].ToString()), 5);
								}
								DescuentoSurtido descuentoSurtido = null;
								if (!string.IsNullOrEmpty(oracleDataReader2["MONTODESCUENTO"].ToString()) && Math.Round(decimal.Parse(oracleDataReader2["MONTODESCUENTO"].ToString()), 5) > 0m)
								{
									descuentoSurtido = new DescuentoSurtido();
									descuentoSurtido.MontoDescuentoSurtido = Math.Round(decimal.Parse(oracleDataReader2["MONTODESCUENTO"].ToString()), 5);
									num5 += descuentoSurtido.MontoDescuentoSurtido;
									descuentoSurtido.CodigoDescuentoSurtido = oracleDataReader2["CODIGO_DESCUENTO"].ToString();
									lineaDetalleSurtido.DescuentoSurtido = descuentoSurtido;
									descuentoSurtido = null;
								}
								try
								{
									string commandText3 = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO, TARIFA, MONTO, \r\n                                       EXONERA_TIPODOC, EXONERA_NUMDOC, EXONERA_NOMINSTIT, \r\n                                       EXONERA_FECHAEMISION, EXONERA_MONTOIMP, EXONERA_PORCCOMPRA, \r\n                                       CODIGOTARIFA, FACTORIVA FROM VENDOCDETIMPFED WHERE Clave = '" + TE.Clave + "' AND LineaDetalle = " + oracleDataReader2["LINEADETALLE"].ToString();
									OracleCommand oracleCommand3 = oc.CreateCommand();
									oracleCommand3.CommandText = commandText3;
									OracleDataReader oracleDataReader3 = oracleCommand3.ExecuteReader();
									ImpuestoSurtido impuestoSurtido = null;
									ImpuestoSurtido impuestoSurtido2 = null;
									while (oracleDataReader3.Read())
									{
										impuestoSurtido2 = new ImpuestoSurtido();
										impuestoSurtido2.CodigoImpuestoSurtido = oracleDataReader3["CODIGO"].ToString();
										impuestoSurtido2.CodigoTarifaIVASurtido = oracleDataReader3["CODIGOTARIFA"].ToString();
										if (!string.IsNullOrEmpty(oracleDataReader3["TARIFA"].ToString()))
										{
											impuestoSurtido2.TarifaSurtido = Math.Round(Convert.ToDouble(oracleDataReader3["TARIFA"]), 5);
										}
										impuestoSurtido2.MontoImpuestoSurtido = Math.Round(decimal.Parse(oracleDataReader3["MONTO"].ToString()), 5);
										num3 += impuestoSurtido2.MontoImpuestoSurtido;
										if (impuestoSurtido2 != null)
										{
											impuestoSurtido = impuestoSurtido2;
										}
									}
									lineaDetalleSurtido.ImpuestoSurtido = impuestoSurtido;
									oracleDataReader3.Close();
								}
								catch (Exception ex)
								{
									WriteMessageOnLog("ERROR orivaSurt: " + ex.Message);
								}
								if (list2 == null)
								{
									list2 = new List<LineaDetalleSurtido>();
								}
								list2.Add(lineaDetalleSurtido);
							}
							LineaDetalle.BaseImponible = value;
							LineaDetalle.MontoTotal = num2 - num5;
							LineaDetalle.SubTotal = subTotal;
							LineaDetalle.PrecioUnitario = num4 - num5;
							LineaDetalle.ImpuestoAsumidoEmisorFabrica = default(decimal);
							Impuesto impuesto = null;
							impuesto = new Impuesto();
							impuesto.Codigo = "01";
							impuesto.Monto = num3;
							LineaDetalle.Impuesto = impuesto;
							LineaDetalle.ImpuestoNeto = num3;
							LineaDetalle.MontoTotalLinea = value2;
							if (list2 != null)
							{
								LineaDetalle.DetalleSurtido = list2;
							}
							CodigoComercial = null;
							CodigoComercial = new CodigoComercialType();
							CodigoComercial.Codigo = oracleDataReader["CODIGO_COD"].ToString();
							CodigoComercial.Tipo = "03";
							LineaDetalle.CodigoComercial = CodigoComercial;
						}
						else
						{
							CodigoComercial = null;
							CodigoComercial = new CodigoComercialType();
							CodigoComercial.Codigo = oracleDataReader["CODIGO_COD"].ToString();
							CodigoComercial.Tipo = oracleDataReader["CODIGO_TIPO"].ToString();
							LineaDetalle.CodigoComercial = CodigoComercial;
							LineaDetalle.MontoTotal = Math.Round(decimal.Parse(oracleDataReader["MONTOTOTAL"].ToString()), 5);
							LineaDetalle.SubTotal = Math.Round(decimal.Parse(oracleDataReader["SUBTOTAL"].ToString()), 5);
							if (Math.Round(decimal.Parse(oracleDataReader["BASEIMPONIBLE"].ToString()), 5) > 0m)
							{
								LineaDetalle.BaseImponible = Math.Round(decimal.Parse(oracleDataReader["BASEIMPONIBLE"].ToString()), 5);
							}
							if (Math.Round(decimal.Parse(oracleDataReader["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
							{
								LineaDetalle.IVACobradoFabrica = Math.Round(decimal.Parse(oracleDataReader["IVACOBRADOFABRICA"].ToString()), 5);
							}
							if (Math.Round(decimal.Parse(oracleDataReader["IVAASUMIDOEMISOR"].ToString()), 5) >= 0m)
							{
								LineaDetalle.ImpuestoAsumidoEmisorFabrica = Math.Round(decimal.Parse(oracleDataReader["IVAASUMIDOEMISOR"].ToString()), 5);
							}
							Descuento descuento = null;
							if (!string.IsNullOrEmpty(oracleDataReader["MONTODESCUENTO"].ToString()) && Math.Round(decimal.Parse(oracleDataReader["MONTODESCUENTO"].ToString()), 5) > 0m)
							{
								descuento = new Descuento();
								descuento.MontoDescuento = Math.Round(decimal.Parse(oracleDataReader["MONTODESCUENTO"].ToString()), 5);
								descuento.NaturalezaDescuento = oracleDataReader["NATURALEZADESCUENTO"].ToString();
								descuento.CodigoDescuento = oracleDataReader["CODIGO_DESCUENTO"].ToString();
								LineaDetalle.Descuento = descuento;
								descuento = null;
							}
						}
						if (string.IsNullOrEmpty(oracleDataReader["CODIGO_COMBO"].ToString()) || !string.IsNullOrEmpty(oracleDataReader["CODIGO_BONIF"].ToString()))
						{
							try
							{
								commandText = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO, TARIFA, MONTO, \r\n                                       EXONERA_TIPODOC, EXONERA_NUMDOC, EXONERA_NOMINSTIT, \r\n                                       EXONERA_FECHAEMISION, EXONERA_MONTOIMP, EXONERA_PORCCOMPRA, \r\n                                       CODIGOTARIFA, FACTORIVA FROM VENDOCDETIMPFED WHERE Clave = '" + TE.Clave + "' AND LineaDetalle = " + oracleDataReader["LINEADETALLE"].ToString();
								OracleCommand oracleCommand4 = oc.CreateCommand();
								oracleCommand4.CommandText = commandText;
								OracleDataReader oracleDataReader4 = oracleCommand4.ExecuteReader();
								decimal value3 = default(decimal);
								Impuesto impuesto2 = null;
								bool flag2 = false;
								while (oracleDataReader4.Read())
								{
									Impuesto = new Impuesto();
									Impuesto.Codigo = oracleDataReader4["CODIGO"].ToString();
									Impuesto.CodigoTarifaIVA = oracleDataReader4["CODIGOTARIFA"].ToString();
									if (!string.IsNullOrEmpty(oracleDataReader4["TARIFA"].ToString()))
									{
										Impuesto.Tarifa = Math.Round(Convert.ToDouble(oracleDataReader4["TARIFA"]), 5);
									}
									Impuesto.Monto = Math.Round(decimal.Parse(oracleDataReader4["MONTO"].ToString()), 5);
									value3 += Impuesto.Monto;
									Exoneracion = null;
									flag2 = false;
									if (!string.IsNullOrEmpty(oracleDataReader4["EXONERA_TIPODOC"].ToString()))
									{
										Exoneracion = new ExoneracionType();
										Exoneracion.TipoDocumentoEX1 = oracleDataReader4["EXONERA_TIPODOC"].ToString();
										Exoneracion.NumeroDocumento = oracleDataReader4["EXONERA_NUMDOC"].ToString();
										Exoneracion.NombreInstitucion = oracleDataReader4["EXONERA_NOMINSTIT"].ToString();
										Exoneracion.FechaEmisionEX = oracleDataReader4["EXONERA_FECHAEMISION"].ToString();
										if (!string.IsNullOrEmpty(oracleDataReader4["EXONERA_MONTOIMP"].ToString()))
										{
											Exoneracion.MontoExoneracion = Math.Round(decimal.Parse(oracleDataReader4["EXONERA_MONTOIMP"].ToString()), 5);
										}
										if (!string.IsNullOrEmpty(oracleDataReader4["EXONERA_PORCCOMPRA"].ToString()))
										{
											Exoneracion.TarifaExonerada = Convert.ToInt16(oracleDataReader4["EXONERA_PORCCOMPRA"]);
										}
										flag2 = true;
										value3 -= Exoneracion.MontoExoneracion;
									}
									if (flag2)
									{
										Impuesto.Exoneracion = Exoneracion;
									}
									if (Impuesto != null)
									{
										impuesto2 = Impuesto;
									}
								}
								LineaDetalle.Impuesto = impuesto2;
								LineaDetalle.ImpuestoNeto = value3;
								LineaDetalle.MontoTotalLinea = Math.Round(decimal.Parse(oracleDataReader["MONTOTOTALLINEA"].ToString()), 5);
								oracleDataReader4.Close();
							}
							catch (Exception ex2)
							{
								WriteMessageOnLog("ERROR orTEDETTAX: " + ex2.Message);
							}
						}
						list.Add(LineaDetalle);
						num++;
					}
					TE.DetalleServicio = list;
					oracleDataReader.Close();
				}
				catch (Exception ex3)
				{
					WriteMessageOnLog("ERROR orTEDET: " + ex3.Message);
				}
				CodigoTipoMonedaType codigoTipoMonedaType = new CodigoTipoMonedaType();
				codigoTipoMonedaType.CodigoMoneda = orTE["CodigoMoneda"].ToString();
				codigoTipoMonedaType.TipoCambio = Math.Round(decimal.Parse(orTE["TipoCambio"].ToString()), 5);
				ResumenFactura.CodigoTipoMoneda = codigoTipoMonedaType;
				if (!string.IsNullOrEmpty(orTE["TotalServGravados"].ToString()))
				{
					ResumenFactura.TotalServGravados = Math.Round(decimal.Parse(orTE["TotalServGravados"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orTE["TOTALSERVEXENTOS"].ToString()))
				{
					ResumenFactura.TotalServExentos = Math.Round(decimal.Parse(orTE["TOTALSERVEXENTOS"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orTE["TotalMercanciasGravadas"].ToString()))
				{
					ResumenFactura.TotalMercanciasGravadas = Math.Round(decimal.Parse(orTE["TotalMercanciasGravadas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orTE["TotalMercanciasExentas"].ToString()))
				{
					ResumenFactura.TotalMercanciasExentas = Math.Round(decimal.Parse(orTE["TotalMercanciasExentas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orTE["TotalGravado"].ToString()))
				{
					ResumenFactura.TotalGravado = Math.Round(decimal.Parse(orTE["TotalGravado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orTE["TotalExento"].ToString()))
				{
					ResumenFactura.TotalExento = Math.Round(decimal.Parse(orTE["TotalExento"].ToString()), 5);
				}
				ResumenFactura.TotalVenta = Math.Round(decimal.Parse(orTE["TotalVenta"].ToString()), 5);
				if (!string.IsNullOrEmpty(orTE["TotalDescuentos"].ToString()))
				{
					ResumenFactura.TotalDescuentos = Math.Round(decimal.Parse(orTE["TotalDescuentos"].ToString()), 5);
				}
				ResumenFactura.TotalVentaNeta = Math.Round(decimal.Parse(orTE["TotalVentaNeta"].ToString()), 5);
				List<TotalImpuesto> list3 = null;
				try
				{
					string commandText4 = "SELECT  CODIGO, CODIGOTARIFA, sum(MONTO-EXONERA_MONTOIMP) monto FROM VENDOCDETIMPFED WHERE Clave = '" + TE.Clave + "' group by CODIGO, CODIGOTARIFA ORDER BY CODIGO, CODIGOTARIFA";
					OracleCommand oracleCommand5 = oc.CreateCommand();
					oracleCommand5.CommandText = commandText4;
					OracleDataReader oracleDataReader5 = oracleCommand5.ExecuteReader();
					list3 = new List<TotalImpuesto>();
					TotalImpuesto totalImpuesto = null;
					while (oracleDataReader5.Read())
					{
						totalImpuesto = new TotalImpuesto();
						totalImpuesto.Codigo = oracleDataReader5["CODIGO"].ToString();
						totalImpuesto.CodigoTarifaIVA = oracleDataReader5["CODIGOTARIFA"].ToString();
						totalImpuesto.TotalMontoImpuesto = Math.Round(decimal.Parse(oracleDataReader5["MONTO"].ToString()), 5);
						list3.Add(totalImpuesto);
					}
				}
				catch (Exception ex4)
				{
					WriteMessageOnLog("ERROR orFEREMIMP: " + ex4.Message);
				}
				ResumenFactura.TotalDesgloseImpuesto = new List<TotalImpuesto>();
				ResumenFactura.TotalDesgloseImpuesto = list3;
				if (!string.IsNullOrEmpty(orTE["TotalImpuesto"].ToString()))
				{
					ResumenFactura.TotalImpuesto = Math.Round(decimal.Parse(orTE["TotalImpuesto"].ToString()), 5);
				}
				ResumenFactura.TotalComprobante = Math.Round(Convert.ToDecimal(orTE["TotalComprobante"].ToString()), 5);
				if (!string.IsNullOrEmpty(orTE["TotalExonerado"].ToString()))
				{
					ResumenFactura.TotalExonerado = Math.Round(decimal.Parse(orTE["TotalExonerado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orTE["TotalIVADevuelto"].ToString()))
				{
					ResumenFactura.TotalIVADevuelto = Math.Round(decimal.Parse(orTE["TotalIVADevuelto"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orTE["TotalServExonerado"].ToString()))
				{
					ResumenFactura.TotalServExonerado = Math.Round(decimal.Parse(orTE["TotalServExonerado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orTE["TotalMercExonerada"].ToString()))
				{
					ResumenFactura.TotalMercExonerada = Math.Round(decimal.Parse(orTE["TotalMercExonerada"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orTE["TotalOtrosCargos"].ToString()))
				{
					ResumenFactura.TotalOtrosCargos = Math.Round(decimal.Parse(orTE["TotalOtrosCargos"].ToString()), 5);
				}
				if (Math.Round(decimal.Parse(orTE["TOTALSERVNOSUJETO"].ToString()), 5) > 0m && !string.IsNullOrEmpty(orTE["TOTALSERVNOSUJETO"].ToString()))
				{
					ResumenFactura.TotalServNoSujeto = Math.Round(decimal.Parse(orTE["TOTALSERVNOSUJETO"].ToString()), 5);
				}
				if (Math.Round(decimal.Parse(orTE["TOTALMERCNOSUJETA"].ToString()), 5) > 0m && !string.IsNullOrEmpty(orTE["TOTALMERCNOSUJETA"].ToString()))
				{
					ResumenFactura.TotalMercNoSujeta = Math.Round(decimal.Parse(orTE["TOTALMERCNOSUJETA"].ToString()), 5);
				}
				if (Math.Round(decimal.Parse(orTE["TOTALNOSUJETO"].ToString()), 5) > 0m && !string.IsNullOrEmpty(orTE["TOTALNOSUJETO"].ToString()))
				{
					ResumenFactura.TotalNoSujeto = Math.Round(decimal.Parse(orTE["TOTALNOSUJETO"].ToString()), 5);
				}
				List<MedioPagoType> list4 = null;
				try
				{
					string commandText5 = "SELECT CLAVE, CONCEPTO, nvl(TOTAL_MEDIO_PAGO,0) TOTAL_MEDIO_PAGO FROM VENDOCMEDIOSPAGO WHERE Clave = '" + TE.Clave + "'";
					OracleCommand oracleCommand6 = oc.CreateCommand();
					oracleCommand6.CommandText = commandText5;
					OracleDataReader oracleDataReader6 = oracleCommand6.ExecuteReader();
					while (oracleDataReader6.Read())
					{
						MedioPagoType medioPagoType = new MedioPagoType();
						medioPagoType.TipoMedioPago = oracleDataReader6["CONCEPTO"].ToString();
						medioPagoType.TotalMedioPago = Math.Round(Convert.ToDecimal(orTE["TotalComprobante"].ToString()), 5);
						if (list4 == null)
						{
							list4 = new List<MedioPagoType>();
						}
						if (medioPagoType.TotalMedioPago > 0m)
						{
							list4.Add(medioPagoType);
						}
					}
				}
				catch (Exception ex5)
				{
					WriteMessageOnLog("ERROR oraCommTEMEDPAGOS: " + ex5.Message);
				}
				if (list4 != null)
				{
					ResumenFactura.MedioPago = new List<MedioPagoType>();
					ResumenFactura.MedioPago = list4;
				}
				TE.ResumenFactura = ResumenFactura;
				bool flag3 = false;
				if (!string.IsNullOrEmpty(orTE["INFOREF_NUMERO"].ToString()))
				{
					InformacionReferencia.TipoDocIR = orTE["InfoRef_TipoDoc"].ToString();
					InformacionReferencia.Numero = orTE["InfoRef_Numero"].ToString();
					InformacionReferencia.FechaEmisionIR = orTE["InfoRef_FechaEmision"].ToString();
					InformacionReferencia.Codigo = orTE["InfoRef_Codigo"].ToString();
					InformacionReferencia.Razon = orTE["InfoRef_Razon"].ToString();
					flag3 = true;
				}
				if (flag3)
				{
					TE.InformacionReferencia = InformacionReferencia;
				}
				try
				{
					string commandText6 = "SELECT * FROM vendocotrfed WHERE Clave = '" + TE.Clave + "' ORDER BY LINEADETALLE";
					OracleCommand oracleCommand7 = oc.CreateCommand();
					oracleCommand7.CommandText = commandText6;
					OracleDataReader oracleDataReader7 = oracleCommand7.ExecuteReader();
					List<OtroTexto> list5 = new List<OtroTexto>();
					while (oracleDataReader7.Read())
					{
						OtroTexto otroTexto = new OtroTexto();
						otroTexto.codigo = oracleDataReader7["NOMBRECAMPO"].ToString();
						otroTexto.Value = oracleDataReader7["valorcampo"].ToString();
						list5.Add(otroTexto);
					}
					if (!string.IsNullOrEmpty(orTE["OBSERVACION"].ToString()))
					{
						OtroTexto otroTexto2 = new OtroTexto();
						otroTexto2.Value = orTE["OBSERVACION"].ToString();
						list5.Add(otroTexto2);
						otroTexto2 = null;
					}
					TE.Otros = list5;
				}
				catch (Exception ex6)
				{
					WriteMessageOnLog("ERROR orFEDETOTROS: " + ex6.Message);
				}
			}
			catch (Exception ex7)
			{
				WriteMessageOnLog("ERROR LoadValuesToFE: " + ex7.Message);
			}
		}

		private void LoadValuesToNC(OracleConnection oc, OracleDataReader orNC)
		{
			try
			{
				Initialize_DataModels("03");
				NC.Clave = orNC["Clave"].ToString();
				NC.NumeroConsecutivo = orNC["NumeroConsecutivo"].ToString();
				NC.FechaEmision = orNC["FechaEmision"].ToString();
				NC.CodigoActividadEmisor = orNC["COD_ACTIVIDAD"].ToString();
				if (orNC["RECEPTOR_COD_ACTIVIDAD"].ToString() != null && orNC["RECEPTOR_COD_ACTIVIDAD"].ToString().Trim().Length > 0)
				{
					NC.CodigoActividadReceptor = orNC["RECEPTOR_COD_ACTIVIDAD"].ToString().Trim();
				}
				NC.ProveedorSistemas = orNC["PROVEEDOR_SISTEMAS"].ToString();
				Emisor.Nombre = orNC["Emisor_Nombre"].ToString();
				Identificacion.Tipo = orNC["Emisor_Id_Tipo"].ToString();
				Identificacion.Numero = orNC["Emisor_Id_Numero"].ToString();
				Emisor.Identificacion = Identificacion;
				Emisor.NombreComercial = orNC["Emisor_NombreComercial"].ToString();
				Ubicacion.Provincia = orNC["Emisor_Ubic_Provincia"].ToString();
				Ubicacion.Canton = orNC["Emisor_Ubic_Canton"].ToString();
				Ubicacion.Distrito = orNC["Emisor_Ubic_Distrito"].ToString();
				Ubicacion.OtrasSenas = orNC["Emisor_Ubic_OtrasSenas"].ToString();
				Emisor.Ubicacion = Ubicacion;
				Telefono.CodigoPais = orNC["Emisor_Tel_CodigoPais"].ToString();
				Telefono.NumTelefono = orNC["Emisor_Tel_NumTelefono"].ToString();
				Emisor.Telefono = Telefono;
				Fax.CodigoPais = orNC["Emisor_Fax_CodigoPais"].ToString();
				Fax.NumTelefono = orNC["Emisor_Fax_NumTelefono"].ToString();
				Emisor.CorreoElectronico = orNC["Emisor_CorreoElectronico"].ToString();
				NC.Emisor = Emisor;
				Identificacion = new IdentificacionType();
				Ubicacion = new UbicacionType();
				Telefono = new TelefonoType();
				Fax = new FaxType();
				Receptor.Nombre = orNC["Receptor_Nombre"].ToString();
				Identificacion.Tipo = orNC["Receptor_Id_Tipo"].ToString();
				Identificacion.Numero = orNC["Receptor_Id_Numero"].ToString();
				Receptor.Identificacion = Identificacion;
				Receptor.NombreComercial = orNC["Receptor_NombreComercial"].ToString();
				Ubicacion.Provincia = orNC["Receptor_Ubic_Provincia"].ToString();
				Ubicacion.Canton = orNC["Receptor_Ubic_Canton"].ToString();
				Ubicacion.Distrito = orNC["Receptor_Ubic_Distrito"].ToString();
				Ubicacion.OtrasSenas = orNC["Receptor_Ubic_OtrasSenas"].ToString();
				Receptor.Ubicacion = Ubicacion;
				if (!string.IsNullOrEmpty(orNC["Receptor_Tel_NumTelefono"].ToString()))
				{
					Telefono.CodigoPais = orNC["Receptor_Tel_CodigoPais"].ToString();
					Telefono.NumTelefono = orNC["Receptor_Tel_NumTelefono"].ToString();
					Receptor.Telefono = Telefono;
				}
				else
				{
					Receptor.Telefono = null;
				}
				Fax.CodigoPais = orNC["Receptor_Fax_CodigoPais"].ToString();
				Fax.NumTelefono = orNC["Receptor_Fax_NumTelefono"].ToString();
				Receptor.CorreoElectronico = orNC["Receptor_CorreoElectronico"].ToString();
				if (string.IsNullOrEmpty(orNC["Receptor_CorreoElectronico"].ToString()) || string.IsNullOrEmpty(orNC["Receptor_Id_Numero"].ToString()))
				{
					NC.Receptor = null;
				}
				else
				{
					NC.Receptor = Receptor;
				}
				NC.CondicionVenta = orNC["CondicionVenta"].ToString();
				if (!string.IsNullOrEmpty(orNC["PlazoCredito"].ToString()) && Math.Round(decimal.Parse(orNC["PlazoCredito"].ToString()), 5) > 0m)
				{
					NC.PlazoCredito = orNC["PlazoCredito"].ToString();
				}
				try
				{
					string commandText = "SELECT * FROM VENDOCDETFED WHERE Clave = '" + NC.Clave + "'";
					OracleCommand oracleCommand = oc.CreateCommand();
					oracleCommand.CommandText = commandText;
					OracleDataReader oracleDataReader = oracleCommand.ExecuteReader();
					List<LineaDetalle> list = new List<LineaDetalle>();
					while (oracleDataReader.Read())
					{
						LineaDetalle = new LineaDetalle();
						LineaDetalle.NumeroLinea = Convert.ToInt64(oracleDataReader["LineaDetalle"]);
						CodigoComercial = null;
						CodigoComercial = new CodigoComercialType();
						CodigoComercial.Tipo = oracleDataReader["Codigo_Tipo"].ToString();
						CodigoComercial.Codigo = oracleDataReader["Codigo_Cod"].ToString();
						LineaDetalle.CodigoComercial = CodigoComercial;
						if (oracleDataReader["COD_CABYS"].ToString() != null && oracleDataReader["COD_CABYS"].ToString().Trim().Length > 0)
						{
							LineaDetalle.CodigoCABYS = oracleDataReader["COD_CABYS"].ToString().Trim();
						}
						if (oracleDataReader["REG_MEDICAMENTO"].ToString() != null && oracleDataReader["REG_MEDICAMENTO"].ToString().Trim().Length > 0)
						{
							LineaDetalle.RegistroMedicamento = oracleDataReader["REG_MEDICAMENTO"].ToString().Trim();
						}
						if (oracleDataReader["FOR_FARMACEUTICA"].ToString() != null && oracleDataReader["FOR_FARMACEUTICA"].ToString().Trim().Length > 0)
						{
							LineaDetalle.FormaFarmaceutica = oracleDataReader["FOR_FARMACEUTICA"].ToString().Trim();
						}
						LineaDetalle.Cantidad = decimal.Parse(oracleDataReader["Cantidad"].ToString());
						LineaDetalle.UnidadMedida = oracleDataReader["UnidadMedida"].ToString();
						if (!string.IsNullOrEmpty(oracleDataReader["UNIDADMEDIDACOMERCIAL"].ToString()))
						{
							LineaDetalle.UnidadMedidaComercial = oracleDataReader["UNIDADMEDIDACOMERCIAL"].ToString();
						}
						LineaDetalle.Detalle = oracleDataReader["Detalle"].ToString();
						LineaDetalle.PrecioUnitario = Math.Round(decimal.Parse(oracleDataReader["PrecioUnitario"].ToString()), 5);
						LineaDetalle.MontoTotal = Math.Round(decimal.Parse(oracleDataReader["MontoTotal"].ToString()), 5);
						Descuento descuento = null;
						if (!string.IsNullOrEmpty(oracleDataReader["MontoDescuento"].ToString()) && Math.Round(decimal.Parse(oracleDataReader["MontoDescuento"].ToString()), 5) > 0m)
						{
							descuento = new Descuento();
							descuento.MontoDescuento = Math.Round(decimal.Parse(oracleDataReader["MontoDescuento"].ToString()), 5);
							descuento.NaturalezaDescuento = oracleDataReader["NaturalezaDescuento"].ToString();
							descuento.CodigoDescuento = oracleDataReader["CODIGO_DESCUENTO"].ToString();
							LineaDetalle.Descuento = descuento;
							descuento = null;
						}
						LineaDetalle.BaseImponible = Math.Round(decimal.Parse(oracleDataReader["SUBTOTAL"].ToString()), 5);
						LineaDetalle.SubTotal = Math.Round(decimal.Parse(oracleDataReader["SubTotal"].ToString()), 5);
						LineaDetalle.MontoTotalLinea = Math.Round(decimal.Parse(oracleDataReader["MontoTotalLinea"].ToString()), 5);
						if (Math.Round(decimal.Parse(oracleDataReader["BaseImponible"].ToString()), 5) > 0m)
						{
							LineaDetalle.BaseImponible = Math.Round(decimal.Parse(oracleDataReader["BaseImponible"].ToString()), 5);
						}
						LineaDetalle.ImpuestoAsumidoEmisorFabrica = Math.Round(decimal.Parse(oracleDataReader["IVAASUMIDOEMISOR"].ToString()), 5);
						if (Math.Round(decimal.Parse(oracleDataReader["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
						{
							LineaDetalle.IVACobradoFabrica = Math.Round(decimal.Parse(oracleDataReader["IVACOBRADOFABRICA"].ToString()), 5);
						}
						try
						{
							commandText = "SELECT * FROM VENDOCDETIMPFED WHERE Clave = '" + NC.Clave + "' AND LineaDetalle = " + LineaDetalle.NumeroLinea;
							OracleCommand oracleCommand2 = oc.CreateCommand();
							oracleCommand2.CommandText = commandText;
							OracleDataReader oracleDataReader2 = oracleCommand2.ExecuteReader();
							decimal value = default(decimal);
							Impuesto impuesto = null;
							bool flag = false;
							while (oracleDataReader2.Read())
							{
								Impuesto = new Impuesto();
								Impuesto.Codigo = oracleDataReader2["Codigo"].ToString();
								Impuesto.CodigoTarifaIVA = oracleDataReader2["CodigoTarifa"].ToString();
								if (!string.IsNullOrEmpty(oracleDataReader2["Tarifa"].ToString()))
								{
									Impuesto.Tarifa = Math.Round(Convert.ToDouble(oracleDataReader2["Tarifa"]), 5);
								}
								Impuesto.Monto = Math.Round(decimal.Parse(oracleDataReader2["Monto"].ToString()), 5);
								value += Impuesto.Monto;
								Exoneracion = null;
								flag = false;
								if (!string.IsNullOrEmpty(oracleDataReader2["Exonera_TipoDoc"].ToString()))
								{
									Exoneracion = new ExoneracionType();
									Exoneracion.TipoDocumentoEX1 = oracleDataReader2["Exonera_TipoDoc"].ToString();
									Exoneracion.NumeroDocumento = oracleDataReader2["Exonera_NumDoc"].ToString();
									Exoneracion.NombreInstitucion = oracleDataReader2["Exonera_NomInstit"].ToString();
									Exoneracion.FechaEmisionEX = oracleDataReader2["Exonera_FechaEmision"].ToString();
									if (!string.IsNullOrEmpty(oracleDataReader2["Exonera_MontoImp"].ToString()))
									{
										Exoneracion.MontoExoneracion = Math.Round(decimal.Parse(oracleDataReader2["Exonera_MontoImp"].ToString()), 5);
									}
									if (!string.IsNullOrEmpty(oracleDataReader2["Exonera_PorcCompra"].ToString()))
									{
										Exoneracion.TarifaExonerada = Convert.ToInt16(oracleDataReader2["Exonera_PorcCompra"]);
									}
									value -= Exoneracion.MontoExoneracion;
									flag = true;
								}
								if (flag)
								{
									Impuesto.Exoneracion = Exoneracion;
								}
								if (Impuesto != null)
								{
									impuesto = Impuesto;
								}
							}
							LineaDetalle.Impuesto = impuesto;
							LineaDetalle.ImpuestoNeto = value;
							oracleDataReader2.Close();
						}
						catch (Exception ex)
						{
							WriteMessageOnLog("ERROR orNCDETTAX: " + ex.Message);
						}
						list.Add(LineaDetalle);
					}
					NC.DetalleServicio = list;
					oracleDataReader.Close();
				}
				catch (Exception ex2)
				{
					WriteMessageOnLog("ERROR orNCDET: " + ex2.Message);
				}
				CodigoTipoMonedaType codigoTipoMonedaType = new CodigoTipoMonedaType();
				codigoTipoMonedaType.CodigoMoneda = orNC["CodigoMoneda"].ToString();
				codigoTipoMonedaType.TipoCambio = Math.Round(decimal.Parse(orNC["TipoCambio"].ToString()), 5);
				ResumenFactura.CodigoTipoMoneda = codigoTipoMonedaType;
				if (!string.IsNullOrEmpty(orNC["TotalServGravados"].ToString()))
				{
					ResumenFactura.TotalServGravados = Math.Round(decimal.Parse(orNC["TotalServGravados"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orNC["TOTALSERVEXENTOS"].ToString()))
				{
					ResumenFactura.TotalServExentos = Math.Round(decimal.Parse(orNC["TOTALSERVEXENTOS"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orNC["TotalMercanciasGravadas"].ToString()))
				{
					ResumenFactura.TotalMercanciasGravadas = Math.Round(decimal.Parse(orNC["TotalMercanciasGravadas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orNC["TotalMercanciasExentas"].ToString()))
				{
					ResumenFactura.TotalMercanciasExentas = Math.Round(decimal.Parse(orNC["TotalMercanciasExentas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orNC["TotalGravado"].ToString()))
				{
					ResumenFactura.TotalGravado = Math.Round(decimal.Parse(orNC["TotalGravado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orNC["TotalExento"].ToString()))
				{
					ResumenFactura.TotalExento = Math.Round(decimal.Parse(orNC["TotalExento"].ToString()), 5);
				}
				ResumenFactura.TotalVenta = Math.Round(decimal.Parse(orNC["TotalVenta"].ToString()), 5);
				if (!string.IsNullOrEmpty(orNC["TotalDescuentos"].ToString()))
				{
					ResumenFactura.TotalDescuentos = Math.Round(decimal.Parse(orNC["TotalDescuentos"].ToString()), 5);
				}
				ResumenFactura.TotalVentaNeta = Math.Round(decimal.Parse(orNC["TotalVentaNeta"].ToString()), 5);
				List<TotalImpuesto> list2 = null;
				try
				{
					string commandText2 = "SELECT  CODIGO, CODIGOTARIFA,sum(MONTO-EXONERA_MONTOIMP)monto FROM VENDOCDETIMPFED WHERE Clave = '" + NC.Clave + "' group by CODIGO, CODIGOTARIFA ORDER BY CODIGO, CODIGOTARIFA";
					OracleCommand oracleCommand3 = oc.CreateCommand();
					oracleCommand3.CommandText = commandText2;
					OracleDataReader oracleDataReader3 = oracleCommand3.ExecuteReader();
					list2 = new List<TotalImpuesto>();
					TotalImpuesto totalImpuesto = null;
					while (oracleDataReader3.Read())
					{
						totalImpuesto = new TotalImpuesto();
						totalImpuesto.Codigo = oracleDataReader3["CODIGO"].ToString();
						totalImpuesto.CodigoTarifaIVA = oracleDataReader3["CODIGOTARIFA"].ToString();
						totalImpuesto.TotalMontoImpuesto = Math.Round(decimal.Parse(oracleDataReader3["MONTO"].ToString()), 5);
						list2.Add(totalImpuesto);
					}
				}
				catch (Exception ex3)
				{
					WriteMessageOnLog("ERROR orFEREMIMP: " + ex3.Message);
				}
				ResumenFactura.TotalDesgloseImpuesto = new List<TotalImpuesto>();
				ResumenFactura.TotalDesgloseImpuesto = list2;
				if (!string.IsNullOrEmpty(orNC["TotalImpuesto"].ToString()))
				{
					ResumenFactura.TotalImpuesto = Math.Round(decimal.Parse(orNC["TotalImpuesto"].ToString()), 5);
				}
				ResumenFactura.TotalComprobante = Math.Round(Convert.ToDecimal(orNC["TotalComprobante"].ToString()), 5);
				if (!string.IsNullOrEmpty(orNC["TotalExonerado"].ToString()))
				{
					ResumenFactura.TotalExonerado = Math.Round(decimal.Parse(orNC["TotalExonerado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orNC["TotalIVADevuelto"].ToString()))
				{
					ResumenFactura.TotalIVADevuelto = Math.Round(decimal.Parse(orNC["TotalIVADevuelto"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orNC["TotalServExonerado"].ToString()))
				{
					ResumenFactura.TotalServExonerado = Math.Round(decimal.Parse(orNC["TotalServExonerado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orNC["TotalMercExonerada"].ToString()))
				{
					ResumenFactura.TotalMercExonerada = Math.Round(decimal.Parse(orNC["TotalMercExonerada"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orNC["TotalOtrosCargos"].ToString()))
				{
					ResumenFactura.TotalOtrosCargos = Math.Round(decimal.Parse(orNC["TotalOtrosCargos"].ToString()), 5);
				}
				if (Math.Round(decimal.Parse(orNC["TOTALSERVNOSUJETO"].ToString()), 5) > 0m && !string.IsNullOrEmpty(orNC["TOTALSERVNOSUJETO"].ToString()))
				{
					ResumenFactura.TotalServNoSujeto = Math.Round(decimal.Parse(orNC["TOTALSERVNOSUJETO"].ToString()), 5);
				}
				if (Math.Round(decimal.Parse(orNC["TOTALMERCNOSUJETA"].ToString()), 5) > 0m && !string.IsNullOrEmpty(orNC["TOTALMERCNOSUJETA"].ToString()))
				{
					ResumenFactura.TotalMercNoSujeta = Math.Round(decimal.Parse(orNC["TOTALMERCNOSUJETA"].ToString()), 5);
				}
				if (Math.Round(decimal.Parse(orNC["TOTALNOSUJETO"].ToString()), 5) > 0m && !string.IsNullOrEmpty(orNC["TOTALNOSUJETO"].ToString()))
				{
					ResumenFactura.TotalNoSujeto = Math.Round(decimal.Parse(orNC["TOTALNOSUJETO"].ToString()), 5);
				}
				List<MedioPagoType> list3 = null;
				try
				{
					string commandText3 = "SELECT CLAVE, CONCEPTO, nvl(TOTAL_MEDIO_PAGO,0) TOTAL_MEDIO_PAGO FROM VENDOCMEDIOSPAGO WHERE Clave = '" + NC.Clave + "'";
					OracleCommand oracleCommand4 = oc.CreateCommand();
					oracleCommand4.CommandText = commandText3;
					OracleDataReader oracleDataReader4 = oracleCommand4.ExecuteReader();
					while (oracleDataReader4.Read())
					{
						MedioPagoType medioPagoType = new MedioPagoType();
						medioPagoType.TipoMedioPago = oracleDataReader4["CONCEPTO"].ToString();
						medioPagoType.TotalMedioPago = Math.Round(decimal.Parse(oracleDataReader4["TOTAL_MEDIO_PAGO"].ToString()), 5);
						if (list3 == null)
						{
							list3 = new List<MedioPagoType>();
						}
						if (medioPagoType.TotalMedioPago > 0m)
						{
							list3.Add(medioPagoType);
						}
					}
				}
				catch (Exception ex4)
				{
					WriteMessageOnLog("ERROR oraCommFEMEDPAGOS: " + ex4.Message);
				}
				if (list3 != null)
				{
					ResumenFactura.MedioPago = new List<MedioPagoType>();
					ResumenFactura.MedioPago = list3;
				}
				NC.ResumenFactura = ResumenFactura;
				bool flag2 = false;
				if (!string.IsNullOrEmpty(orNC["INFOREF_NUMERO"].ToString()))
				{
					InformacionReferencia.TipoDocIR = orNC["InfoRef_TipoDoc"].ToString();
					InformacionReferencia.Numero = orNC["InfoRef_Numero"].ToString();
					InformacionReferencia.FechaEmisionIR = orNC["InfoRef_FechaEmision"].ToString();
					InformacionReferencia.Codigo = orNC["InfoRef_Codigo"].ToString();
					InformacionReferencia.Razon = orNC["InfoRef_Razon"].ToString();
					if (orNC["InfoRef_Codigo"].ToString().Equals("99"))
					{
						InformacionReferencia.TipoDocRefOTRO = "FACTURA ELECTRONICA ANTERIOR";
						InformacionReferencia.CodigoReferenciaOTRO = "FACTURA ANTERIOR";
					}
					flag2 = true;
				}
				if (flag2)
				{
					NC.InformacionReferencia = InformacionReferencia;
				}
				List<OtroTexto> list4 = new List<OtroTexto>();
				OtroTexto otroTexto = new OtroTexto();
				otroTexto.Value = orNC["OBSERVACION"].ToString();
				list4.Add(otroTexto);
				NC.Otros = list4;
			}
			catch (Exception ex5)
			{
				WriteMessageOnLog("ERROR LoadValuesToNC: " + ex5.Message);
			}
		}

		private void LoadValuesToND(OracleConnection oc, OracleDataReader orND)
		{
			try
			{
				Initialize_DataModels("02");
				ND.Clave = orND["Clave"].ToString();
				ND.NumeroConsecutivo = orND["NumeroConsecutivo"].ToString();
				ND.FechaEmision = orND["FechaEmision"].ToString();
				ND.CodigoActividadEmisor = orND["COD_ACTIVIDAD"].ToString();
				if (orND["RECEPTOR_COD_ACTIVIDAD"].ToString() != null && orND["RECEPTOR_COD_ACTIVIDAD"].ToString().Trim().Length > 0)
				{
					ND.CodigoActividadReceptor = orND["RECEPTOR_COD_ACTIVIDAD"].ToString().Trim();
				}
				ND.ProveedorSistemas = orND["PROVEEDOR_SISTEMAS"].ToString();
				Emisor.Nombre = orND["Emisor_Nombre"].ToString();
				Identificacion.Tipo = orND["Emisor_Id_Tipo"].ToString();
				Identificacion.Numero = orND["Emisor_Id_Numero"].ToString();
				Emisor.Identificacion = Identificacion;
				Emisor.NombreComercial = orND["Emisor_NombreComercial"].ToString();
				Ubicacion.Provincia = orND["Emisor_Ubic_Provincia"].ToString();
				Ubicacion.Canton = orND["Emisor_Ubic_Canton"].ToString();
				Ubicacion.Distrito = orND["Emisor_Ubic_Distrito"].ToString();
				Ubicacion.OtrasSenas = orND["Emisor_Ubic_OtrasSenas"].ToString();
				Emisor.Ubicacion = Ubicacion;
				Telefono.CodigoPais = orND["Emisor_Tel_CodigoPais"].ToString();
				Telefono.NumTelefono = orND["Emisor_Tel_NumTelefono"].ToString();
				Emisor.Telefono = Telefono;
				Fax.CodigoPais = orND["Emisor_Fax_CodigoPais"].ToString();
				Fax.NumTelefono = orND["Emisor_Fax_NumTelefono"].ToString();
				Emisor.CorreoElectronico = orND["Emisor_CorreoElectronico"].ToString();
				ND.Emisor = Emisor;
				Identificacion = new IdentificacionType();
				Ubicacion = new UbicacionType();
				Telefono = new TelefonoType();
				Fax = new FaxType();
				Receptor.Nombre = orND["Receptor_Nombre"].ToString();
				Identificacion.Tipo = orND["Receptor_Id_Tipo"].ToString();
				Identificacion.Numero = orND["Receptor_Id_Numero"].ToString();
				Receptor.Identificacion = Identificacion;
				Receptor.NombreComercial = orND["Receptor_NombreComercial"].ToString();
				Ubicacion.Provincia = orND["Receptor_Ubic_Provincia"].ToString();
				Ubicacion.Canton = orND["Receptor_Ubic_Canton"].ToString();
				Ubicacion.Distrito = orND["Receptor_Ubic_Distrito"].ToString();
				Ubicacion.OtrasSenas = orND["Receptor_Ubic_OtrasSenas"].ToString();
				Receptor.Ubicacion = Ubicacion;
				if (!string.IsNullOrEmpty(orND["Receptor_Tel_NumTelefono"].ToString()))
				{
					Telefono.CodigoPais = orND["Receptor_Tel_CodigoPais"].ToString();
					Telefono.NumTelefono = orND["Receptor_Tel_NumTelefono"].ToString();
					Receptor.Telefono = Telefono;
				}
				else
				{
					Receptor.Telefono = null;
				}
				Fax.CodigoPais = orND["Receptor_Fax_CodigoPais"].ToString();
				Fax.NumTelefono = orND["Receptor_Fax_NumTelefono"].ToString();
				Receptor.CorreoElectronico = orND["Receptor_CorreoElectronico"].ToString();
				if (string.IsNullOrEmpty(orND["Receptor_CorreoElectronico"].ToString()) || string.IsNullOrEmpty(orND["Receptor_Id_Numero"].ToString()))
				{
					ND.Receptor = null;
				}
				else
				{
					ND.Receptor = Receptor;
				}
				ND.CondicionVenta = orND["CondicionVenta"].ToString();
				if (!string.IsNullOrEmpty(orND["PlazoCredito"].ToString()) && Math.Round(decimal.Parse(orND["PlazoCredito"].ToString()), 5) > 0m)
				{
					ND.PlazoCredito = orND["PlazoCredito"].ToString();
				}
				try
				{
					string commandText = "SELECT * FROM VENDOCDETFED WHERE Clave = '" + ND.Clave + "'";
					OracleCommand oracleCommand = oc.CreateCommand();
					oracleCommand.CommandText = commandText;
					OracleDataReader oracleDataReader = oracleCommand.ExecuteReader();
					List<LineaDetalle> list = new List<LineaDetalle>();
					while (oracleDataReader.Read())
					{
						LineaDetalle = new LineaDetalle();
						LineaDetalle.NumeroLinea = Convert.ToInt64(oracleDataReader["LineaDetalle"]);
						CodigoComercial = null;
						CodigoComercial = new CodigoComercialType();
						CodigoComercial.Tipo = oracleDataReader["Codigo_Tipo"].ToString();
						CodigoComercial.Codigo = oracleDataReader["Codigo_Cod"].ToString();
						LineaDetalle.CodigoComercial = CodigoComercial;
						if (oracleDataReader["COD_CABYS"].ToString() != null && oracleDataReader["COD_CABYS"].ToString().Trim().Length > 0)
						{
							LineaDetalle.CodigoCABYS = oracleDataReader["COD_CABYS"].ToString().Trim();
						}
						if (oracleDataReader["REG_MEDICAMENTO"].ToString() != null && oracleDataReader["REG_MEDICAMENTO"].ToString().Trim().Length > 0)
						{
							LineaDetalle.RegistroMedicamento = oracleDataReader["REG_MEDICAMENTO"].ToString().Trim();
						}
						if (oracleDataReader["FOR_FARMACEUTICA"].ToString() != null && oracleDataReader["FOR_FARMACEUTICA"].ToString().Trim().Length > 0)
						{
							LineaDetalle.FormaFarmaceutica = oracleDataReader["FOR_FARMACEUTICA"].ToString().Trim();
						}
						LineaDetalle.Cantidad = decimal.Parse(oracleDataReader["Cantidad"].ToString());
						LineaDetalle.UnidadMedida = oracleDataReader["UnidadMedida"].ToString();
						LineaDetalle.Detalle = oracleDataReader["Detalle"].ToString();
						LineaDetalle.PrecioUnitario = Math.Round(decimal.Parse(oracleDataReader["PrecioUnitario"].ToString()), 5);
						LineaDetalle.MontoTotal = Math.Round(decimal.Parse(oracleDataReader["MontoTotal"].ToString()), 5);
						Descuento descuento = null;
						if (!string.IsNullOrEmpty(oracleDataReader["MontoDescuento"].ToString()) && Math.Round(decimal.Parse(oracleDataReader["MontoDescuento"].ToString()), 5) > 0m)
						{
							descuento = new Descuento();
							descuento.MontoDescuento = Math.Round(decimal.Parse(oracleDataReader["MontoDescuento"].ToString()), 5);
							descuento.NaturalezaDescuento = oracleDataReader["NaturalezaDescuento"].ToString();
							descuento.CodigoDescuento = oracleDataReader["CODIGO_DESCUENTO"].ToString();
							LineaDetalle.Descuento = descuento;
							descuento = null;
						}
						LineaDetalle.SubTotal = Math.Round(decimal.Parse(oracleDataReader["SubTotal"].ToString()), 5);
						LineaDetalle.MontoTotalLinea = Math.Round(decimal.Parse(oracleDataReader["MontoTotalLinea"].ToString()), 5);
						LineaDetalle.BaseImponible = Math.Round(decimal.Parse(oracleDataReader["SUBTOTAL"].ToString()), 5);
						if (Math.Round(decimal.Parse(oracleDataReader["BaseImponible"].ToString()), 5) > 0m)
						{
							LineaDetalle.BaseImponible = Math.Round(decimal.Parse(oracleDataReader["BaseImponible"].ToString()), 5);
						}
						LineaDetalle.ImpuestoAsumidoEmisorFabrica = Math.Round(decimal.Parse(oracleDataReader["IVAASUMIDOEMISOR"].ToString()), 5);
						if (Math.Round(decimal.Parse(oracleDataReader["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
						{
							LineaDetalle.IVACobradoFabrica = Math.Round(decimal.Parse(oracleDataReader["IVACOBRADOFABRICA"].ToString()), 5);
						}
						try
						{
							commandText = "SELECT * FROM VENDOCDETIMPFED WHERE Clave = '" + ND.Clave + "' AND LineaDetalle = " + LineaDetalle.NumeroLinea;
							OracleCommand oracleCommand2 = oc.CreateCommand();
							oracleCommand2.CommandText = commandText;
							OracleDataReader oracleDataReader2 = oracleCommand2.ExecuteReader();
							decimal value = default(decimal);
							Impuesto impuesto = null;
							bool flag = false;
							while (oracleDataReader2.Read())
							{
								Impuesto = new Impuesto();
								Impuesto.Codigo = oracleDataReader2["Codigo"].ToString();
								Impuesto.CodigoTarifaIVA = oracleDataReader2["CodigoTarifa"].ToString();
								if (!string.IsNullOrEmpty(oracleDataReader2["Tarifa"].ToString()))
								{
									Impuesto.Tarifa = Convert.ToDouble(oracleDataReader2["Tarifa"]);
								}
								Impuesto.Monto = Math.Round(decimal.Parse(oracleDataReader2["Monto"].ToString()), 5);
								value += Impuesto.Monto;
								Exoneracion = null;
								flag = false;
								if (!string.IsNullOrEmpty(oracleDataReader2["Exonera_TipoDoc"].ToString()))
								{
									Exoneracion.TipoDocumentoEX1 = oracleDataReader2["Exonera_TipoDoc"].ToString();
									Exoneracion.NumeroDocumento = oracleDataReader2["Exonera_NumDoc"].ToString();
									Exoneracion.NombreInstitucion = oracleDataReader2["Exonera_NomInstit"].ToString();
									Exoneracion.FechaEmisionEX = oracleDataReader2["Exonera_FechaEmision"].ToString();
									if (!string.IsNullOrEmpty(oracleDataReader2["Exonera_MontoImp"].ToString()))
									{
										Exoneracion.MontoExoneracion = Math.Round(decimal.Parse(oracleDataReader2["Exonera_MontoImp"].ToString()), 5);
									}
									if (!string.IsNullOrEmpty(oracleDataReader2["Exonera_PorcCompra"].ToString()))
									{
										Exoneracion.TarifaExonerada = Convert.ToInt16(oracleDataReader2["Exonera_PorcCompra"]);
									}
									flag = true;
								}
								if (flag)
								{
									Impuesto.Exoneracion = Exoneracion;
								}
								if (Impuesto != null)
								{
									impuesto = Impuesto;
								}
							}
							LineaDetalle.Impuesto = impuesto;
							LineaDetalle.ImpuestoNeto = value;
							oracleDataReader2.Close();
						}
						catch (Exception ex)
						{
							WriteMessageOnLog("ERROR orNDDETTAX: " + ex.Message);
						}
						list.Add(LineaDetalle);
					}
					DetalleServicio.LineaDetalle = list;
					oracleDataReader.Close();
				}
				catch (Exception ex2)
				{
					WriteMessageOnLog("ERROR orNDDET: " + ex2.Message);
				}
				CodigoTipoMonedaType codigoTipoMonedaType = new CodigoTipoMonedaType();
				codigoTipoMonedaType.CodigoMoneda = orND["CodigoMoneda"].ToString();
				codigoTipoMonedaType.TipoCambio = Math.Round(decimal.Parse(orND["TipoCambio"].ToString()), 5);
				ResumenFactura.CodigoTipoMoneda = codigoTipoMonedaType;
				if (!string.IsNullOrEmpty(orND["TotalServGravados"].ToString()))
				{
					ResumenFactura.TotalServGravados = Math.Round(decimal.Parse(orND["TotalServGravados"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orND["TOTALSERVEXENTOS"].ToString()))
				{
					ResumenFactura.TotalServExentos = Math.Round(decimal.Parse(orND["TOTALSERVEXENTOS"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orND["TotalMercanciasGravadas"].ToString()))
				{
					ResumenFactura.TotalMercanciasGravadas = Math.Round(decimal.Parse(orND["TotalMercanciasGravadas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orND["TotalMercanciasExentas"].ToString()))
				{
					ResumenFactura.TotalMercanciasExentas = Math.Round(decimal.Parse(orND["TotalMercanciasExentas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orND["TotalGravado"].ToString()))
				{
					ResumenFactura.TotalGravado = Math.Round(decimal.Parse(orND["TotalGravado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orND["TotalExento"].ToString()))
				{
					ResumenFactura.TotalExento = Math.Round(decimal.Parse(orND["TotalExento"].ToString()), 5);
				}
				ResumenFactura.TotalVenta = Math.Round(decimal.Parse(orND["TotalVenta"].ToString()), 5);
				if (!string.IsNullOrEmpty(orND["TotalDescuentos"].ToString()))
				{
					ResumenFactura.TotalDescuentos = Math.Round(decimal.Parse(orND["TotalDescuentos"].ToString()), 5);
				}
				ResumenFactura.TotalVentaNeta = Math.Round(decimal.Parse(orND["TotalVentaNeta"].ToString()), 5);
				List<TotalImpuesto> list2 = null;
				try
				{
					string commandText2 = "SELECT  CODIGO, CODIGOTARIFA, sum(MONTO-EXONERA_MONTOIMP) monto FROM VENDOCDETIMPFED WHERE Clave = '" + ND.Clave + "' group by CODIGO, CODIGOTARIFA ORDER BY CODIGO, CODIGOTARIFA";
					OracleCommand oracleCommand3 = oc.CreateCommand();
					oracleCommand3.CommandText = commandText2;
					OracleDataReader oracleDataReader3 = oracleCommand3.ExecuteReader();
					list2 = new List<TotalImpuesto>();
					TotalImpuesto totalImpuesto = null;
					while (oracleDataReader3.Read())
					{
						totalImpuesto = new TotalImpuesto();
						totalImpuesto.Codigo = oracleDataReader3["CODIGO"].ToString();
						totalImpuesto.CodigoTarifaIVA = oracleDataReader3["CODIGOTARIFA"].ToString();
						totalImpuesto.TotalMontoImpuesto = Math.Round(decimal.Parse(oracleDataReader3["MONTO"].ToString()), 5);
						list2.Add(totalImpuesto);
					}
				}
				catch (Exception ex3)
				{
					WriteMessageOnLog("ERROR orFEREMIMP: " + ex3.Message);
				}
				ResumenFactura.TotalDesgloseImpuesto = new List<TotalImpuesto>();
				ResumenFactura.TotalDesgloseImpuesto = list2;
				if (!string.IsNullOrEmpty(orND["TotalImpuesto"].ToString()))
				{
					ResumenFactura.TotalImpuesto = Math.Round(decimal.Parse(orND["TotalImpuesto"].ToString()), 5);
				}
				ResumenFactura.TotalComprobante = Math.Round(Convert.ToDecimal(orND["TotalComprobante"].ToString()), 5);
				if (!string.IsNullOrEmpty(orND["TotalExonerado"].ToString()))
				{
					ResumenFactura.TotalExonerado = Math.Round(decimal.Parse(orND["TotalExonerado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orND["TotalIVADevuelto"].ToString()))
				{
					ResumenFactura.TotalIVADevuelto = Math.Round(decimal.Parse(orND["TotalIVADevuelto"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orND["TotalServExonerado"].ToString()))
				{
					ResumenFactura.TotalServExonerado = Math.Round(decimal.Parse(orND["TotalServExonerado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orND["TotalMercExonerada"].ToString()))
				{
					ResumenFactura.TotalMercExonerada = Math.Round(decimal.Parse(orND["TotalMercExonerada"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orND["TotalOtrosCargos"].ToString()))
				{
					ResumenFactura.TotalOtrosCargos = Math.Round(decimal.Parse(orND["TotalOtrosCargos"].ToString()), 5);
				}
				if (Math.Round(decimal.Parse(orND["TOTALSERVNOSUJETO"].ToString()), 5) > 0m && !string.IsNullOrEmpty(orND["TOTALSERVNOSUJETO"].ToString()))
				{
					ResumenFactura.TotalServNoSujeto = Math.Round(decimal.Parse(orND["TOTALSERVNOSUJETO"].ToString()), 5);
				}
				if (Math.Round(decimal.Parse(orND["TOTALMERCNOSUJETA"].ToString()), 5) > 0m && !string.IsNullOrEmpty(orND["TOTALMERCNOSUJETA"].ToString()))
				{
					ResumenFactura.TotalMercNoSujeta = Math.Round(decimal.Parse(orND["TOTALMERCNOSUJETA"].ToString()), 5);
				}
				if (Math.Round(decimal.Parse(orND["TOTALNOSUJETO"].ToString()), 5) > 0m && !string.IsNullOrEmpty(orND["TOTALNOSUJETO"].ToString()))
				{
					ResumenFactura.TotalNoSujeto = Math.Round(decimal.Parse(orND["TOTALNOSUJETO"].ToString()), 5);
				}
				List<MedioPagoType> list3 = null;
				try
				{
					string commandText3 = "SELECT CLAVE, CONCEPTO, nvl(TOTAL_MEDIO_PAGO,0) TOTAL_MEDIO_PAGO FROM VENDOCMEDIOSPAGO WHERE Clave = '" + ND.Clave + "'";
					OracleCommand oracleCommand4 = oc.CreateCommand();
					oracleCommand4.CommandText = commandText3;
					OracleDataReader oracleDataReader4 = oracleCommand4.ExecuteReader();
					while (oracleDataReader4.Read())
					{
						MedioPagoType medioPagoType = new MedioPagoType();
						medioPagoType.TipoMedioPago = oracleDataReader4["CONCEPTO"].ToString();
						medioPagoType.TotalMedioPago = Math.Round(decimal.Parse(oracleDataReader4["TOTAL_MEDIO_PAGO"].ToString()), 5);
						if (list3 == null)
						{
							list3 = new List<MedioPagoType>();
						}
						if (medioPagoType.TotalMedioPago > 0m)
						{
							list3.Add(medioPagoType);
						}
					}
				}
				catch (Exception ex4)
				{
					WriteMessageOnLog("ERROR oraCommFEMEDPAGOS: " + ex4.Message);
				}
				if (list3 != null)
				{
					ResumenFactura.MedioPago = new List<MedioPagoType>();
					ResumenFactura.MedioPago = list3;
				}
				ND.ResumenFactura = ResumenFactura;
				InformacionReferencia.TipoDocIR = orND["InfoRef_TipoDoc"].ToString();
				InformacionReferencia.Numero = orND["InfoRef_Numero"].ToString();
				InformacionReferencia.FechaEmisionIR = orND["InfoRef_FechaEmision"].ToString();
				InformacionReferencia.Codigo = orND["InfoRef_Codigo"].ToString();
				InformacionReferencia.Razon = orND["InfoRef_Razon"].ToString();
				if (orND["InfoRef_Codigo"].ToString().Equals("99"))
				{
					InformacionReferencia.TipoDocRefOTRO = "FACTURA ELECTRONICA ANTERIOR";
					InformacionReferencia.CodigoReferenciaOTRO = "FACTURA ANTERIOR";
				}
				ND.InformacionReferencia = InformacionReferencia;
				List<OtroTexto> list4 = new List<OtroTexto>();
				OtroTexto otroTexto = new OtroTexto();
				otroTexto.Value = orND["OBSERVACION"].ToString();
				list4.Add(otroTexto);
				NC.Otros = list4;
			}
			catch (Exception ex5)
			{
				WriteMessageOnLog("ERROR LoadValuesToND: " + ex5.Message);
			}
		}

		private void LoadValuesToFC(OracleConnection oc, OracleDataReader orFC)
		{
			try
			{
				Initialize_DataModels("08");
				FC.Clave = orFC["Clave"].ToString();
				FC.NumeroConsecutivo = orFC["NumeroConsecutivo"].ToString();
				FC.FechaEmision = orFC["FechaEmision"].ToString();
				if (orFC["RECEPTOR_COD_ACTIVIDAD"].ToString() != null && orFC["RECEPTOR_COD_ACTIVIDAD"].ToString().Trim().Length > 0)
				{
					FC.CodigoActividadReceptor = orFC["RECEPTOR_COD_ACTIVIDAD"].ToString().Trim();
				}
				if (!orFC["Emisor_Id_Tipo"].ToString().Equals("05") && orFC["COD_ACTIVIDAD"].ToString() != null && orFC["COD_ACTIVIDAD"].ToString().Trim().Length > 0)
				{
					FC.CodigoActividadEmisor = orFC["COD_ACTIVIDAD"].ToString().Trim();
				}
				FC.ProveedorSistemas = orFC["PROVEEDOR_SISTEMAS"].ToString();
				Emisor.Nombre = orFC["Emisor_Nombre"].ToString();
				Identificacion.Tipo = orFC["Emisor_Id_Tipo"].ToString();
				Identificacion.Numero = orFC["Emisor_Id_Numero"].ToString();
				Emisor.Identificacion = Identificacion;
				Emisor.NombreComercial = orFC["Emisor_NombreComercial"].ToString();
				Ubicacion.Provincia = orFC["Emisor_Ubic_Provincia"].ToString();
				Ubicacion.Canton = orFC["Emisor_Ubic_Canton"].ToString();
				Ubicacion.Distrito = orFC["Emisor_Ubic_Distrito"].ToString();
				Ubicacion.OtrasSenas = orFC["Emisor_Ubic_OtrasSenas"].ToString();
				if (!string.IsNullOrEmpty(orFC["Emisor_Ubic_Provincia"].ToString()))
				{
					Emisor.Ubicacion = Ubicacion;
				}
				else
				{
					Emisor.OtrasSenasExtranjero = orFC["Emisor_Ubic_OtrasSenas"].ToString();
				}
				if (!string.IsNullOrEmpty(orFC["Emisor_Tel_NumTelefono"].ToString()))
				{
					Telefono.CodigoPais = orFC["Emisor_Tel_CodigoPais"].ToString();
					Telefono.NumTelefono = orFC["Emisor_Tel_NumTelefono"].ToString();
					Emisor.Telefono = Telefono;
				}
				else
				{
					Emisor.Telefono = null;
				}
				Fax.CodigoPais = orFC["Emisor_Fax_CodigoPais"].ToString();
				Fax.NumTelefono = orFC["Emisor_Fax_NumTelefono"].ToString();
				Emisor.CorreoElectronico = orFC["Emisor_CorreoElectronico"].ToString();
				FC.Emisor = Emisor;
				Identificacion = new IdentificacionType();
				Ubicacion = new UbicacionType();
				Telefono = new TelefonoType();
				Receptor.Nombre = orFC["Receptor_Nombre"].ToString();
				Identificacion.Tipo = orFC["Receptor_Id_Tipo"].ToString();
				Identificacion.Numero = orFC["Receptor_Id_Numero"].ToString();
				Receptor.Identificacion = Identificacion;
				Receptor.NombreComercial = orFC["Receptor_NombreComercial"].ToString();
				Ubicacion.Provincia = orFC["Receptor_Ubic_Provincia"].ToString();
				Ubicacion.Canton = orFC["Receptor_Ubic_Canton"].ToString();
				Ubicacion.Distrito = orFC["Receptor_Ubic_Distrito"].ToString();
				Ubicacion.OtrasSenas = orFC["Receptor_Ubic_OtrasSenas"].ToString();
				Receptor.Ubicacion = Ubicacion;
				if (!string.IsNullOrEmpty(orFC["Receptor_Tel_NumTelefono"].ToString()))
				{
					Telefono.CodigoPais = orFC["Receptor_Tel_CodigoPais"].ToString();
					Telefono.NumTelefono = orFC["Receptor_Tel_NumTelefono"].ToString();
					Receptor.Telefono = Telefono;
				}
				else
				{
					Receptor.Telefono = null;
				}
				Fax.CodigoPais = orFC["Receptor_Fax_CodigoPais"].ToString();
				Fax.NumTelefono = orFC["Receptor_Fax_NumTelefono"].ToString();
				Receptor.CorreoElectronico = orFC["Receptor_CorreoElectronico"].ToString();
				if (string.IsNullOrEmpty(orFC["Receptor_CorreoElectronico"].ToString()) || string.IsNullOrEmpty(orFC["Receptor_Id_Numero"].ToString()))
				{
					FC.Receptor = null;
				}
				else
				{
					FC.Receptor = Receptor;
				}
				FC.CondicionVenta = orFC["CondicionVenta"].ToString();
				if (!string.IsNullOrEmpty(orFC["PlazoCredito"].ToString()) && Math.Round(decimal.Parse(orFC["PlazoCredito"].ToString()), 5) > 0m)
				{
					FC.PlazoCredito = orFC["PlazoCredito"].ToString();
				}
				try
				{
					string commandText = "SELECT * FROM VENDOCDETFED WHERE Clave = '" + FC.Clave + "'";
					OracleCommand oracleCommand = oc.CreateCommand();
					oracleCommand.CommandText = commandText;
					OracleDataReader oracleDataReader = oracleCommand.ExecuteReader();
					List<LineaDetalle> list = new List<LineaDetalle>();
					while (oracleDataReader.Read())
					{
						LineaDetalle = new LineaDetalle();
						LineaDetalle.NumeroLinea = Convert.ToInt64(oracleDataReader["LineaDetalle"]);
						CodigoComercial = null;
						CodigoComercial = new CodigoComercialType();
						CodigoComercial.Codigo = oracleDataReader["Codigo_Cod"].ToString();
						CodigoComercial.Tipo = oracleDataReader["Codigo_Tipo"].ToString();
						LineaDetalle.CodigoComercial = CodigoComercial;
						if (oracleDataReader["COD_CABYS"].ToString() != null && oracleDataReader["COD_CABYS"].ToString().Trim().Length > 0)
						{
							LineaDetalle.CodigoCABYS = oracleDataReader["COD_CABYS"].ToString().Trim();
						}
						if (oracleDataReader["REG_MEDICAMENTO"].ToString() != null && oracleDataReader["REG_MEDICAMENTO"].ToString().Trim().Length > 0)
						{
							LineaDetalle.RegistroMedicamento = oracleDataReader["REG_MEDICAMENTO"].ToString().Trim();
						}
						if (oracleDataReader["FOR_FARMACEUTICA"].ToString() != null && oracleDataReader["FOR_FARMACEUTICA"].ToString().Trim().Length > 0)
						{
							LineaDetalle.FormaFarmaceutica = oracleDataReader["FOR_FARMACEUTICA"].ToString().Trim();
						}
						LineaDetalle.Cantidad = decimal.Parse(oracleDataReader["Cantidad"].ToString());
						LineaDetalle.UnidadMedida = oracleDataReader["UnidadMedida"].ToString();
						LineaDetalle.Detalle = oracleDataReader["Detalle"].ToString();
						LineaDetalle.PrecioUnitario = Math.Round(decimal.Parse(oracleDataReader["PrecioUnitario"].ToString()), 5);
						LineaDetalle.MontoTotal = Math.Round(decimal.Parse(oracleDataReader["MontoTotal"].ToString()), 5);
						Descuento descuento = null;
						if (!string.IsNullOrEmpty(oracleDataReader["MontoDescuento"].ToString()) && Math.Round(decimal.Parse(oracleDataReader["MontoDescuento"].ToString()), 5) > 0m)
						{
							descuento = new Descuento();
							descuento.MontoDescuento = Math.Round(decimal.Parse(oracleDataReader["MontoDescuento"].ToString()), 5);
							descuento.NaturalezaDescuento = oracleDataReader["NaturalezaDescuento"].ToString();
							descuento.CodigoDescuento = oracleDataReader["CODIGO_DESCUENTO"].ToString();
							LineaDetalle.Descuento = descuento;
							descuento = null;
						}
						LineaDetalle.BaseImponible = Math.Round(decimal.Parse(oracleDataReader["SUBTOTAL"].ToString()), 5);
						LineaDetalle.SubTotal = Math.Round(decimal.Parse(oracleDataReader["SubTotal"].ToString()), 5);
						LineaDetalle.MontoTotalLinea = Math.Round(decimal.Parse(oracleDataReader["MontoTotalLinea"].ToString()), 5);
						if (Math.Round(decimal.Parse(oracleDataReader["IVAASUMIDOEMISOR"].ToString()), 5) > 0m)
						{
							LineaDetalle.ImpuestoAsumidoEmisorFabrica = Math.Round(decimal.Parse(oracleDataReader["IVAASUMIDOEMISOR"].ToString()), 5);
						}
						if (Math.Round(decimal.Parse(oracleDataReader["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
						{
							LineaDetalle.IVACobradoFabrica = Math.Round(decimal.Parse(oracleDataReader["IVACOBRADOFABRICA"].ToString()), 5);
						}
						try
						{
							commandText = "SELECT * FROM VENDOCDETIMPFED WHERE Clave = '" + FC.Clave + "' AND LineaDetalle = " + LineaDetalle.NumeroLinea;
							OracleCommand oracleCommand2 = oc.CreateCommand();
							oracleCommand2.CommandText = commandText;
							OracleDataReader oracleDataReader2 = oracleCommand2.ExecuteReader();
							decimal value = default(decimal);
							Impuesto impuesto = null;
							bool flag = false;
							while (oracleDataReader2.Read())
							{
								Impuesto = new Impuesto();
								Impuesto.Codigo = oracleDataReader2["Codigo"].ToString();
								Impuesto.CodigoTarifaIVA = oracleDataReader2["CodigoTarifa"].ToString();
								if (!string.IsNullOrEmpty(oracleDataReader2["Tarifa"].ToString()))
								{
									Impuesto.Tarifa = Math.Round(Convert.ToDouble(oracleDataReader2["Tarifa"]), 5);
								}
								Impuesto.Monto = Math.Round(decimal.Parse(oracleDataReader2["Monto"].ToString()), 5);
								value += Impuesto.Monto;
								Exoneracion = null;
								flag = false;
								if (!string.IsNullOrEmpty(oracleDataReader2["Exonera_TipoDoc"].ToString()))
								{
									Exoneracion = new ExoneracionType();
									Exoneracion.TipoDocumentoEX1 = oracleDataReader2["Exonera_TipoDoc"].ToString();
									Exoneracion.NumeroDocumento = oracleDataReader2["Exonera_NumDoc"].ToString();
									Exoneracion.NombreInstitucion = oracleDataReader2["Exonera_NomInstit"].ToString();
									Exoneracion.FechaEmisionEX = oracleDataReader2["Exonera_FechaEmision"].ToString();
									if (!string.IsNullOrEmpty(oracleDataReader2["Exonera_MontoImp"].ToString()))
									{
										Exoneracion.MontoExoneracion = Math.Round(decimal.Parse(oracleDataReader2["Exonera_MontoImp"].ToString()), 5);
									}
									if (!string.IsNullOrEmpty(oracleDataReader2["Exonera_PorcCompra"].ToString()))
									{
										Exoneracion.TarifaExonerada = Convert.ToInt16(oracleDataReader2["Exonera_PorcCompra"]);
									}
									flag = true;
								}
								if (flag)
								{
									Impuesto.Exoneracion = Exoneracion;
								}
								if (Impuesto != null)
								{
									impuesto = Impuesto;
								}
							}
							LineaDetalle.Impuesto = impuesto;
							LineaDetalle.ImpuestoNeto = value;
							oracleDataReader2.Close();
						}
						catch (Exception ex)
						{
							WriteMessageOnLog("ERROR orFCDETTAX: " + ex.Message);
						}
						list.Add(LineaDetalle);
					}
					FC.DetalleServicio = list;
					oracleDataReader.Close();
				}
				catch (Exception ex2)
				{
					WriteMessageOnLog("ERROR orFCDET: " + ex2.Message);
				}
				CodigoTipoMonedaType codigoTipoMonedaType = new CodigoTipoMonedaType();
				codigoTipoMonedaType.CodigoMoneda = orFC["CodigoMoneda"].ToString();
				codigoTipoMonedaType.TipoCambio = Math.Round(decimal.Parse(orFC["TipoCambio"].ToString()), 5);
				ResumenFacturaTypeC resumenFacturaTypeC = new ResumenFacturaTypeC();
				resumenFacturaTypeC.CodigoTipoMoneda = codigoTipoMonedaType;
				if (!string.IsNullOrEmpty(orFC["TotalServGravados"].ToString()))
				{
					resumenFacturaTypeC.TotalServGravados = Math.Round(decimal.Parse(orFC["TotalServGravados"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TOTALSERVEXENTOS"].ToString()))
				{
					resumenFacturaTypeC.TotalServExentos = Math.Round(decimal.Parse(orFC["TOTALSERVEXENTOS"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TotalMercanciasGravadas"].ToString()))
				{
					resumenFacturaTypeC.TotalMercanciasGravadas = Math.Round(decimal.Parse(orFC["TotalMercanciasGravadas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TotalMercanciasExentas"].ToString()))
				{
					resumenFacturaTypeC.TotalMercanciasExentas = Math.Round(decimal.Parse(orFC["TotalMercanciasExentas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TotalGravado"].ToString()))
				{
					resumenFacturaTypeC.TotalGravado = Math.Round(decimal.Parse(orFC["TotalGravado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TotalExento"].ToString()))
				{
					resumenFacturaTypeC.TotalExento = Math.Round(decimal.Parse(orFC["TotalExento"].ToString()), 5);
				}
				resumenFacturaTypeC.TotalVenta = Math.Round(decimal.Parse(orFC["TotalVenta"].ToString()), 5);
				if (!string.IsNullOrEmpty(orFC["TotalDescuentos"].ToString()))
				{
					resumenFacturaTypeC.TotalDescuentos = Math.Round(Math.Round(decimal.Parse(orFC["TotalDescuentos"].ToString()), 6), 5);
					resumenFacturaTypeC.TotalDescuentos = Math.Round(resumenFacturaTypeC.TotalDescuentos, 5);
				}
				resumenFacturaTypeC.TotalVentaNeta = Math.Round(decimal.Parse(orFC["TotalVentaNeta"].ToString()), 5);
				if (!string.IsNullOrEmpty(orFC["TotalImpuesto"].ToString()))
				{
					resumenFacturaTypeC.TotalImpuesto = Math.Round(decimal.Parse(orFC["TotalImpuesto"].ToString()), 5);
				}
				MedioPagoType medioPagoType = null;
				try
				{
					MedioPagoType medioPagoType2 = new MedioPagoType();
					medioPagoType2.TipoMedioPago = "01";
					medioPagoType2.TotalMedioPago = Math.Round(Convert.ToDecimal(orFC["TotalComprobante"].ToString()), 5);
					if (medioPagoType == null)
					{
						medioPagoType = new MedioPagoType();
					}
					if (medioPagoType2.TotalMedioPago > 0m)
					{
						medioPagoType = medioPagoType2;
					}
				}
				catch (Exception ex3)
				{
					WriteMessageOnLog("ERROR oraCommFEMEDPAGOS: " + ex3.Message);
				}
				if (medioPagoType != null)
				{
					resumenFacturaTypeC.MedioPago = new MedioPagoType();
					resumenFacturaTypeC.MedioPago = medioPagoType;
				}
				resumenFacturaTypeC.TotalComprobante = Math.Round(Convert.ToDecimal(orFC["TotalComprobante"].ToString()), 5);
				if (!string.IsNullOrEmpty(orFC["TotalExonerado"].ToString()))
				{
					resumenFacturaTypeC.TotalExonerado = Math.Round(decimal.Parse(orFC["TotalExonerado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TotalServExonerado"].ToString()))
				{
					resumenFacturaTypeC.TotalServExonerado = Math.Round(decimal.Parse(orFC["TotalServExonerado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TotalMercExonerada"].ToString()))
				{
					resumenFacturaTypeC.TotalMercExonerada = Math.Round(decimal.Parse(orFC["TotalMercExonerada"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TotalOtrosCargos"].ToString()))
				{
					resumenFacturaTypeC.TotalOtrosCargos = Math.Round(decimal.Parse(orFC["TotalOtrosCargos"].ToString()), 5);
				}
				FC.ResumenFactura = resumenFacturaTypeC;
				resumenFacturaTypeC = null;
				bool flag2 = false;
				if (!string.IsNullOrEmpty(orFC["InfoRef_TipoDoc"].ToString()))
				{
					InformacionReferencia = new InformacionReferenciaType();
					InformacionReferencia.TipoDocIR = orFC["InfoRef_TipoDoc"].ToString();
					InformacionReferencia.Numero = orFC["InfoRef_Numero"].ToString();
					InformacionReferencia.FechaEmisionIR = orFC["InfoRef_FechaEmision"].ToString();
					InformacionReferencia.Codigo = orFC["InfoRef_Codigo"].ToString();
					InformacionReferencia.Razon = orFC["InfoRef_Razon"].ToString();
					flag2 = true;
				}
				if (flag2)
				{
					FC.InformacionReferencia = InformacionReferencia;
				}
			}
			catch (Exception ex4)
			{
				WriteMessageOnLog("ERROR LoadValuesToFC: " + ex4.Message);
			}
		}

		private void LoadValuesToFEE(OracleConnection oc, OracleDataReader orFEE)
		{
			try
			{
				Initialize_DataModels("05");
				FEE.Clave = orFEE["Clave"].ToString();
				FEE.NumeroConsecutivo = orFEE["NumeroConsecutivo"].ToString();
				FEE.FechaEmision = orFEE["FechaEmision"].ToString();
				FEE.CodigoActividadEmisor = orFEE["COD_ACTIVIDAD"].ToString();
				FEE.ProveedorSistemas = orFEE["PROVEEDOR_SISTEMAS"].ToString();
				Emisor.Nombre = orFEE["Emisor_Nombre"].ToString();
				Identificacion.Tipo = orFEE["Emisor_Id_Tipo"].ToString();
				Identificacion.Numero = orFEE["Emisor_Id_Numero"].ToString();
				Emisor.Identificacion = Identificacion;
				Emisor.NombreComercial = orFEE["Emisor_NombreComercial"].ToString();
				Ubicacion.Provincia = orFEE["Emisor_Ubic_Provincia"].ToString();
				Ubicacion.Canton = orFEE["Emisor_Ubic_Canton"].ToString();
				Ubicacion.Distrito = orFEE["Emisor_Ubic_Distrito"].ToString();
				Ubicacion.OtrasSenas = orFEE["Emisor_Ubic_OtrasSenas"].ToString();
				Emisor.Ubicacion = Ubicacion;
				Telefono.CodigoPais = orFEE["Emisor_Tel_CodigoPais"].ToString();
				Telefono.NumTelefono = orFEE["Emisor_Tel_NumTelefono"].ToString();
				Emisor.Telefono = Telefono;
				Fax.CodigoPais = orFEE["Emisor_Fax_CodigoPais"].ToString();
				Fax.NumTelefono = orFEE["Emisor_Fax_NumTelefono"].ToString();
				Emisor.CorreoElectronico = orFEE["Emisor_CorreoElectronico"].ToString();
				FEE.Emisor = Emisor;
				Identificacion = new IdentificacionType();
				Ubicacion = new UbicacionType();
				Telefono = new TelefonoType();
				Fax = new FaxType();
				Ubicacion = null;
				Receptor.Nombre = orFEE["Receptor_Nombre"].ToString();
				Identificacion.Tipo = orFEE["Receptor_Id_Tipo"].ToString();
				Identificacion.Numero = orFEE["Receptor_Id_Numero"].ToString();
				Receptor.Identificacion = Identificacion;
				Receptor.OtrasSenasExtranjero = orFEE["Receptor_Ubic_OtrasSenas"].ToString();
				if (!string.IsNullOrEmpty(orFEE["Receptor_Tel_NumTelefono"].ToString()))
				{
					Telefono.CodigoPais = orFEE["Receptor_Tel_CodigoPais"].ToString();
					Telefono.NumTelefono = orFEE["Receptor_Tel_NumTelefono"].ToString();
					Receptor.Telefono = Telefono;
				}
				else
				{
					Receptor.Telefono = null;
				}
				Fax.CodigoPais = orFEE["Receptor_Fax_CodigoPais"].ToString();
				Fax.NumTelefono = orFEE["Receptor_Fax_NumTelefono"].ToString();
				Receptor.CorreoElectronico = orFEE["Receptor_CorreoElectronico"].ToString();
				FEE.Receptor = Receptor;
				FEE.CondicionVenta = orFEE["CondicionVenta"].ToString();
				if (!string.IsNullOrEmpty(orFEE["PlazoCredito"].ToString()) && Math.Round(decimal.Parse(orFEE["PlazoCredito"].ToString()), 5) > 0m)
				{
					FEE.PlazoCredito = orFEE["PlazoCredito"].ToString();
				}
				try
				{
					string commandText = "SELECT * FROM VENDOCDETFED WHERE Clave = '" + FEE.Clave + "'";
					OracleCommand oracleCommand = oc.CreateCommand();
					oracleCommand.CommandText = commandText;
					OracleDataReader oracleDataReader = oracleCommand.ExecuteReader();
					List<LineaDetalle> list = new List<LineaDetalle>();
					while (oracleDataReader.Read())
					{
						LineaDetalle = new LineaDetalle();
						LineaDetalle.NumeroLinea = Convert.ToInt64(oracleDataReader["LineaDetalle"]);
						CodigoComercial = null;
						CodigoComercial = new CodigoComercialType();
						CodigoComercial.Codigo = oracleDataReader["Codigo_Cod"].ToString();
						CodigoComercial.Tipo = oracleDataReader["Codigo_Tipo"].ToString();
						LineaDetalle.CodigoComercial = CodigoComercial;
						if (oracleDataReader["COD_CABYS"].ToString() != null && oracleDataReader["COD_CABYS"].ToString().Trim().Length > 0)
						{
							LineaDetalle.CodigoCABYS = oracleDataReader["COD_CABYS"].ToString().Trim();
						}
						if (oracleDataReader["REG_MEDICAMENTO"].ToString() != null && oracleDataReader["REG_MEDICAMENTO"].ToString().Trim().Length > 0)
						{
							LineaDetalle.RegistroMedicamento = oracleDataReader["REG_MEDICAMENTO"].ToString().Trim();
						}
						if (oracleDataReader["FOR_FARMACEUTICA"].ToString() != null && oracleDataReader["FOR_FARMACEUTICA"].ToString().Trim().Length > 0)
						{
							LineaDetalle.FormaFarmaceutica = oracleDataReader["FOR_FARMACEUTICA"].ToString().Trim();
						}
						if (oracleDataReader["PARTIDAARANCELARIA"].ToString() != null && oracleDataReader["PARTIDAARANCELARIA"].ToString().Trim().Length > 0)
						{
							LineaDetalle.PartidaArancelaria = oracleDataReader["PARTIDAARANCELARIA"].ToString().Trim();
						}
						LineaDetalle.Cantidad = decimal.Parse(oracleDataReader["Cantidad"].ToString());
						LineaDetalle.UnidadMedida = oracleDataReader["UnidadMedida"].ToString();
						LineaDetalle.Detalle = oracleDataReader["Detalle"].ToString();
						LineaDetalle.PrecioUnitario = Math.Round(decimal.Parse(oracleDataReader["PrecioUnitario"].ToString()), 5);
						LineaDetalle.MontoTotal = Math.Round(decimal.Parse(oracleDataReader["MontoTotal"].ToString()), 5);
						if (!string.IsNullOrEmpty(oracleDataReader["MontoDescuento"].ToString()))
						{
							Descuento descuento = new Descuento();
							descuento.MontoDescuento = Math.Round(decimal.Parse(oracleDataReader["MontoDescuento"].ToString()), 5);
							descuento.CodigoDescuento = oracleDataReader["CODIGO_DESCUENTO"].ToString();
							descuento.NaturalezaDescuento = oracleDataReader["NaturalezaDescuento"].ToString();
							LineaDetalle.Descuento = descuento;
							descuento = null;
						}
						LineaDetalle.SubTotal = Math.Round(decimal.Parse(oracleDataReader["SubTotal"].ToString()), 5);
						LineaDetalle.MontoTotalLinea = Math.Round(decimal.Parse(oracleDataReader["MontoTotalLinea"].ToString()), 5);
						if (Math.Round(decimal.Parse(oracleDataReader["BaseImponible"].ToString()), 5) > 0m)
						{
							LineaDetalle.BaseImponible = Math.Round(decimal.Parse(oracleDataReader["BaseImponible"].ToString()), 5);
						}
						if (Math.Round(decimal.Parse(oracleDataReader["IVAASUMIDOEMISOR"].ToString()), 5) > 0m)
						{
							LineaDetalle.ImpuestoAsumidoEmisorFabrica = Math.Round(decimal.Parse(oracleDataReader["IVAASUMIDOEMISOR"].ToString()), 5);
						}
						if (Math.Round(decimal.Parse(oracleDataReader["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
						{
							LineaDetalle.IVACobradoFabrica = Math.Round(decimal.Parse(oracleDataReader["IVACOBRADOFABRICA"].ToString()), 5);
						}
						try
						{
							commandText = "SELECT * FROM VENDOCDETIMPFED WHERE Clave = '" + FEE.Clave + "' AND LineaDetalle = " + LineaDetalle.NumeroLinea;
							OracleCommand oracleCommand2 = oc.CreateCommand();
							oracleCommand2.CommandText = commandText;
							OracleDataReader oracleDataReader2 = oracleCommand2.ExecuteReader();
							decimal value = default(decimal);
							Impuesto impuesto = null;
							bool flag = false;
							while (oracleDataReader2.Read())
							{
								Impuesto = new Impuesto();
								Impuesto.Codigo = oracleDataReader2["Codigo"].ToString();
								Impuesto.CodigoTarifaIVA = oracleDataReader2["CodigoTarifa"].ToString();
								if (!string.IsNullOrEmpty(oracleDataReader2["Tarifa"].ToString()))
								{
									Impuesto.Tarifa = Math.Round(Convert.ToDouble(oracleDataReader2["Tarifa"]), 5);
								}
								Impuesto.Monto = Math.Round(decimal.Parse(oracleDataReader2["Monto"].ToString()), 5);
								value += Impuesto.Monto;
								Exoneracion = null;
								flag = false;
								if (!string.IsNullOrEmpty(oracleDataReader2["Exonera_TipoDoc"].ToString()))
								{
									Exoneracion = new ExoneracionType();
									Exoneracion.TipoDocumentoEX1 = oracleDataReader2["Exonera_TipoDoc"].ToString();
									Exoneracion.NumeroDocumento = oracleDataReader2["Exonera_NumDoc"].ToString();
									Exoneracion.NombreInstitucion = oracleDataReader2["Exonera_NomInstit"].ToString();
									Exoneracion.FechaEmisionEX = oracleDataReader2["Exonera_FechaEmision"].ToString();
									if (!string.IsNullOrEmpty(oracleDataReader2["Exonera_MontoImp"].ToString()))
									{
										Exoneracion.MontoExoneracion = Math.Round(decimal.Parse(oracleDataReader2["Exonera_MontoImp"].ToString()), 5);
									}
									if (!string.IsNullOrEmpty(oracleDataReader2["Exonera_PorcCompra"].ToString()))
									{
										Exoneracion.TarifaExonerada = Convert.ToInt16(oracleDataReader2["Exonera_PorcCompra"]);
									}
									flag = true;
								}
								if (flag)
								{
									Impuesto.Exoneracion = Exoneracion;
								}
								if (Impuesto != null)
								{
									impuesto = Impuesto;
								}
							}
							LineaDetalle.Impuesto = impuesto;
							if (flag)
							{
								LineaDetalle.ImpuestoNeto = value;
							}
							oracleDataReader2.Close();
						}
						catch (Exception ex)
						{
							WriteMessageOnLog("ERROR orFEEDETTAX: " + ex.Message);
						}
						list.Add(LineaDetalle);
					}
					FEE.DetalleServicio = list;
					oracleDataReader.Close();
				}
				catch (Exception ex2)
				{
					WriteMessageOnLog("ERROR orFEEDET: " + ex2.Message);
				}
				CodigoTipoMonedaType codigoTipoMonedaType = new CodigoTipoMonedaType();
				codigoTipoMonedaType.CodigoMoneda = orFEE["CodigoMoneda"].ToString();
				codigoTipoMonedaType.TipoCambio = Math.Round(decimal.Parse(orFEE["TipoCambio"].ToString()), 5);
				ResumenFacturaTypeE resumenFacturaTypeE = new ResumenFacturaTypeE();
				resumenFacturaTypeE.CodigoTipoMoneda = codigoTipoMonedaType;
				if (!string.IsNullOrEmpty(orFEE["TotalServGravados"].ToString()))
				{
					resumenFacturaTypeE.TotalServGravados = Math.Round(decimal.Parse(orFEE["TotalServGravados"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFEE["TOTALSERVEXENTOS"].ToString()))
				{
					resumenFacturaTypeE.TotalServExentos = Math.Round(decimal.Parse(orFEE["TOTALSERVEXENTOS"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFEE["TotalMercanciasGravadas"].ToString()))
				{
					resumenFacturaTypeE.TotalMercanciasGravadas = Math.Round(decimal.Parse(orFEE["TotalMercanciasGravadas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFEE["TotalMercanciasExentas"].ToString()))
				{
					resumenFacturaTypeE.TotalMercanciasExentas = Math.Round(decimal.Parse(orFEE["TotalMercanciasExentas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFEE["TotalGravado"].ToString()))
				{
					resumenFacturaTypeE.TotalGravado = Math.Round(decimal.Parse(orFEE["TotalGravado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFEE["TotalExento"].ToString()))
				{
					resumenFacturaTypeE.TotalExento = Math.Round(decimal.Parse(orFEE["TotalExento"].ToString()), 5);
				}
				resumenFacturaTypeE.TotalVenta = Math.Round(decimal.Parse(orFEE["TotalVenta"].ToString()), 5);
				if (!string.IsNullOrEmpty(orFEE["TotalDescuentos"].ToString()))
				{
					resumenFacturaTypeE.TotalDescuentos = Math.Round(Math.Round(decimal.Parse(orFEE["TotalDescuentos"].ToString()), 6), 5);
					resumenFacturaTypeE.TotalDescuentos = Math.Round(resumenFacturaTypeE.TotalDescuentos, 5);
				}
				resumenFacturaTypeE.TotalVentaNeta = Math.Round(decimal.Parse(orFEE["TotalVentaNeta"].ToString()), 5);
				if (!string.IsNullOrEmpty(orFEE["TotalImpuesto"].ToString()))
				{
					resumenFacturaTypeE.TotalImpuesto = Math.Round(decimal.Parse(orFEE["TotalImpuesto"].ToString()), 5);
				}
				resumenFacturaTypeE.TotalComprobante = Math.Round(Convert.ToDecimal(orFEE["TotalComprobante"].ToString()), 5);
				if (!string.IsNullOrEmpty(orFEE["TotalOtrosCargos"].ToString()))
				{
					resumenFacturaTypeE.TotalOtrosCargos = Math.Round(decimal.Parse(orFEE["TotalOtrosCargos"].ToString()), 5);
				}
				FEE.ResumenFactura = resumenFacturaTypeE;
				resumenFacturaTypeE = null;
				// En el ejecutable la asignación de FEE.InformacionReferencia era inalcanzable.
				try
				{
					string commandText2 = "SELECT * FROM vendocotrfed WHERE Clave = '" + FEE.Clave + "' ORDER BY LINEADETALLE";
					OracleCommand oracleCommand3 = oc.CreateCommand();
					oracleCommand3.CommandText = commandText2;
					OracleDataReader oracleDataReader3 = oracleCommand3.ExecuteReader();
					List<OtroTexto> list2 = new List<OtroTexto>();
					while (oracleDataReader3.Read())
					{
						OtroTexto otroTexto = new OtroTexto();
						otroTexto.codigo = oracleDataReader3["NOMBRECAMPO"].ToString();
						otroTexto.Value = oracleDataReader3["valorcampo"].ToString();
						list2.Add(otroTexto);
					}
					if (!string.IsNullOrEmpty(orFEE["OBSERVACION"].ToString()))
					{
						OtroTexto otroTexto2 = new OtroTexto();
						otroTexto2.Value = orFEE["OBSERVACION"].ToString();
						list2.Add(otroTexto2);
						otroTexto2 = null;
					}
					FEE.Otros = list2;
				}
				catch (Exception ex3)
				{
					WriteMessageOnLog("ERROR orFEEDETOTROS: " + ex3.Message);
				}
			}
			catch (Exception ex4)
			{
				WriteMessageOnLog("ERROR LoadValuesToFEE: " + ex4.Message);
			}
		}

		private void LoadValuesToPE(OracleConnection oc, OracleDataReader orPE)
		{
			try
			{
				Initialize_DataModels("10");
				PE.Clave = orPE["Clave"].ToString();
				PE.NumeroConsecutivo = orPE["NumeroConsecutivo"].ToString();
				PE.FechaEmision = orPE["FechaEmision"].ToString();
				PE.ProveedorSistemas = orPE["PROVEEDOR_SISTEMAS"].ToString();
				Emisor.Nombre = orPE["Emisor_Nombre"].ToString();
				Identificacion.Tipo = orPE["Emisor_Id_Tipo"].ToString();
				Identificacion.Numero = orPE["Emisor_Id_Numero"].ToString();
				Emisor.Identificacion = Identificacion;
				Emisor.CorreoElectronico = orPE["Emisor_CorreoElectronico"].ToString();
				PE.Emisor = Emisor;
				Identificacion = new IdentificacionType();
				Ubicacion = new UbicacionType();
				Telefono = new TelefonoType();
				Fax = new FaxType();
				Receptor.Nombre = orPE["Receptor_Nombre"].ToString();
				Identificacion.Tipo = orPE["Receptor_Id_Tipo"].ToString();
				Identificacion.Numero = orPE["Receptor_Id_Numero"].ToString();
				Receptor.Identificacion = Identificacion;
				Receptor.CorreoElectronico = orPE["Receptor_CorreoElectronico"].ToString();
				if (string.IsNullOrEmpty(orPE["Receptor_CorreoElectronico"].ToString()) || string.IsNullOrEmpty(orPE["Receptor_Id_Numero"].ToString()))
				{
					Receptor.CorreoElectronico = "sincorreo@correo.sin";
					if (string.IsNullOrEmpty(orPE["Receptor_Id_Numero"].ToString()))
					{
						Receptor.Identificacion.Numero = "11111111111";
						Receptor.Identificacion.Tipo = "01";
					}
					PE.Receptor = Receptor;
					PE.CondicionVenta = "01";
				}
				else
				{
					PE.Receptor = Receptor;
					PE.CondicionVenta = orPE["CondicionVenta"].ToString();
				}
				try
				{
					string commandText = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO_TIPO, CODIGO_COD, CANTIDAD, \r\n                                       UNIDADMEDIDA, UNIDADMEDIDACOMERCIAL, DETALLE, \r\n                                       PRECIOUNITARIO, MONTOTOTAL, MONTODESCUENTO, \r\n                                       NATURALEZADESCUENTO, SUBTOTAL, TOTALIMPUESTOS, \r\n                                       MONTOTOTALLINEA, SUGERIDO, MED_IMP, \r\n                                       PRECIO_IMP, BASEIMPONIBLE, PARTIDAARANCELARIA, \r\n                                       CLASIFICACION, COD_CABYS,CODIGO_DESCUENTO,IVACOBRADOFABRICA,IVAASUMIDOEMISOR,REG_MEDICAMENTO,FOR_FARMACEUTICA FROM VENDOCDETFED WHERE CLAVE = '" + PE.Clave + "' ORDER BY LINEADETALLE";
					OracleCommand oracleCommand = oc.CreateCommand();
					oracleCommand.CommandText = commandText;
					OracleDataReader oracleDataReader = oracleCommand.ExecuteReader();
					List<LineaDetallePago> list = new List<LineaDetallePago>();
					while (oracleDataReader.Read())
					{
						LineaDetallePago = new LineaDetallePago();
						LineaDetallePago.NumeroLinea = Convert.ToInt64(oracleDataReader["LINEADETALLE"]);
						LineaDetallePago.Detalle = oracleDataReader["DETALLE"].ToString();
						LineaDetallePago.MontoTotal = Math.Round(decimal.Parse(oracleDataReader["MONTOTOTAL"].ToString()), 5);
						LineaDetallePago.SubTotal = Math.Round(decimal.Parse(oracleDataReader["SUBTOTAL"].ToString()), 5);
						try
						{
							commandText = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO, TARIFA, MONTO, \r\n                                       EXONERA_TIPODOC, EXONERA_NUMDOC, EXONERA_NOMINSTIT, \r\n                                       EXONERA_FECHAEMISION, EXONERA_MONTOIMP, EXONERA_PORCCOMPRA, \r\n                                       CODIGOTARIFA, FACTORIVA FROM VENDOCDETIMPFED WHERE Clave = '" + PE.Clave + "' AND LineaDetalle = " + oracleDataReader["LINEADETALLE"].ToString();
							OracleCommand oracleCommand2 = oc.CreateCommand();
							oracleCommand2.CommandText = commandText;
							OracleDataReader oracleDataReader2 = oracleCommand2.ExecuteReader();
							decimal value = default(decimal);
							Impuesto impuesto = null;
							bool flag = false;
							while (oracleDataReader2.Read())
							{
								Impuesto = new Impuesto();
								Impuesto.Codigo = oracleDataReader2["CODIGO"].ToString();
								Impuesto.CodigoTarifaIVA = oracleDataReader2["CODIGOTARIFA"].ToString();
								if (!string.IsNullOrEmpty(oracleDataReader2["TARIFA"].ToString()))
								{
									Impuesto.Tarifa = Math.Round(Convert.ToDouble(oracleDataReader2["TARIFA"]), 5);
								}
								Impuesto.Monto = Math.Round(decimal.Parse(oracleDataReader2["MONTO"].ToString()), 5);
								value += Impuesto.Monto;
								Exoneracion = null;
								flag = false;
								if (!string.IsNullOrEmpty(oracleDataReader2["EXONERA_TIPODOC"].ToString()))
								{
									Exoneracion = new ExoneracionType();
									Exoneracion.TipoDocumentoEX1 = oracleDataReader2["EXONERA_TIPODOC"].ToString();
									Exoneracion.NumeroDocumento = oracleDataReader2["EXONERA_NUMDOC"].ToString();
									Exoneracion.NombreInstitucion = oracleDataReader2["EXONERA_NOMINSTIT"].ToString();
									Exoneracion.FechaEmisionEX = oracleDataReader2["EXONERA_PECHAEMISION"].ToString();
									if (!string.IsNullOrEmpty(oracleDataReader2["EXONERA_MONTOIMP"].ToString()))
									{
										Exoneracion.MontoExoneracion = Math.Round(decimal.Parse(oracleDataReader2["EXONERA_MONTOIMP"].ToString()), 5);
									}
									if (!string.IsNullOrEmpty(oracleDataReader2["EXONERA_PORCCOMPRA"].ToString()))
									{
										Exoneracion.TarifaExonerada = Convert.ToInt16(oracleDataReader2["EXONERA_PORCCOMPRA"]);
									}
									flag = true;
									value -= Exoneracion.MontoExoneracion;
								}
								if (flag)
								{
									Impuesto.Exoneracion = Exoneracion;
								}
								if (Impuesto != null)
								{
									impuesto = Impuesto;
								}
							}
							LineaDetallePago.Impuesto = impuesto;
							LineaDetallePago.ImpuestoNeto = value;
							LineaDetallePago.MontoTotalLinea = Math.Round(decimal.Parse(oracleDataReader["MONTOTOTALLINEA"].ToString()), 5);
							oracleDataReader2.Close();
						}
						catch (Exception ex)
						{
							WriteMessageOnLog("ERROR orPEDETTAX: " + ex.Message);
						}
						list.Add(LineaDetallePago);
					}
					PE.DetalleServicio = list;
					oracleDataReader.Close();
				}
				catch (Exception ex2)
				{
					WriteMessageOnLog("ERROR orPEDET: " + ex2.Message);
				}
				CodigoTipoMonedaType codigoTipoMonedaType = new CodigoTipoMonedaType();
				codigoTipoMonedaType.CodigoMoneda = orPE["CodigoMoneda"].ToString();
				codigoTipoMonedaType.TipoCambio = Math.Round(decimal.Parse(orPE["TipoCambio"].ToString()), 5);
				Resumenpago = new ResumenPago();
				Resumenpago.CodigoTipoMoneda = codigoTipoMonedaType;
				Resumenpago.TotalVenta = Math.Round(decimal.Parse(orPE["TotalVenta"].ToString()), 5);
				Resumenpago.TotalVentaNeta = Math.Round(decimal.Parse(orPE["TotalVentaNeta"].ToString()), 5);
				List<TotalImpuesto> list2 = null;
				try
				{
					string commandText2 = "SELECT  CODIGO, CODIGOTARIFA, sum(MONTO-EXONERA_MONTOIMP) monto FROM VENDOCDETIMPFED WHERE Clave = '" + PE.Clave + "' group by CODIGO, CODIGOTARIFA ORDER BY CODIGO, CODIGOTARIFA";
					OracleCommand oracleCommand3 = oc.CreateCommand();
					oracleCommand3.CommandText = commandText2;
					OracleDataReader oracleDataReader3 = oracleCommand3.ExecuteReader();
					list2 = new List<TotalImpuesto>();
					TotalImpuesto totalImpuesto = null;
					while (oracleDataReader3.Read())
					{
						totalImpuesto = new TotalImpuesto();
						totalImpuesto.Codigo = oracleDataReader3["CODIGO"].ToString();
						totalImpuesto.CodigoTarifaIVA = oracleDataReader3["CODIGOTARIFA"].ToString();
						totalImpuesto.TotalMontoImpuesto = Math.Round(decimal.Parse(oracleDataReader3["MONTO"].ToString()), 5);
						list2.Add(totalImpuesto);
					}
				}
				catch (Exception ex3)
				{
					WriteMessageOnLog("ERROR orPEREMIMP: " + ex3.Message);
				}
				Resumenpago.TotalDesgloseImpuesto = new List<TotalImpuesto>();
				Resumenpago.TotalDesgloseImpuesto = list2;
				if (!string.IsNullOrEmpty(orPE["TotalImpuesto"].ToString()))
				{
					Resumenpago.TotalImpuesto = Math.Round(decimal.Parse(orPE["TotalImpuesto"].ToString()), 5);
				}
				List<MedioPagoType> list3 = null;
				try
				{
					string commandText3 = "SELECT CLAVE, CONCEPTO, nvl(TOTAL_MEDIO_PAGO,0) TOTAL_MEDIO_PAGO FROM VENDOCMEDIOSPAGO WHERE Clave = '" + PE.Clave + "'";
					OracleCommand oracleCommand4 = oc.CreateCommand();
					oracleCommand4.CommandText = commandText3;
					OracleDataReader oracleDataReader4 = oracleCommand4.ExecuteReader();
					while (oracleDataReader4.Read())
					{
						MedioPagoType medioPagoType = new MedioPagoType();
						medioPagoType.TipoMedioPago = oracleDataReader4["CONCEPTO"].ToString();
						medioPagoType.TotalMedioPago = Math.Round(decimal.Parse(oracleDataReader4["TOTAL_MEDIO_PAGO"].ToString()), 5);
						if (list3 == null)
						{
							list3 = new List<MedioPagoType>();
						}
						if (medioPagoType.TotalMedioPago > 0m)
						{
							list3.Add(medioPagoType);
						}
					}
				}
				catch (Exception ex4)
				{
					WriteMessageOnLog("ERROR oraCommPEMEDPAGOS: " + ex4.Message);
				}
				if (list3 != null)
				{
					Resumenpago.MedioPago = new List<MedioPagoType>();
					Resumenpago.MedioPago = list3;
				}
				Resumenpago.TotalComprobante = Math.Round(Convert.ToDecimal(orPE["TotalComprobante"].ToString()), 5);
				PE.ResumenFactura = Resumenpago;
				Resumenpago = null;
				bool flag2 = false;
				if (!string.IsNullOrEmpty(orPE["INFOREF_NUMERO"].ToString()))
				{
					InformacionReferencia.TipoDocIR = orPE["InfoRef_TipoDoc"].ToString();
					InformacionReferencia.Numero = orPE["InfoRef_Numero"].ToString();
					InformacionReferencia.FechaEmisionIR = orPE["InfoRef_FechaEmision"].ToString();
					InformacionReferencia.Codigo = orPE["InfoRef_Codigo"].ToString();
					InformacionReferencia.Razon = orPE["InfoRef_Razon"].ToString();
					flag2 = true;
				}
				if (flag2)
				{
					PE.InformacionReferencia = InformacionReferencia;
				}
				try
				{
					string commandText4 = "SELECT * FROM vendocotrfed WHERE Clave = '" + PE.Clave + "' ORDER BY LINEADETALLE";
					OracleCommand oracleCommand5 = oc.CreateCommand();
					oracleCommand5.CommandText = commandText4;
					OracleDataReader oracleDataReader5 = oracleCommand5.ExecuteReader();
					List<OtroTexto> list4 = new List<OtroTexto>();
					while (oracleDataReader5.Read())
					{
						OtroTexto otroTexto = new OtroTexto();
						otroTexto.codigo = oracleDataReader5["NOMBRECAMPO"].ToString();
						otroTexto.Value = oracleDataReader5["valorcampo"].ToString();
						list4.Add(otroTexto);
					}
					if (!string.IsNullOrEmpty(orPE["OBSERVACION"].ToString()))
					{
						OtroTexto otroTexto2 = new OtroTexto();
						otroTexto2.Value = orPE["OBSERVACION"].ToString();
						list4.Add(otroTexto2);
						otroTexto2 = null;
					}
					if (list4.Count > 0)
					{
						PE.Otros = list4;
					}
				}
				catch (Exception ex5)
				{
					WriteMessageOnLog("ERROR orPEDETOTROS: " + ex5.Message);
				}
			}
			catch (Exception ex6)
			{
				WriteMessageOnLog("ERROR LoadValuesToPE: " + ex6.Message);
			}
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing && components != null)
			{
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		private void InitializeComponent()
		{
			components = new Container();
			BackgroundWorker = new BackgroundWorker();
			timer1 = new System.Windows.Forms.Timer(components);
			BackgroundWorker.WorkerReportsProgress = true;
			BackgroundWorker.WorkerSupportsCancellation = true;
			base.ServiceName = "NAVIUSXMLFECR";
		}
	}
}
