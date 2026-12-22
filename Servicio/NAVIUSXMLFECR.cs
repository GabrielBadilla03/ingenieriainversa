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
				string LoggerPath = ConfigurationManager.AppSettings["Ruta_Bitacora"].ToString();
				if (!Directory.Exists(LoggerPath))
				{
					Directory.CreateDirectory(LoggerPath);
				}
				LoggerPath = Path.Combine(LoggerPath, DateTime.Now.ToString("yyyy'-'MM'-'dd") + ".log");
				using (StreamWriter sw = new StreamWriter(LoggerPath, append: true))
				{
					sw.WriteLine(DateTime.Now.ToString() + "    " + msg);
					sw.Flush();
				}
				bool winLog = Convert.ToBoolean(ConfigurationManager.AppSettings["WindowsEventLog"]);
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
			string sqlQry = "";
			try
			{
				using (OracleConnection oraConn = new OracleConnection())
				{
					oraConn.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oraConn.Open();
					if (oraConn.State == ConnectionState.Closed)
					{
						oraConn.Open();
					}
					sqlQry = "UPDATE VENDOCENCFED set estado='" + pEstado + "',MENSAJE_HACIENDA=:pMensaje,ESTADO_HACIENDA='" + pIndEstado + "' where clave='" + pClave + "'";
					OracleCommand cmd = new OracleCommand();
					cmd.Connection = oraConn;
					cmd.CommandText = sqlQry;
					if (pMensaje.Length > 3000)
					{
						cmd.Parameters.Add("pMensaje", OracleDbType.Varchar2).Value = pMensaje.Substring(0, 3000);
					}
					else
					{
						cmd.Parameters.Add("pMensaje", OracleDbType.Varchar2).Value = pMensaje;
					}
					cmd.ExecuteNonQuery();
					oraConn.Close();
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
			string rtoken = "";
			for (int i = 0; i < CIAS; i++)
			{
				if (tokens[i, 0].Equals(pCia))
				{
					rtoken = tokens[i, 1];
					break;
				}
			}
			return rtoken;
		}

		private void actualizatoken(string pCia, string ptoken, string rtoken)
		{
			WriteMessageOnLog("actualizatoken: " + pCia + " CIAS:" + CIAS);
			int g = 0;
			for (int i = 0; i < CIAS; i++)
			{
				if (tokens[i, 0] != null && tokens[i, 0].Equals(pCia))
				{
					tokens[i, 1] = ptoken;
					tokens[i, 2] = rtoken;
					g = 1;
					break;
				}
			}
			if (g != 0)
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
					g = 1;
					break;
				}
			}
		}

		private void CreaTokens()
		{
			string ClientID = "";
			string URLToken = "";
			string URLApi = "";
			string pProd = "";
			try
			{
				using (OracleConnection oraConn = new OracleConnection())
				{
					WriteMessageOnLog("CREA TOKENS");
					oraConn.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					WriteMessageOnLog("ConnectionString");
					oraConn.Open();
					WriteMessageOnLog("ConnectionString Open");
					OracleCommand oraCommFE = oraConn.CreateCommand();
					oraCommFE.CommandText = "SELECT COD_CIA,PROD,CONTRA_HACIENDA,USUARIO_HACIENDA FROM GEN_COMPANIA WHERE CERTIFICADO IS NOT NULL";
					WriteMessageOnLog("ConnectionString CommandText");
					OracleDataReader oraReader = oraCommFE.ExecuteReader();
					WriteMessageOnLog("ConnectionString ExecuteReader");
					while (oraReader.Read())
					{
						ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
						pProd = oraReader["PROD"].ToString();
						if (pProd.Equals("N"))
						{
							URLToken = ConfigurationManager.AppSettings["IdentityProvider"].ToString();
							WriteMessageOnLog("1-IdentityProvider");
							ClientID = ConfigurationManager.AppSettings["ClientID"].ToString();
							WriteMessageOnLog("2-ClientID");
							URLApi = ConfigurationManager.AppSettings["APISanbox"].ToString();
							WriteMessageOnLog("3-APISanbox");
						}
						else
						{
							URLToken = ConfigurationManager.AppSettings["IdentityProviderPord"].ToString();
							WriteMessageOnLog("01-IdentityProviderPord");
							ClientID = ConfigurationManager.AppSettings["ClientIDPord"].ToString();
							WriteMessageOnLog("02-ClientIDPord");
							URLApi = ConfigurationManager.AppSettings["APIProd"].ToString();
							WriteMessageOnLog("03-APIProd");
						}
						string baseAddress = URLToken;
						Token token = new Token();
						using (HttpClient client = new HttpClient())
						{
							Dictionary<string, string> form = new Dictionary<string, string>
							{
								{ "grant_type", "password" },
								{
									"username",
									oraReader["USUARIO_HACIENDA"].ToString()
								},
								{
									"password",
									oraReader["CONTRA_HACIENDA"].ToString()
								},
								{ "client_id", ClientID }
							};
							WriteMessageOnLog("var form " + oraReader["COD_CIA"].ToString());
							ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
							HttpResponseMessage tokenResponse = client.PostAsync(baseAddress + "token", new FormUrlEncodedContent(form)).Result;
							string tokenr = tokenResponse.Content.ReadAsStringAsync().Result;
							token = tokenResponse.Content.ReadAsAsync<Token>(new JsonMediaTypeFormatter[1]
							{
								new JsonMediaTypeFormatter()
							}).Result;
							WriteMessageOnLog("Respuesta de autenticación HTTP " + (int)tokenResponse.StatusCode);
							if (string.IsNullOrEmpty(token.Error))
							{
								WriteMessageOnLog("Token de Hacienda recibido.");
								actualizatoken(oraReader["COD_CIA"].ToString(), token.AccessToken, token.RefreshToken);
								WriteMessageOnLog("actualizatoken sale " + oraReader["COD_CIA"].ToString());
							}
							else
							{
								WriteMessageOnLog("Autenticación fallida para CIA " + oraReader["COD_CIA"].ToString());
							}
						}
					}
					oraReader.Close();
					oraConn.Close();
				}
			}
			catch (Exception ex)
			{
				WriteMessageOnLog("ERROR EN CREA TOKEN" + ex.Message);
			}
		}

		private void refrescar()
		{
			string ClientID = "";
			string URLToken = "";
			string URLApi = "";
			string pProd = "";
			try
			{
				using (OracleConnection oraConn = new OracleConnection())
				{
					oraConn.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oraConn.Open();
					OracleCommand oraCommFE = oraConn.CreateCommand();
					oraCommFE.CommandText = "SELECT COD_CIA,PROD,CONTRA_HACIENDA,USUARIO_HACIENDA FROM GEN_COMPANIA WHERE CERTIFICADO IS NOT NULL";
					OracleDataReader oraReader = oraCommFE.ExecuteReader();
					while (oraReader.Read())
					{
						pProd = oraReader["PROD"].ToString();
						for (int i = 0; i < CIAS; i++)
						{
							if (tokens[i, 0].Equals(oraReader["COD_CIA"].ToString()))
							{
								if (pProd.Equals("N"))
								{
									URLToken = ConfigurationManager.AppSettings["IdentityProvider"].ToString();
									ClientID = ConfigurationManager.AppSettings["ClientID"].ToString();
									URLApi = ConfigurationManager.AppSettings["APISanbox"].ToString();
								}
								else
								{
									URLToken = ConfigurationManager.AppSettings["IdentityProviderPord"].ToString();
									ClientID = ConfigurationManager.AppSettings["ClientIDPord"].ToString();
									URLApi = ConfigurationManager.AppSettings["APIProd"].ToString();
								}
								string baseAddress = URLToken;
								Token token = new Token();
								using (HttpClient client = new HttpClient())
								{
									Dictionary<string, string> form = new Dictionary<string, string>
									{
										{ "grant_type", "password" },
										{
											"username",
											oraReader["USUARIO_HACIENDA"].ToString()
										},
										{
											"password",
											oraReader["CONTRA_HACIENDA"].ToString()
										},
										{ "client_id", ClientID },
										{
											"refresh_token",
											tokens[i, 2]
										}
									};
									ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
									HttpResponseMessage tokenResponse = client.PostAsync(baseAddress + "logout", new FormUrlEncodedContent(form)).Result;
									client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("bearer", tokens[i, 1]);
									token = tokenResponse.Content.ReadAsAsync<Token>(new JsonMediaTypeFormatter[1]
									{
										new JsonMediaTypeFormatter()
									}).Result;
								}
							}
						}
					}
					oraReader.Close();
					oraConn.Close();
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
				using (OracleConnection oraConn = new OracleConnection())
				{
					oraConn.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oraConn.Open();
					OracleCommand oraCommFE = oraConn.CreateCommand();
					string sqlQry = "";
					sqlQry = "SELECT COUNT(COD_CIA) CIAS FROM GEN_COMPANIA WHERE CERTIFICADO IS NOT NULL";
					oraCommFE.CommandText = sqlQry;
					OracleDataReader oraReader = oraCommFE.ExecuteReader();
					while (oraReader.Read())
					{
						CIAS = int.Parse(oraReader["CIAS"].ToString());
					}
					oraReader.Close();
					sqlQry = "SELECT COUNT(USUARIO) CIAS FROM CXC_CORREO ";
					oraCommFE.CommandText = sqlQry;
					oraReader = oraCommFE.ExecuteReader();
					while (oraReader.Read())
					{
						xCorreos = int.Parse(oraReader["CIAS"].ToString());
					}
					oraReader.Close();
					CORREOS = new string[xCorreos, 8];
					if (xCorreos > 0)
					{
						sqlQry = " SELECT COD_CIA, USUARIO, PASSWORD,  SERVIDOR_SMTP, PUERTO_SMTP,  SSL_SMTP,STARTTLS FROM CXC_CORREO ";
						oraCommFE.CommandText = sqlQry;
						oraReader = oraCommFE.ExecuteReader();
						int i = 0;
						while (oraReader.Read())
						{
							CORREOS[i, 0] = oraReader["COD_CIA"].ToString();
							CORREOS[i, 1] = oraReader["USUARIO"].ToString();
							CORREOS[i, 2] = oraReader["PASSWORD"].ToString();
							CORREOS[i, 3] = oraReader["SERVIDOR_SMTP"].ToString();
							CORREOS[i, 4] = oraReader["PUERTO_SMTP"].ToString();
							CORREOS[i, 5] = oraReader["SSL_SMTP"].ToString();
							CORREOS[i, 6] = "N";
							CORREOS[i, 7] = oraReader["STARTTLS"].ToString();
							i++;
						}
						oraReader.Close();
					}
					else
					{
						WriteMessageOnLog("SIN CORREO DE RESPALDO ");
					}
					oraConn.Close();
				}
				WriteMessageOnLog("INICIANDO 0" + CIAS);
				int intervalMinutes = 5;
				int.TryParse(ConfigurationManager.AppSettings["Intervalo"].ToString(), out intervalMinutes);
				tokens = new string[CIAS, 3];
				CreaTokens();
				((ISupportInitialize)mytimer).BeginInit();
				mytimer.Enabled = true;
				mytimer.Interval = 1000 * intervalMinutes;
				mytimer.Elapsed += CrearXML;
				((ISupportInitialize)mytimer).EndInit();
				((ISupportInitialize)LogOutH).BeginInit();
				LogOutH.Enabled = true;
				LogOutH.Interval = 230000.0;
				LogOutH.Elapsed += RefrescaToken;
				((ISupportInitialize)LogOutH).EndInit();
				WriteMessageOnLog("INICIO PROCESO");
			}
			catch (Exception ex)
			{
				WriteMessageOnLog("INICIO ERROR " + ex.Message);
			}
		}

		protected override void OnStop()
		{
			refrescar();
			WriteMessageOnLog("NAVIUS XML Generator Service stopped successfully.");
		}

		private void generaPDF(string clave, string tipo, string pImp, OracleConnection OC)
		{
			string NomImpresora = "";
			string impreso = "N";
			string INFOREF_CODIGO = "00";
			string TIPODOC = "DCR";
			string TIPDOC = "01";
			string OBSERVACION = "";
			string PLAZO = "";
			string INFOREF_TIPODOC = "";
			string TRAMITA = "N";
			string REP_FACTURA = "";
			string REP_NOTACREDITO = "";
			string REP_NOTADEBITO = "";
			string REP_TIQUETE = "";
			string REP_EXPORTACION = "";
			string REP_DEVTIQUETE = "";
			string REP_FACTSIMPLI = "";
			try
			{
				OracleCommand oraCommFE = OC.CreateCommand();
				oraCommFE.Connection = OC;
				oraCommFE.CommandText = "select EXPORTADO,INFOREF_CODIGO,OBSERVACION,NVL(PLAZOCREDITO,0) PLAZOCREDITO,NVL(TIPO_DOC,'FAC') TIPO_DOC,TIPODOC,TRAMITAFACTURA,NVL(INFOREF_TIPODOC,'X') INFOREF_TIPODOC, \r\n                                              REP_FACTURA, REP_NOTACREDITO, \r\n                                              REP_NOTADEBITO, REP_TIQUETE, REP_EXPORTACION, \r\n                                              REP_DEVTIQUETE, REP_FACTSIMPLI from VENDOCENCFED,GEN_COMPANIA where CIA = COD_CIA and clave='" + clave + "'";
				oraCommFE.CommandType = CommandType.Text;
				OracleDataReader oraReader = oraCommFE.ExecuteReader();
				while (oraReader.Read())
				{
					impreso = oraReader["EXPORTADO"].ToString();
					INFOREF_CODIGO = oraReader["INFOREF_CODIGO"].ToString();
					OBSERVACION = oraReader["OBSERVACION"].ToString();
					PLAZO = oraReader["PLAZOCREDITO"].ToString();
					TIPODOC = oraReader["TIPO_DOC"].ToString();
					TIPDOC = oraReader["TIPODOC"].ToString();
					TRAMITA = oraReader["TRAMITAFACTURA"].ToString();
					INFOREF_TIPODOC = oraReader["INFOREF_TIPODOC"].ToString();
					REP_FACTURA = oraReader["REP_FACTURA"].ToString();
					REP_NOTACREDITO = oraReader["REP_NOTACREDITO"].ToString();
					REP_NOTADEBITO = oraReader["REP_NOTADEBITO"].ToString();
					REP_TIQUETE = oraReader["REP_TIQUETE"].ToString();
					REP_EXPORTACION = oraReader["REP_EXPORTACION"].ToString();
					REP_DEVTIQUETE = oraReader["REP_DEVTIQUETE"].ToString();
					REP_FACTSIMPLI = oraReader["REP_FACTSIMPLI"].ToString();
				}
				oraReader.Close();
				oraCommFE.Dispose();
				oraCommFE = null;
			}
			catch (Exception ex)
			{
				WriteMessageOnLog("error impreso: " + clave + " " + ex.Message);
			}
			if (!impreso.Equals("N"))
			{
				return;
			}
			try
			{
				ReportDocument cryRpt = null;
				cryRpt = new ReportDocument();
				TableLogOnInfos crtableLogoninfos = new TableLogOnInfos();
				ConnectionInfo crConnectionInfo = new ConnectionInfo();
				try
				{
					byte[] Arreglo_Imagen = codigoQR.GeneraCodigoQR(ConfigurationManager.AppSettings["URL"].ToString() + clave);
					ImageConverter converter = new ImageConverter();
					using (Image image = Image.FromStream(new MemoryStream(Arreglo_Imagen)))
					{
						image.Save(ConfigurationManager.AppSettings["Reporte"].ToString() + "output.PNG", System.Drawing.Imaging.ImageFormat.Png);
					}
				}
				catch (Exception ex2)
				{
					WriteMessageOnLog("Error QR: " + clave + " " + ex2.Message);
				}
				string imprimeRechazo = ConfigurationManager.AppSettings["Copias"].ToString();
				int copiasF = int.Parse(ConfigurationManager.AppSettings["Copias"].ToString());
				int copiasD = int.Parse(ConfigurationManager.AppSettings["CopiasDev"].ToString());
				NomImpresora = ConfigurationManager.AppSettings["Impresora"].ToString();
				int copias = copiasF;
				if (tipo.Equals("01"))
				{
					cryRpt.Load(ConfigurationManager.AppSettings["Reporte"].ToString() + REP_FACTURA);
				}
				if (tipo.Equals("09"))
				{
					cryRpt.Load(ConfigurationManager.AppSettings["Reporte"].ToString() + REP_EXPORTACION);
				}
				if (tipo.Equals("08"))
				{
					cryRpt.Load(ConfigurationManager.AppSettings["Reporte"].ToString() + REP_FACTSIMPLI);
				}
				if (tipo.Equals("04"))
				{
					cryRpt.Load(ConfigurationManager.AppSettings["Reporte"].ToString() + REP_TIQUETE);
				}
				if (tipo.Equals("02"))
				{
					cryRpt.Load(ConfigurationManager.AppSettings["Reporte"].ToString() + REP_NOTADEBITO);
				}
				if (tipo.Equals("03"))
				{
					if (ConfigurationManager.AppSettings["TipDev"].ToString().Equals("TQ"))
					{
						cryRpt.Load(ConfigurationManager.AppSettings["Reporte"].ToString() + REP_DEVTIQUETE);
					}
					else
					{
						cryRpt.Load(ConfigurationManager.AppSettings["Reporte"].ToString() + REP_NOTACREDITO);
						NomImpresora = ConfigurationManager.AppSettings["ImpDev"].ToString();
					}
					if ((PLAZO.Equals("1") || PLAZO.Equals("0")) && (TIPODOC.Equals("NCG") || TIPODOC.Equals("DCR")))
					{
						copias = 0;
					}
					else if (TIPDOC.Equals("03") || TIPODOC.Equals("DCR"))
					{
						copias = copiasD;
					}
				}
				Database crDatabase = cryRpt.Database;
				Tables crTables = crDatabase.Tables;
				crConnectionInfo.UserID = ConfigurationManager.AppSettings["USUARIO"].ToString();
				crConnectionInfo.Password = ConfigurationManager.AppSettings["PASSWORD"].ToString();
				crConnectionInfo.ServerName = ConfigurationManager.AppSettings["SID"].ToString();
				crConnectionInfo.DatabaseName = ConfigurationManager.AppSettings["SID"].ToString();
				crConnectionInfo.Type = ConnectionInfoType.CRQE;
				crTables = cryRpt.Database.Tables;
				foreach (Table CTable in cryRpt.Database.Tables)
				{
					CTable.LogOnInfo.ConnectionInfo = crConnectionInfo;
					TableLogOnInfo crTableLogOnInfo = CTable.LogOnInfo;
					crTableLogOnInfo.ReportName = cryRpt.Name;
					crTableLogOnInfo.TableName = CTable.Name;
					CTable.ApplyLogOnInfo(crTableLogOnInfo);
				}
				try
				{
					cryRpt.SetDatabaseLogon(ConfigurationManager.AppSettings["USUARIO"].ToString(), ConfigurationManager.AppSettings["PASSWORD"].ToString(), ConfigurationManager.AppSettings["SID"].ToString(), "", ignoreCase: true);
					cryRpt.VerifyDatabase();
				}
				catch (Exception)
				{
				}
				cryRpt.Refresh();
				cryRpt.SetDatabaseLogon(ConfigurationManager.AppSettings["USUARIO"].ToString(), ConfigurationManager.AppSettings["PASSWORD"].ToString(), ConfigurationManager.AppSettings["SID"].ToString(), "", ignoreCase: false);
				cryRpt.SetParameterValue("pclave", clave);
				cryRpt.SetParameterValue("pruta", ConfigurationManager.AppSettings["Reporte"].ToString());
				cryRpt.SetParameterValue("pcopia", "1");
				cryRpt.SetParameterValue("pqr", "output.PNG");
				int sinerror = 0;
				try
				{
					DiskFileDestinationOptions CrDiskFileDestinationOptions = new DiskFileDestinationOptions();
					PdfRtfWordFormatOptions CrFormatTypeOptions = new PdfRtfWordFormatOptions();
					CrDiskFileDestinationOptions.DiskFileName = ConfigurationManager.AppSettings["PDF"].ToString() + clave + ".pdf";
					ExportOptions CrExportOptions = cryRpt.ExportOptions;
					CrExportOptions.ExportDestinationType = ExportDestinationType.DiskFile;
					CrExportOptions.ExportFormatType = ExportFormatType.PortableDocFormat;
					CrExportOptions.DestinationOptions = CrDiskFileDestinationOptions;
					CrExportOptions.FormatOptions = CrFormatTypeOptions;
					cryRpt.Export();
					sinerror = 0;
				}
				catch (Exception ex4)
				{
					sinerror = 1;
					WriteMessageOnLog("error en generapdf: " + clave + " " + ex4.ToString());
				}
				if (sinerror == 0)
				{
					OracleCommand oraCommFE2 = OC.CreateCommand();
					OracleCommand cmdF = new OracleCommand("", OC);
					cmdF.CommandText = "UPDATE VENDOCENCFED SET EXPORTADO='S' WHERE CLAVE='" + clave + "' ";
					cmdF.CommandType = CommandType.Text;
					cmdF.ExecuteNonQuery();
					cmdF.Dispose();
					cmdF = null;
				}
				cryRpt.Dispose();
				cryRpt = null;
			}
			catch (Exception ex5)
			{
				WriteMessageOnLog("error en generapdf: " + clave + " " + ex5.ToString());
			}
		}

		private void EnvioContin(string FilePatch, string correo, string clave, string pCia)
		{
			string pdonde = "";
			try
			{
				pdonde = "1";
				EnviarConting(FilePatch, correo, clave, pCia, Xpos);
			}
			catch (Exception)
			{
				WriteMessageOnLog("ERROR EnvioContin" + Xpos + "    " + pdonde);
			}
		}

		private bool EnviarConting(string FilePatch, string correo, string clave, string pCia, int Xpos)
		{
			string donde = "";
			bool resultado = false;
			try
			{
				WriteMessageOnLog(" EnviarConting ");
				string ServidorSmtp = "";
				string PuertoSmtp = "";
				string UsuarioSmtp = "";
				string PasswordSmtp = "";
				string AsuntoMensaje = ConfigurationManager.AppSettings["AsuntoCorreo"].ToString();
				string Mensaje = ConfigurationManager.AppSettings["MensajeCorreo"].ToString();
				string SSL = "";
				string STARTTLS = "";
				string correo2 = null;
				donde = "1";
				ServidorSmtp = CORREOS[Xpos, 3].ToString();
				PuertoSmtp = CORREOS[Xpos, 4].ToString();
				UsuarioSmtp = CORREOS[Xpos, 1].ToString();
				PasswordSmtp = CORREOS[Xpos, 2].ToString();
				SSL = CORREOS[Xpos, 5].ToString();
				STARTTLS = CORREOS[Xpos, 7].ToString();
				donde = "3";
				using (OracleConnection oraConn = new OracleConnection())
				{
					donde = "4";
					oraConn.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oraConn.Open();
					OracleCommand oraCommFE = oraConn.CreateCommand();
					donde = "5";
					oraCommFE.CommandText = "SELECT C.EMAIL from GEN_CLIE_CORREOS C, VENDOCENCFED F,gen_cliente CL where c.cod_cia = f.cia and CL.COD_CLIENTE = F.COD_CLIENTE AND C.COD_CLIENTE = CL.COD_CLIENTE AND F.CIA = CL.COD_CIA AND C.TIPO = 'FE' and C.COD_CLIENTE = F.COD_CLIENTE AND F.clave = '" + clave + "'";
					OracleDataReader oraReader = oraCommFE.ExecuteReader();
					while (oraReader.Read())
					{
						donde = "6";
						correo2 = ((correo2 != null) ? (correo2 + "," + oraReader["EMAIL"].ToString()) : oraReader["EMAIL"].ToString());
						donde = "7";
					}
					oraReader.Close();
					oraConn.Close();
				}
				donde = "8";
				string estadoF = "A";
				using (OracleConnection oraConn2 = new OracleConnection())
				{
					donde = "9";
					oraConn2.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oraConn2.Open();
					OracleCommand oraCommFE2 = oraConn2.CreateCommand();
					donde = "10";
					oraCommFE2.CommandText = "select estado from VENDOCENCFED where clave in (select INFOREF_NUMERO from VENDOCENCFED where clave = '" + clave + "') and rownum = 1 ";
					donde = "11";
					OracleDataReader oraReader2 = oraCommFE2.ExecuteReader();
					while (oraReader2.Read())
					{
						estadoF = oraReader2["estado"].ToString();
					}
					donde = "12";
					oraReader2.Close();
					oraConn2.Close();
				}
				donde = "13";
				string recibe = "S";
				if (ServidorSmtp.Trim().Length > 0 && estadoF.Equals("A"))
				{
					donde = "14";
					if (correo2 != null && correo2.Trim().Length > 0 && recibe.Equals("S"))
					{
						MailMessage mail = new MailMessage();
						SmtpClient SmtpServer = new SmtpClient(ServidorSmtp);
						mail.From = new MailAddress(UsuarioSmtp);
						if (correo2.Trim().Length > 0)
						{
							mail.To.Add(correo2);
						}
						mail.Subject = AsuntoMensaje;
						string htmlString = "<html><p> Seleccion una de la opciones.</p><table style = *height: 57px;  width=486px;*><tr style = *height: 52.4px;*><td style = *width: 153.6px; height: 52.4px; background-color: #0e5293; text-align: center;*><a style = *color: #ffffff;* href = *" + ConfigurationManager.AppSettings["URLMensaje"].ToString() + "&estado=1&clave=" + clave + "*> ACEPTAR </a></td><td style = *width: 156px; height: 52.4px; background-color: #0e5293; text-align: center;* ><a style = *color: #ffffff;* href = *" + ConfigurationManager.AppSettings["URLMensaje"].ToString() + "&estado=2&clave=" + clave + "*> ACEPTAR PARCIALMENTE </a></td><td style = *width: 156px; height: 52.4px; background-color: #0e5293; text-align: center;*><a style = *color: #ffffff;* href = *" + ConfigurationManager.AppSettings["URLMensaje"].ToString() + "&estado=3&clave=" + clave + "*> RECHAZAR </a></td></tr></table></html>";
						mail.IsBodyHtml = false;
						mail.Body = Mensaje;
						try
						{
							Attachment attachment = new Attachment(FilePatch);
							mail.Attachments.Add(attachment);
						}
						catch (Exception)
						{
							WriteMessageOnLog("No se encontro el archivo: " + FilePatch);
						}
						string xmlfile = FilePatch.Replace(".pdf", ".xml");
						try
						{
							Attachment attachment = new Attachment(xmlfile);
							mail.Attachments.Add(attachment);
						}
						catch (Exception)
						{
							WriteMessageOnLog("No se encontro el archivo: " + FilePatch);
						}
						try
						{
							Attachment attachment = new Attachment(ConfigurationManager.AppSettings["PDF"].ToString() + "H" + clave + ".xml");
							mail.Attachments.Add(attachment);
						}
						catch (Exception)
						{
							WriteMessageOnLog("No se encontro el archivo: " + ConfigurationManager.AppSettings["PDF"].ToString() + "H" + clave + ".xml");
						}
						ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
						SmtpServer.Port = int.Parse(PuertoSmtp);
						if (STARTTLS.Equals("S"))
						{
							SmtpServer.TargetName = "STARTTLS/" + ServidorSmtp;
						}
						if (SSL.Equals("S"))
						{
							SmtpServer.EnableSsl = true;
						}
						else
						{
							SmtpServer.EnableSsl = false;
						}
						SmtpServer.DeliveryMethod = SmtpDeliveryMethod.Network;
						SmtpServer.UseDefaultCredentials = false;
						SmtpServer.Credentials = new NetworkCredential(UsuarioSmtp, PasswordSmtp);
						SmtpServer.Send(mail);
						using (OracleConnection oraConn3 = new OracleConnection())
						{
							oraConn3.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
							oraConn3.Open();
							string sqlQ = "UPDATE VENDOCENCFED set ENVIO_CORREO='S' where CLAVE='" + clave + "' and CIA='" + pCia + "'";
							OracleCommand cmd = new OracleCommand();
							cmd.Connection = oraConn3;
							cmd.CommandText = sqlQ;
							cmd.ExecuteNonQuery();
							oraConn3.Close();
							oraConn3.Dispose();
						}
						SmtpServer.Dispose();
						SmtpServer = null;
						mail.Dispose();
						mail = null;
						resultado = true;
					}
				}
				return resultado;
			}
			catch (Exception ex4)
			{
				WriteMessageOnLog("EnviarConting Error " + donde + " " + ex4.Message);
				if (ex4.Message.ToUpper().Contains("LIMIT"))
				{
					Xpos = ((Xpos < xCorreos) ? (Xpos + 1) : 0);
					EnvioContin(FilePatch, correo, clave, pCia);
				}
				else if (!ex4.Message.ToLower().Contains("specified"))
				{
					using (OracleConnection oraConn4 = new OracleConnection())
					{
						oraConn4.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
						oraConn4.Open();
						string sqlQ2 = "UPDATE VENDOCENCFED set ENVIO_CORREO=DECODE(ENVIO_CORREO,'E','X','E') where CLAVE='" + clave + "' and CIA='" + pCia + "'";
						OracleCommand cmd2 = new OracleCommand();
						cmd2.Connection = oraConn4;
						cmd2.CommandText = sqlQ2;
						cmd2.ExecuteNonQuery();
						oraConn4.Close();
						oraConn4.Dispose();
					}
				}
				return false;
			}
		}

		private bool Enviar(string FilePatch, string correo, string clave, string pCia)
		{
			string donde = "";
			bool resultado = false;
			string UsuarioSmtp = "";
			string ServidorSmtp = "";
			string PuertoSmtp = "";
			string SSL = "";
			string STARTTLS = "";
			string PasswordSmtp = "";
			try
			{
				WriteMessageOnLog("ENVIANDO CORREO..." + clave);
				string NomCia = "";
				string FechaDoc = "";
				string Consecutivo = "";
				string NomCliente = "";
				string AsuntoMensaje = ConfigurationManager.AppSettings["AsuntoCorreo"].ToString();
				string Mensaje = ConfigurationManager.AppSettings["MensajeCorreo"].ToString();
				string correo2 = null;
				donde = "1";
				using (OracleConnection oraConn = new OracleConnection())
				{
					oraConn.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oraConn.Open();
					OracleCommand oraCommFE = oraConn.CreateCommand();
					donde = "2";
					oraCommFE.CommandText = "SELECT A.SERVIDOR_SMTP,A.PUERTO_STMP,A.USUARIO,A.PASSWORD,A.SSL,B.DES_NOMCOMERCIAL,A.STARTTLS FROM GEN_SENDMAIL A,GEN_COMPANIA B \r\n                                              WHERE A.COD_CIA = B.COD_CIA AND A.COD_MAIL = 'FAC' AND A.COD_CIA = '" + pCia + "'";
					OracleDataReader oraReader = oraCommFE.ExecuteReader();
					while (oraReader.Read())
					{
						donde = "02";
						ServidorSmtp = oraReader["SERVIDOR_SMTP"].ToString();
						PuertoSmtp = oraReader["PUERTO_STMP"].ToString();
						UsuarioSmtp = oraReader["USUARIO"].ToString();
						PasswordSmtp = oraReader["PASSWORD"].ToString();
						SSL = oraReader["SSL"].ToString();
						STARTTLS = oraReader["STARTTLS"].ToString();
						NomCia = oraReader["DES_NOMCOMERCIAL"].ToString();
					}
					oraReader.Close();
					oraConn.Close();
				}
				donde = "3";
				using (OracleConnection oraConn2 = new OracleConnection())
				{
					donde = "4";
					oraConn2.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oraConn2.Open();
					OracleCommand oraCommFE2 = oraConn2.CreateCommand();
					donde = "5";
					oraCommFE2.CommandText = "SELECT C.EMAIL,F.NUMEROCONSECUTIVO,TO_CHAR(SYSDATE,'DD/MM/YYYY') FECHA ,CL.DES_RAZSOCIAL from GEN_CLIE_CORREOS C, VENDOCENCFED F,gen_cliente CL where lower(C.EMAIL) not like '%sincorreo%' and  c.cod_cia=f.cia and CL.COD_CLIENTE=F.COD_CLIENTE AND C.COD_CLIENTE=CL.COD_CLIENTE AND F.CIA=CL.COD_CIA AND C.TIPO='FE' and C.COD_CLIENTE=F.COD_CLIENTE AND  F.clave ='" + clave + "'";
					OracleDataReader oraReader2 = oraCommFE2.ExecuteReader();
					while (oraReader2.Read())
					{
						FechaDoc = oraReader2["FECHA"].ToString();
						Consecutivo = oraReader2["NUMEROCONSECUTIVO"].ToString();
						NomCliente = oraReader2["DES_RAZSOCIAL"].ToString();
						donde = "6";
						correo2 = ((correo2 != null) ? (correo2 + "," + oraReader2["EMAIL"].ToString()) : oraReader2["EMAIL"].ToString());
						donde = "7";
					}
					oraReader2.Close();
					oraConn2.Close();
				}
				donde = "8";
				string estadoF = "A";
				using (OracleConnection oraConn3 = new OracleConnection())
				{
					donde = "9";
					oraConn3.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oraConn3.Open();
					OracleCommand oraCommFE3 = oraConn3.CreateCommand();
					donde = "10";
					oraCommFE3.CommandText = "select estado,tipodoc from VENDOCENCFED where clave in (select INFOREF_NUMERO from VENDOCENCFED where clave = '" + clave + "') and tipodoc in('03','02') and rownum = 1 ";
					donde = "11";
					OracleDataReader oraReader3 = oraCommFE3.ExecuteReader();
					while (oraReader3.Read())
					{
						estadoF = oraReader3["estado"].ToString();
						if (oraReader3["tipodoc"].ToString().Equals("08"))
						{
							estadoF = "R";
						}
					}
					donde = "12";
					oraReader3.Close();
					oraConn3.Close();
				}
				donde = "13";
				string recibe = "S";
				if (ServidorSmtp.Trim().Length > 0 && estadoF.Equals("A") && correo2 != null)
				{
					donde = "14";
					if (correo2 != null && correo2.Trim().Length > 0 && recibe.Equals("S"))
					{
						MailMessage mail = new MailMessage();
						SmtpClient SmtpServer = new SmtpClient(ServidorSmtp);
						mail.From = new MailAddress(UsuarioSmtp);
						if (correo2.Trim().Length > 0)
						{
							mail.To.Add(correo2);
						}
						mail.Subject = "Doc Electronico consecutivo " + Consecutivo + " del " + FechaDoc + " emitida por " + NomCia + " para " + NomCliente;
						mail.Body = Mensaje;
						try
						{
							Attachment attachment = new Attachment(FilePatch);
							mail.Attachments.Add(attachment);
						}
						catch (Exception)
						{
							WriteMessageOnLog("No se encontro el archivo: " + FilePatch);
						}
						string xmlfile = FilePatch.Replace(".pdf", ".xml");
						try
						{
							Attachment attachment = new Attachment(xmlfile);
							mail.Attachments.Add(attachment);
						}
						catch (Exception)
						{
							WriteMessageOnLog("No se encontro el archivo: " + FilePatch);
						}
						try
						{
							Attachment attachment = new Attachment(ConfigurationManager.AppSettings["PDF"].ToString() + "H" + clave + ".xml");
							mail.Attachments.Add(attachment);
						}
						catch (Exception)
						{
							WriteMessageOnLog("No se encontro el archivo: " + ConfigurationManager.AppSettings["PDF"].ToString() + "H" + clave + ".xml");
						}
						ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
						SmtpServer.Port = int.Parse(PuertoSmtp);
						if (STARTTLS.Equals("S"))
						{
							SmtpServer.TargetName = "STARTTLS/" + ServidorSmtp;
						}
						if (SSL.Equals("S"))
						{
							SmtpServer.EnableSsl = true;
						}
						else
						{
							SmtpServer.EnableSsl = false;
						}
						SmtpServer.DeliveryMethod = SmtpDeliveryMethod.Network;
						SmtpServer.UseDefaultCredentials = false;
						SmtpServer.Credentials = new NetworkCredential(UsuarioSmtp, PasswordSmtp);
						donde = "15";
						WriteMessageOnLog("ENVIO CORREO " + clave);
						SmtpServer.Send(mail);
						donde = "155";
						using (OracleConnection oraConn4 = new OracleConnection())
						{
							oraConn4.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
							oraConn4.Open();
							string sqlQ = "UPDATE VENDOCENCFED set ENVIO_CORREO='S' where CLAVE='" + clave + "' and CIA='" + pCia + "'";
							OracleCommand cmd = new OracleCommand();
							cmd.Connection = oraConn4;
							cmd.CommandText = sqlQ;
							cmd.ExecuteNonQuery();
							oraConn4.Close();
							oraConn4.Dispose();
						}
						donde = "16";
						SmtpServer.Dispose();
						SmtpServer = null;
						mail.Dispose();
						mail = null;
						resultado = true;
					}
				}
				return resultado;
			}
			catch (Exception ex4)
			{
				if ((xCorreos > 1 && ex4.Message.ToUpper().Contains("LIMIT")) || ex4.Message.ToUpper().Contains("OUT") || ex4.Message.ToUpper().Contains("INCO") || donde.Equals("15"))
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
					using (OracleConnection oraConn5 = new OracleConnection())
					{
						oraConn5.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
						oraConn5.Open();
						string sqlQ2 = "UPDATE VENDOCENCFED set ENVIO_CORREO=DECODE(ENVIO_CORREO,'E','X','E') where CLAVE='" + clave + "' and CIA='" + pCia + "'";
						OracleCommand cmd2 = new OracleCommand();
						cmd2.Connection = oraConn5;
						cmd2.CommandText = sqlQ2;
						cmd2.ExecuteNonQuery();
						oraConn5.Close();
						oraConn5.Dispose();
					}
				}
				return false;
			}
		}

		private bool EnviarRechazo(string FilePatch, string correo, string clave, string pCia)
		{
			bool resultado = false;
			try
			{
				string ServidorSmtp = "";
				string PuertoSmtp = "";
				string UsuarioSmtp = "";
				string PasswordSmtp = "";
				string AsuntoMensaje = "RECHAZO HACIENDA";
				string Mensaje = ConfigurationManager.AppSettings["MensajeCorreo"].ToString();
				string SSL = "";
				using (OracleConnection oraConn = new OracleConnection())
				{
					oraConn.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oraConn.Open();
					OracleCommand oraCommFE = oraConn.CreateCommand();
					oraCommFE.CommandText = "SELECT SERVIDOR_SMTP,PUERTO_STMP,USUARIO,PASSWORD,SSL FROM GEN_SENDMAIL WHERE COD_MAIL='FAC' AND COD_CIA='" + pCia + "'";
					OracleDataReader oraReader = oraCommFE.ExecuteReader();
					while (oraReader.Read())
					{
						ServidorSmtp = oraReader["SERVIDOR_SMTP"].ToString();
						PuertoSmtp = oraReader["PUERTO_STMP"].ToString();
						UsuarioSmtp = oraReader["USUARIO"].ToString();
						PasswordSmtp = oraReader["PASSWORD"].ToString();
						SSL = oraReader["SSL"].ToString();
					}
					oraReader.Close();
					oraConn.Close();
				}
				string correo2 = "";
				using (OracleConnection oraConn2 = new OracleConnection())
				{
					oraConn2.ConnectionString = ConfigurationManager.AppSettings["OracleConnectionString"].ToString();
					oraConn2.Open();
					OracleCommand oraCommFE2 = oraConn2.CreateCommand();
					oraCommFE2.CommandText = "SELECT EMISOR_CORREOELECTRONICO from VENDOCENCFED where clave ='" + clave + "'";
					OracleDataReader oraReader2 = oraCommFE2.ExecuteReader();
					while (oraReader2.Read())
					{
						correo2 = oraReader2["EMISOR_CORREOELECTRONICO"].ToString();
					}
					oraReader2.Close();
					oraConn2.Close();
				}
				string recibe = "S";
				if (ServidorSmtp.Trim().Length > 0 && correo2.Trim().Length > 0 && recibe.Equals("S"))
				{
					MailMessage mail = new MailMessage();
					SmtpClient SmtpServer = new SmtpClient(ServidorSmtp);
					mail.From = new MailAddress(UsuarioSmtp);
					if (correo2.Trim().Length > 0)
					{
						mail.To.Add(correo2);
					}
					mail.Subject = AsuntoMensaje;
					mail.Body = "HACIENDA RECHAZO EL DOCUMENTO REVISAR EL XML PARA EVALUAR LOS MOTIVOS DE RECHAZO";
					Attachment attachment = new Attachment(FilePatch);
					mail.Attachments.Add(attachment);
					SmtpServer.Port = int.Parse(PuertoSmtp);
					SmtpServer.Credentials = new NetworkCredential(UsuarioSmtp, PasswordSmtp);
					if (SSL.Equals("S"))
					{
						SmtpServer.EnableSsl = true;
					}
					else
					{
						SmtpServer.EnableSsl = false;
					}
					SmtpServer.Send(mail);
					SmtpServer.Dispose();
					SmtpServer = null;
					mail.Dispose();
					mail = null;
					resultado = true;
				}
				return resultado;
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
				bool appendMode = false;
				Encoding encoding = Encoding.GetEncoding("UTF-8");
				XmlDocument xmlDoc = new XmlDocument();
				string xmlFilename = Path.Combine(workDir, docKey + ".xml");
				try
				{
					if (File.Exists(xmlFilename))
					{
						File.Delete(xmlFilename);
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
					XmlSerializer x7 = new XmlSerializer(FE.GetType());
					using (StreamWriter sw7 = new StreamWriter(xmlFilename, appendMode, encoding))
					{
						XmlSerializerNamespaces nam7 = new XmlSerializerNamespaces();
						nam7.Add("ds", "http://www.w3.org/2000/09/xmldsig#");
						nam7.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
						x7.Serialize(sw7, FE, nam7);
					}
					break;
				}
				case 2:
				{
					XmlSerializer x6 = new XmlSerializer(ND.GetType());
					using (StreamWriter sw6 = new StreamWriter(xmlFilename, appendMode, encoding))
					{
						XmlSerializerNamespaces nam6 = new XmlSerializerNamespaces();
						nam6.Add("ds", "http://www.w3.org/2000/09/xmldsig#");
						nam6.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
						x6.Serialize(sw6, ND, nam6);
					}
					break;
				}
				case 3:
				{
					XmlSerializer x5 = new XmlSerializer(NC.GetType());
					using (StreamWriter sw5 = new StreamWriter(xmlFilename, appendMode, encoding))
					{
						XmlSerializerNamespaces nam5 = new XmlSerializerNamespaces();
						nam5.Add("ds", "http://www.w3.org/2000/09/xmldsig#");
						nam5.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
						x5.Serialize(sw5, NC, nam5);
					}
					break;
				}
				case 4:
				{
					XmlSerializer x4 = new XmlSerializer(TE.GetType());
					using (StreamWriter sw4 = new StreamWriter(xmlFilename, appendMode, encoding))
					{
						XmlSerializerNamespaces nam4 = new XmlSerializerNamespaces();
						nam4.Add("ds", "http://www.w3.org/2000/09/xmldsig#");
						nam4.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
						x4.Serialize(sw4, TE, nam4);
					}
					break;
				}
				case 8:
				{
					XmlSerializer x3 = new XmlSerializer(FC.GetType());
					using (StreamWriter sw3 = new StreamWriter(xmlFilename, appendMode, encoding))
					{
						XmlSerializerNamespaces nam3 = new XmlSerializerNamespaces();
						nam3.Add("ds", "http://www.w3.org/2000/09/xmldsig#");
						nam3.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
						x3.Serialize(sw3, FC, nam3);
					}
					break;
				}
				case 9:
				{
					XmlSerializer x2 = new XmlSerializer(FEE.GetType());
					using (StreamWriter sw2 = new StreamWriter(xmlFilename, appendMode, encoding))
					{
						XmlSerializerNamespaces nam2 = new XmlSerializerNamespaces();
						nam2.Add("ds", "http://www.w3.org/2000/09/xmldsig#");
						nam2.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
						x2.Serialize(sw2, FEE, nam2);
					}
					break;
				}
				case 10:
				{
					XmlSerializer x = new XmlSerializer(PE.GetType());
					using (StreamWriter sw = new StreamWriter(xmlFilename, appendMode, encoding))
					{
						XmlSerializerNamespaces nam = new XmlSerializerNamespaces();
						nam.Add("ds", "http://www.w3.org/2000/09/xmldsig#");
						nam.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
						x.Serialize(sw, PE, nam);
					}
					break;
				}
				}
				X509Certificate2 uidCert = new X509Certificate2(ConfigurationManager.AppSettings["Certificado"].ToString() + vCertificado, vPIN, X509KeyStorageFlags.DefaultKeySet);
				xmlDoc.Load(xmlFilename);
				xmlDoc.PreserveWhitespace = true;
				switch (docType)
				{
				case 1:
				{
					XmlAttribute schemaLocation13 = xmlDoc.CreateAttribute("xsi", "schemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
					schemaLocation13.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/facturaElectronica";
					xmlDoc.DocumentElement.SetAttributeNode(schemaLocation13);
					XmlAttribute schemaLocation14 = xmlDoc.CreateAttribute("", "xmlns", "http://www.w3.org/2000/xmlns/");
					schemaLocation14.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/facturaElectronica";
					xmlDoc.DocumentElement.SetAttributeNode(schemaLocation14);
					break;
				}
				case 2:
				{
					XmlAttribute schemaLocation11 = xmlDoc.CreateAttribute("xsi", "schemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
					schemaLocation11.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/notaDebitoElectronica";
					xmlDoc.DocumentElement.SetAttributeNode(schemaLocation11);
					XmlAttribute schemaLocation12 = xmlDoc.CreateAttribute("", "xmlns", "http://www.w3.org/2000/xmlns/");
					schemaLocation12.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/notaDebitoElectronica";
					xmlDoc.DocumentElement.SetAttributeNode(schemaLocation12);
					break;
				}
				case 3:
				{
					XmlAttribute schemaLocation9 = xmlDoc.CreateAttribute("xsi", "schemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
					schemaLocation9.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/notaCreditoElectronica";
					xmlDoc.DocumentElement.SetAttributeNode(schemaLocation9);
					XmlAttribute schemaLocation10 = xmlDoc.CreateAttribute("", "xmlns", "http://www.w3.org/2000/xmlns/");
					schemaLocation10.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/notaCreditoElectronica";
					xmlDoc.DocumentElement.SetAttributeNode(schemaLocation10);
					break;
				}
				case 4:
				{
					XmlAttribute schemaLocation7 = xmlDoc.CreateAttribute("xsi", "schemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
					schemaLocation7.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/tiqueteElectronico";
					xmlDoc.DocumentElement.SetAttributeNode(schemaLocation7);
					XmlAttribute schemaLocation8 = xmlDoc.CreateAttribute("", "xmlns", "http://www.w3.org/2000/xmlns/");
					schemaLocation8.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/tiqueteElectronico";
					xmlDoc.DocumentElement.SetAttributeNode(schemaLocation8);
					break;
				}
				case 8:
				{
					XmlAttribute schemaLocation5 = xmlDoc.CreateAttribute("xsi", "schemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
					schemaLocation5.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/facturaElectronicaCompra";
					xmlDoc.DocumentElement.SetAttributeNode(schemaLocation5);
					XmlAttribute schemaLocation6 = xmlDoc.CreateAttribute("", "xmlns", "http://www.w3.org/2000/xmlns/");
					schemaLocation6.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/facturaElectronicaCompra";
					xmlDoc.DocumentElement.SetAttributeNode(schemaLocation6);
					break;
				}
				case 9:
				{
					XmlAttribute schemaLocation3 = xmlDoc.CreateAttribute("xsi", "schemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
					schemaLocation3.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/facturaElectronicaExportacion";
					xmlDoc.DocumentElement.SetAttributeNode(schemaLocation3);
					XmlAttribute schemaLocation4 = xmlDoc.CreateAttribute("", "xmlns", "http://www.w3.org/2000/xmlns/");
					schemaLocation4.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/facturaElectronicaExportacion";
					xmlDoc.DocumentElement.SetAttributeNode(schemaLocation4);
					break;
				}
				case 10:
				{
					XmlAttribute schemaLocation = xmlDoc.CreateAttribute("xsi", "schemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
					schemaLocation.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/reciboElectronicoPago";
					xmlDoc.DocumentElement.SetAttributeNode(schemaLocation);
					XmlAttribute schemaLocation2 = xmlDoc.CreateAttribute("", "xmlns", "http://www.w3.org/2000/xmlns/");
					schemaLocation2.Value = "https://cdn.comprobanteselectronicos.go.cr/xml-schemas/v4.4/reciboElectronicoPago";
					xmlDoc.DocumentElement.SetAttributeNode(schemaLocation2);
					break;
				}
				}
				xmlDoc.Save(xmlFilename);
				SignXml(xmlFilename, uidCert);
			}
			catch (Exception ex2)
			{
				WriteMessageOnLog("GenerateXML ERROR: " + ex2.Message);
			}
		}

		private SignatureParameters ObtenerParametrosFirma()
		{
			SignatureParameters parametros = new SignatureParameters();
			parametros.SignatureMethod = SignatureMethod.RSAwithSHA256;
			parametros.SigningDate = DateTime.Now;
			SignatureCommitment sc = new SignatureCommitment(SignatureCommitmentType.ProofOfOrigin);
			parametros.SignatureCommitments.Add(sc);
			return parametros;
		}

		private SignaturePolicyInfo ObtenerPolitica()
		{
			SignaturePolicyInfo spi = new SignaturePolicyInfo();
			spi.PolicyIdentifier = "https://atv.hacienda.go.cr/ATV/ComprobanteElectronico/docs/esquemas/2024/v4.4/Resolucion_General_sobre_disposiciones_tecnicas_comprobantes_electronicos_para_efectos_tributarios.pdf";
			spi.PolicyHash = "DWxin1xWOeI8OuWQXazh4VjLWAaCLAA954em7DMh0h8=";
			return spi;
		}

		public bool VerifyXmlFileYa(string Name)
		{
			bool resultado = false;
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
				XmlNodeList nodeList = xmlDocument.GetElementsByTagName("ds:Signature");
				signedXml.LoadXml((XmlElement)nodeList[0]);
				if (nodeList.Count <= 0)
				{
					resultado = false;
				}
				if (nodeList.Count >= 1)
				{
					resultado = true;
				}
				resultado = signedXml.CheckSignature();
				xmlDocument = null;
				return resultado;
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
			bool resultado = false;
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
				XmlNodeList nodeList = xmlDocument.GetElementsByTagName("ds:Signature");
				signedXml.LoadXml((XmlElement)nodeList[0]);
				if (nodeList.Count <= 0)
				{
					resultado = false;
					throw new CryptographicException("Verification failed: No Signature was found in the document.");
				}
				if (nodeList.Count >= 2)
				{
					resultado = false;
					throw new CryptographicException("Verification failed: More that one signature was found for the document.");
				}
				if (nodeList.Count == 1)
				{
					resultado = true;
				}
				resultado = signedXml.CheckSignature();
				xmlDocument = null;
				return resultado;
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
			SignatureParameters parametros = ObtenerParametrosFirma();
			parametros.SignaturePolicyInfo = ObtenerPolitica();
			parametros.SignaturePackaging = SignaturePackaging.ENVELOPED;
			parametros.SignerRole = new SignerRole();
			parametros.SignerRole.ClaimedRoles.Add("ObligadoTributario");
			parametros.DataFormat = new DataFormat();
			parametros.DataFormat.MimeType = "text/xml";
			Signer signer = (parametros.Signer = new Signer(uidCert));
			SignatureDocument _signatureDocument;
			using (signer)
			{
				if (parametros.SignaturePackaging != SignaturePackaging.EXTERNALLY_DETACHED)
				{
					using (FileStream fs = new FileStream(xmlDoc, FileMode.Open))
					{
						_signatureDocument = xadesService.Sign(fs, parametros);
					}
				}
				else
				{
					_signatureDocument = xadesService.Sign(null, parametros);
				}
			}
			_signatureDocument.Save(xmlDoc);
		}

		public void lee_respuesta(string pCia, string pClave, string pArchivo, string CorreoReceptor, string correoEmisor, OracleConnection OC)
		{
			try
			{
				XmlDocument xmldoc = new XmlDocument();
				xmldoc.Load(pArchivo);
				XmlNodeList elemList = xmldoc.GetElementsByTagName("Mensaje");
				string Mensaje = elemList[0].InnerText;
				elemList = xmldoc.GetElementsByTagName("DetalleMensaje");
				string DetalleMensaje = elemList[0].InnerText;
				if (Mensaje.Equals("1"))
				{
					actualiza_estado(pClave, "A", DetalleMensaje, Mensaje, OC);
					if (CorreoReceptor != null && CorreoReceptor.Trim().Length > 0)
					{
						Enviar(ConfigurationManager.AppSettings["PDF"].ToString() + pClave + ".pdf", CorreoReceptor, pClave, pCia);
					}
					else
					{
						WriteMessageOnLog("RECEPTOR SIN CORREO...");
					}
				}
				else if (Mensaje.Equals("3"))
				{
					actualiza_estado(pClave, "R", DetalleMensaje, Mensaje, OC);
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
				short numLinea = 1;
				try
				{
					string sqlQry = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO_TIPO, CODIGO_COD, CANTIDAD, \r\n                                       UNIDADMEDIDA, UNIDADMEDIDACOMERCIAL, DETALLE, \r\n                                       PRECIOUNITARIO, MONTOTOTAL, MONTODESCUENTO, \r\n                                       NATURALEZADESCUENTO, SUBTOTAL, TOTALIMPUESTOS, \r\n                                       MONTOTOTALLINEA, SUGERIDO, MED_IMP, \r\n                                       PRECIO_IMP, nvl(BASEIMPONIBLE,0) BASEIMPONIBLE, PARTIDAARANCELARIA,\r\n                                       CLASIFICACION, COD_CABYS,CODIGO_DESCUENTO,nvl(IVACOBRADOFABRICA,0) IVACOBRADOFABRICA,nvl(IVAASUMIDOEMISOR,0) IVAASUMIDOEMISOR,\r\n                                       REG_MEDICAMENTO,FOR_FARMACEUTICA,CODIGO_COMBO,CODIGO_BONIF,LINEACOMBO FROM VENDOCDETFED \r\n                                       WHERE (CODIGO_COMBO IS NULL OR CODIGO_COD=CODIGO_COMBO OR CODIGO_BONIF IS NOT NULL) AND CLAVE = '" + FE.Clave + "' ORDER BY LINEADETALLE";
					OracleCommand oraCommFEDET = oc.CreateCommand();
					oraCommFEDET.CommandText = sqlQry;
					OracleDataReader orFEDET = oraCommFEDET.ExecuteReader();
					List<LineaDetalle> LDetalle = new List<LineaDetalle>();
					while (orFEDET.Read())
					{
						List<LineaDetalleSurtido> lDetalleSurtido = null;
						LineaDetalle = new LineaDetalle();
						LineaDetalle.NumeroLinea = numLinea;
						if (orFEDET["COD_CABYS"].ToString() != null && orFEDET["COD_CABYS"].ToString().Trim().Length > 0)
						{
							LineaDetalle.CodigoCABYS = orFEDET["COD_CABYS"].ToString().Trim();
						}
						if (orFEDET["REG_MEDICAMENTO"].ToString() != null && orFEDET["REG_MEDICAMENTO"].ToString().Trim().Length > 0)
						{
							LineaDetalle.RegistroMedicamento = orFEDET["REG_MEDICAMENTO"].ToString().Trim();
						}
						if (orFEDET["FOR_FARMACEUTICA"].ToString() != null && orFEDET["FOR_FARMACEUTICA"].ToString().Trim().Length > 0)
						{
							LineaDetalle.FormaFarmaceutica = orFEDET["FOR_FARMACEUTICA"].ToString().Trim();
						}
						LineaDetalle.Cantidad = decimal.Parse(orFEDET["CANTIDAD"].ToString());
						LineaDetalle.UnidadMedida = orFEDET["UNIDADMEDIDA"].ToString();
						LineaDetalle.Detalle = orFEDET["DETALLE"].ToString();
						LineaDetalle.PrecioUnitario = Math.Round(decimal.Parse(orFEDET["PRECIOUNITARIO"].ToString()), 5);
						if (!string.IsNullOrEmpty(orFEDET["CODIGO_COMBO"].ToString()) && string.IsNullOrEmpty(orFEDET["CODIGO_BONIF"].ToString()))
						{
							string sqlQrySur = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO_TIPO, CODIGO_COD, CANTIDAD, \r\n                                       UNIDADMEDIDA, UNIDADMEDIDACOMERCIAL, DETALLE, \r\n                                       PRECIOUNITARIO, MONTOTOTAL, MONTODESCUENTO, \r\n                                       NATURALEZADESCUENTO, SUBTOTAL, TOTALIMPUESTOS, \r\n                                       MONTOTOTALLINEA, SUGERIDO, MED_IMP, \r\n                                       PRECIO_IMP, nvl(BASEIMPONIBLE,0) BASEIMPONIBLE, PARTIDAARANCELARIA,\r\n                                       CLASIFICACION, COD_CABYS,CODIGO_DESCUENTO,nvl(IVACOBRADOFABRICA,0) IVACOBRADOFABRICA,nvl(IVAASUMIDOEMISOR,0) IVAASUMIDOEMISOR,\r\n                                       REG_MEDICAMENTO,FOR_FARMACEUTICA,CODIGO_COMBO,CODIGO_BONIF,LINEACOMBO FROM VENDOCDETFED \r\n                                       WHERE CODIGO_COD<>CODIGO_COMBO AND (CODIGO_COMBO ='" + orFEDET["CODIGO_COMBO"].ToString() + "' and CODIGO_BONIF IS  NULL) AND CLAVE = '" + FE.Clave + "' ORDER BY LINEADETALLE";
							LineaDetalle.Cantidad = 1m;
							OracleCommand oraCommDETSur = oc.CreateCommand();
							oraCommDETSur.CommandText = sqlQrySur;
							OracleDataReader orDETSur = oraCommDETSur.ExecuteReader();
							CodigoComercialSurtido codigoComercialSurtido = null;
							decimal imponibleSurtido = default(decimal);
							decimal MontoTotalSurtido = default(decimal);
							decimal SubTotalSurtido = default(decimal);
							decimal MontoTotalImpuesto = default(decimal);
							decimal MontoTotalLinea = default(decimal);
							decimal PrecioSurtido = default(decimal);
							decimal MontoDescuento = default(decimal);
							while (orDETSur.Read())
							{
								LineaDetalleSurtido Surtido = new LineaDetalleSurtido();
								codigoComercialSurtido = null;
								codigoComercialSurtido = new CodigoComercialSurtido();
								codigoComercialSurtido.CodigoSurtido = orDETSur["CODIGO_COD"].ToString();
								codigoComercialSurtido.TipoSurtido = orDETSur["CODIGO_TIPO"].ToString();
								Surtido.CodigoComercialSurtido = codigoComercialSurtido;
								if (orDETSur["COD_CABYS"].ToString() != null && orDETSur["COD_CABYS"].ToString().Trim().Length > 0)
								{
									Surtido.CodigoCABYSSurtido = orDETSur["COD_CABYS"].ToString().Trim();
								}
								Surtido.CantidadSurtido = decimal.Parse(orDETSur["CANTIDAD"].ToString());
								Surtido.UnidadMedidaSurtido = orDETSur["UNIDADMEDIDA"].ToString();
								Surtido.DetalleSurtido = orDETSur["DETALLE"].ToString();
								Surtido.PrecioUnitarioSurtido = Math.Round(decimal.Parse(orDETSur["PRECIOUNITARIO"].ToString()), 5);
								PrecioSurtido += Surtido.PrecioUnitarioSurtido * Surtido.CantidadSurtido;
								MontoTotalLinea += Math.Round(decimal.Parse(orDETSur["MONTOTOTALLINEA"].ToString()), 5);
								Surtido.MontoTotalSurtido = Math.Round(decimal.Parse(orDETSur["MONTOTOTAL"].ToString()), 5);
								MontoTotalSurtido += Surtido.MontoTotalSurtido;
								Surtido.SubTotalSurtido = Math.Round(decimal.Parse(orDETSur["SUBTOTAL"].ToString()), 5);
								SubTotalSurtido += Surtido.SubTotalSurtido;
								if (Math.Round(decimal.Parse(orDETSur["BASEIMPONIBLE"].ToString()), 5) > 0m)
								{
									Surtido.BaseImponibleSurtido = Math.Round(decimal.Parse(orDETSur["BASEIMPONIBLE"].ToString()), 5);
									imponibleSurtido += Surtido.BaseImponibleSurtido.Value;
								}
								if (Math.Round(decimal.Parse(orDETSur["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
								{
									Surtido.IVACobradoFabricaSurtido = Math.Round(decimal.Parse(orDETSur["IVACOBRADOFABRICA"].ToString()), 5);
								}
								DescuentoSurtido TDescuentoSurtido = null;
								if (!string.IsNullOrEmpty(orDETSur["MONTODESCUENTO"].ToString()) && Math.Round(decimal.Parse(orDETSur["MONTODESCUENTO"].ToString()), 5) > 0m)
								{
									TDescuentoSurtido = new DescuentoSurtido();
									TDescuentoSurtido.MontoDescuentoSurtido = Math.Round(decimal.Parse(orDETSur["MONTODESCUENTO"].ToString()), 5);
									MontoDescuento += TDescuentoSurtido.MontoDescuentoSurtido;
									TDescuentoSurtido.CodigoDescuentoSurtido = orDETSur["CODIGO_DESCUENTO"].ToString();
									Surtido.DescuentoSurtido = TDescuentoSurtido;
									TDescuentoSurtido = null;
								}
								try
								{
									string sqlQryIvaSur = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO, TARIFA, MONTO, \r\n                                       EXONERA_TIPODOC, EXONERA_NUMDOC, EXONERA_NOMINSTIT, \r\n                                       EXONERA_FECHAEMISION, EXONERA_MONTOIMP, EXONERA_PORCCOMPRA, \r\n                                       CODIGOTARIFA, FACTORIVA FROM VENDOCDETIMPFED WHERE Clave = '" + FE.Clave + "' AND LineaDetalle = " + orDETSur["LINEADETALLE"].ToString();
									OracleCommand oraCommIVASurt = oc.CreateCommand();
									oraCommIVASurt.CommandText = sqlQryIvaSur;
									OracleDataReader orivaSurt = oraCommIVASurt.ExecuteReader();
									ImpuestoSurtido LImpuesto = null;
									ImpuestoSurtido ImpuestoSurt = null;
									while (orivaSurt.Read())
									{
										ImpuestoSurt = new ImpuestoSurtido();
										ImpuestoSurt.CodigoImpuestoSurtido = orivaSurt["CODIGO"].ToString();
										ImpuestoSurt.CodigoTarifaIVASurtido = orivaSurt["CODIGOTARIFA"].ToString();
										if (!string.IsNullOrEmpty(orivaSurt["TARIFA"].ToString()))
										{
											ImpuestoSurt.TarifaSurtido = Math.Round(Convert.ToDouble(orivaSurt["TARIFA"]), 5);
										}
										ImpuestoSurt.MontoImpuestoSurtido = Math.Round(decimal.Parse(orivaSurt["MONTO"].ToString()), 5);
										MontoTotalImpuesto += ImpuestoSurt.MontoImpuestoSurtido;
										if (ImpuestoSurt != null)
										{
											LImpuesto = ImpuestoSurt;
										}
									}
									Surtido.ImpuestoSurtido = LImpuesto;
									orivaSurt.Close();
								}
								catch (Exception ex)
								{
									WriteMessageOnLog("ERROR orivaSurt: " + ex.Message);
								}
								if (lDetalleSurtido == null)
								{
									lDetalleSurtido = new List<LineaDetalleSurtido>();
								}
								lDetalleSurtido.Add(Surtido);
							}
							LineaDetalle.BaseImponible = imponibleSurtido;
							LineaDetalle.MontoTotal = MontoTotalSurtido - MontoDescuento;
							LineaDetalle.SubTotal = SubTotalSurtido;
							LineaDetalle.PrecioUnitario = PrecioSurtido - MontoDescuento;
							Impuesto LSImpuesto = null;
							LSImpuesto = new Impuesto();
							LSImpuesto.Codigo = "01";
							LSImpuesto.Monto = MontoTotalImpuesto;
							LineaDetalle.Impuesto = LSImpuesto;
							LineaDetalle.ImpuestoNeto = MontoTotalImpuesto;
							LineaDetalle.MontoTotalLinea = MontoTotalLinea;
							LineaDetalle.ImpuestoAsumidoEmisorFabrica = default(decimal);
							if (lDetalleSurtido != null)
							{
								LineaDetalle.DetalleSurtido = lDetalleSurtido;
							}
							CodigoComercial = null;
							CodigoComercial = new CodigoComercialType();
							CodigoComercial.Codigo = orFEDET["CODIGO_COD"].ToString();
							CodigoComercial.Tipo = "03";
							LineaDetalle.CodigoComercial = CodigoComercial;
						}
						else
						{
							CodigoComercial = null;
							CodigoComercial = new CodigoComercialType();
							CodigoComercial.Codigo = orFEDET["CODIGO_COD"].ToString();
							CodigoComercial.Tipo = orFEDET["CODIGO_TIPO"].ToString();
							LineaDetalle.CodigoComercial = CodigoComercial;
							LineaDetalle.MontoTotal = Math.Round(decimal.Parse(orFEDET["MONTOTOTAL"].ToString()), 5);
							LineaDetalle.SubTotal = Math.Round(decimal.Parse(orFEDET["SUBTOTAL"].ToString()), 5);
							if (Math.Round(decimal.Parse(orFEDET["BASEIMPONIBLE"].ToString()), 5) > 0m)
							{
								LineaDetalle.BaseImponible = Math.Round(decimal.Parse(orFEDET["BASEIMPONIBLE"].ToString()), 5);
							}
							if (Math.Round(decimal.Parse(orFEDET["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
							{
								LineaDetalle.IVACobradoFabrica = Math.Round(decimal.Parse(orFEDET["IVACOBRADOFABRICA"].ToString()), 5);
							}
							if (Math.Round(decimal.Parse(orFEDET["IVAASUMIDOEMISOR"].ToString()), 5) >= 0m)
							{
								LineaDetalle.ImpuestoAsumidoEmisorFabrica = Math.Round(decimal.Parse(orFEDET["IVAASUMIDOEMISOR"].ToString()), 5);
							}
							Descuento TDescuento = null;
							if (!string.IsNullOrEmpty(orFEDET["MONTODESCUENTO"].ToString()) && Math.Round(decimal.Parse(orFEDET["MONTODESCUENTO"].ToString()), 5) > 0m)
							{
								TDescuento = new Descuento();
								TDescuento.MontoDescuento = Math.Round(decimal.Parse(orFEDET["MONTODESCUENTO"].ToString()), 5);
								TDescuento.NaturalezaDescuento = orFEDET["NATURALEZADESCUENTO"].ToString();
								TDescuento.CodigoDescuento = orFEDET["CODIGO_DESCUENTO"].ToString();
								LineaDetalle.Descuento = TDescuento;
								TDescuento = null;
							}
						}
						if (string.IsNullOrEmpty(orFEDET["CODIGO_COMBO"].ToString()) || !string.IsNullOrEmpty(orFEDET["CODIGO_BONIF"].ToString()))
						{
							try
							{
								sqlQry = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO, TARIFA, MONTO, \r\n                                       EXONERA_TIPODOC, EXONERA_NUMDOC, EXONERA_NOMINSTIT, \r\n                                       EXONERA_FECHAEMISION, EXONERA_MONTOIMP, EXONERA_PORCCOMPRA, \r\n                                       CODIGOTARIFA, FACTORIVA,EXONERA_ARTICULO,EXONERA_INCISO FROM VENDOCDETIMPFED WHERE Clave = '" + FE.Clave + "' AND LineaDetalle = " + orFEDET["LINEADETALLE"].ToString();
								OracleCommand oraCommFEDETTAX = oc.CreateCommand();
								oraCommFEDETTAX.CommandText = sqlQry;
								OracleDataReader orFEDETTAX = oraCommFEDETTAX.ExecuteReader();
								decimal MontoTotalImpuesto2 = default(decimal);
								Impuesto LImpuesto2 = null;
								bool help2 = false;
								while (orFEDETTAX.Read())
								{
									Impuesto = new Impuesto();
									Impuesto.Codigo = orFEDETTAX["CODIGO"].ToString();
									Impuesto.CodigoTarifaIVA = orFEDETTAX["CODIGOTARIFA"].ToString();
									if (!string.IsNullOrEmpty(orFEDETTAX["TARIFA"].ToString()))
									{
										Impuesto.Tarifa = Math.Round(Convert.ToDouble(orFEDETTAX["TARIFA"]), 5);
									}
									Impuesto.Monto = Math.Round(decimal.Parse(orFEDETTAX["MONTO"].ToString()), 5);
									MontoTotalImpuesto2 += Impuesto.Monto;
									Exoneracion = null;
									help2 = false;
									if (!string.IsNullOrEmpty(orFEDETTAX["EXONERA_TIPODOC"].ToString()))
									{
										Exoneracion = new ExoneracionType();
										Exoneracion.TipoDocumentoEX1 = orFEDETTAX["EXONERA_TIPODOC"].ToString();
										Exoneracion.NumeroDocumento = orFEDETTAX["EXONERA_NUMDOC"].ToString();
										Exoneracion.NombreInstitucion = orFEDETTAX["EXONERA_NOMINSTIT"].ToString();
										Exoneracion.FechaEmisionEX = orFEDETTAX["EXONERA_FECHAEMISION"].ToString();
										if (!string.IsNullOrEmpty(orFEDETTAX["EXONERA_MONTOIMP"].ToString()))
										{
											Exoneracion.MontoExoneracion = Math.Round(decimal.Parse(orFEDETTAX["EXONERA_MONTOIMP"].ToString()), 5);
										}
										if (!string.IsNullOrEmpty(orFEDETTAX["EXONERA_PORCCOMPRA"].ToString()))
										{
											Exoneracion.TarifaExonerada = Convert.ToInt16(orFEDETTAX["EXONERA_PORCCOMPRA"]);
										}
										if (!string.IsNullOrEmpty(orFEDETTAX["EXONERA_ARTICULO"].ToString()))
										{
											Exoneracion.Articulo = orFEDETTAX["EXONERA_ARTICULO"].ToString();
										}
										if (!string.IsNullOrEmpty(orFEDETTAX["EXONERA_INCISO"].ToString()))
										{
											Exoneracion.Inciso = orFEDETTAX["EXONERA_INCISO"].ToString();
										}
										help2 = true;
										MontoTotalImpuesto2 -= Exoneracion.MontoExoneracion;
									}
									if (help2)
									{
										Impuesto.Exoneracion = Exoneracion;
									}
									if (Impuesto != null)
									{
										LImpuesto2 = Impuesto;
									}
								}
								LineaDetalle.Impuesto = LImpuesto2;
								LineaDetalle.ImpuestoNeto = MontoTotalImpuesto2;
								LineaDetalle.MontoTotalLinea = Math.Round(decimal.Parse(orFEDET["MONTOTOTALLINEA"].ToString()), 5);
								orFEDETTAX.Close();
							}
							catch (Exception ex2)
							{
								WriteMessageOnLog("ERROR orFEDETTAX: " + ex2.Message);
							}
						}
						LDetalle.Add(LineaDetalle);
						numLinea++;
					}
					FE.DetalleServicio = LDetalle;
					orFEDET.Close();
				}
				catch (Exception ex3)
				{
					WriteMessageOnLog("ERROR orFEDET: " + ex3.Message);
				}
				CodigoTipoMonedaType CodigoMoneda = new CodigoTipoMonedaType();
				CodigoMoneda.CodigoMoneda = orFE["CodigoMoneda"].ToString();
				CodigoMoneda.TipoCambio = Math.Round(decimal.Parse(orFE["TipoCambio"].ToString()), 5);
				ResumenFactura.CodigoTipoMoneda = CodigoMoneda;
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
				List<TotalImpuesto> LRMImpuestos = null;
				string dondeiva = "";
				try
				{
					string sqlQry2 = "SELECT  CODIGO, CODIGOTARIFA, sum(NVL(MONTO,0)-NVL(EXONERA_MONTOIMP,0)) monto FROM VENDOCDETIMPFED WHERE Clave = '" + FE.Clave + "' group by CODIGO, CODIGOTARIFA ORDER BY CODIGO, CODIGOTARIFA";
					OracleCommand oraCommFEREMIMP = oc.CreateCommand();
					oraCommFEREMIMP.CommandText = sqlQry2;
					OracleDataReader orFEREMIMP = oraCommFEREMIMP.ExecuteReader();
					LRMImpuestos = new List<TotalImpuesto>();
					TotalImpuesto ResImpues = null;
					while (orFEREMIMP.Read())
					{
						ResImpues = new TotalImpuesto();
						dondeiva = "CODIGO";
						ResImpues.Codigo = orFEREMIMP["CODIGO"].ToString();
						dondeiva = "CODIGOTARIFA";
						ResImpues.CodigoTarifaIVA = orFEREMIMP["CODIGOTARIFA"].ToString();
						dondeiva = "MONTO";
						ResImpues.TotalMontoImpuesto = Math.Round(decimal.Parse(orFEREMIMP["MONTO"].ToString()), 5);
						LRMImpuestos.Add(ResImpues);
					}
				}
				catch (Exception ex4)
				{
					WriteMessageOnLog("ERROR orFEREMIMP: " + dondeiva + "  " + ex4.Message);
				}
				ResumenFactura.TotalDesgloseImpuesto = new List<TotalImpuesto>();
				ResumenFactura.TotalDesgloseImpuesto = LRMImpuestos;
				if (!string.IsNullOrEmpty(orFE["TotalImpuesto"].ToString()))
				{
					ResumenFactura.TotalImpuesto = Math.Round(decimal.Parse(orFE["TotalImpuesto"].ToString()), 5);
				}
				List<MedioPagoType> MedioPagos = null;
				try
				{
					string sqlQry3 = "SELECT CLAVE, CONCEPTO, nvl(TOTAL_MEDIO_PAGO,0) TOTAL_MEDIO_PAGO FROM VENDOCMEDIOSPAGO WHERE Clave = '" + FE.Clave + "'";
					OracleCommand oraCommFEMEDPAGOS = oc.CreateCommand();
					oraCommFEMEDPAGOS.CommandText = sqlQry3;
					OracleDataReader orMEDPAGO = oraCommFEMEDPAGOS.ExecuteReader();
					while (orMEDPAGO.Read())
					{
						MedioPagoType nMedioPago = new MedioPagoType();
						nMedioPago.TipoMedioPago = orMEDPAGO["CONCEPTO"].ToString();
						nMedioPago.TotalMedioPago = Math.Round(Convert.ToDecimal(orFE["TotalComprobante"].ToString()), 5);
						if (MedioPagos == null)
						{
							MedioPagos = new List<MedioPagoType>();
						}
						if (nMedioPago.TotalMedioPago > 0m)
						{
							MedioPagos.Add(nMedioPago);
						}
					}
				}
				catch (Exception ex5)
				{
					WriteMessageOnLog("ERROR oraCommFEMEDPAGOS: " + ex5.Message);
				}
				if (MedioPagos != null)
				{
					ResumenFactura.MedioPago = new List<MedioPagoType>();
					ResumenFactura.MedioPago = MedioPagos;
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
				bool helpref = false;
				if (!string.IsNullOrEmpty(orFE["INFOREF_NUMERO"].ToString()))
				{
					InformacionReferencia.TipoDocIR = orFE["InfoRef_TipoDoc"].ToString();
					InformacionReferencia.Numero = orFE["InfoRef_Numero"].ToString();
					InformacionReferencia.FechaEmisionIR = orFE["InfoRef_FechaEmision"].ToString();
					InformacionReferencia.Codigo = orFE["InfoRef_Codigo"].ToString();
					InformacionReferencia.Razon = orFE["InfoRef_Razon"].ToString();
					helpref = true;
				}
				if (helpref)
				{
					FE.InformacionReferencia = InformacionReferencia;
				}
				try
				{
					string sqlQry4 = "SELECT * FROM vendocotrfed WHERE Clave = '" + FE.Clave + "' ORDER BY LINEADETALLE";
					OracleCommand oraCommFEDETOTR = oc.CreateCommand();
					oraCommFEDETOTR.CommandText = sqlQry4;
					OracleDataReader orFEDETOTRO = oraCommFEDETOTR.ExecuteReader();
					List<OtroTexto> LDetalleOt = new List<OtroTexto>();
					while (orFEDETOTRO.Read())
					{
						OtroTexto Otro = new OtroTexto();
						Otro.codigo = orFEDETOTRO["NOMBRECAMPO"].ToString();
						Otro.Value = orFEDETOTRO["valorcampo"].ToString();
						LDetalleOt.Add(Otro);
					}
					if (!string.IsNullOrEmpty(orFE["OBSERVACION"].ToString()))
					{
						OtroTexto OtroO = new OtroTexto();
						OtroO.Value = orFE["OBSERVACION"].ToString();
						LDetalleOt.Add(OtroO);
						OtroO = null;
					}
					if (LDetalleOt.Count > 0)
					{
						FE.Otros = LDetalleOt;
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
				short numLinea = 1;
				try
				{
					string sqlQry = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO_TIPO, CODIGO_COD, CANTIDAD, \r\n                                       UNIDADMEDIDA, UNIDADMEDIDACOMERCIAL, DETALLE, \r\n                                       PRECIOUNITARIO, MONTOTOTAL, MONTODESCUENTO, \r\n                                       NATURALEZADESCUENTO, SUBTOTAL, TOTALIMPUESTOS, \r\n                                       MONTOTOTALLINEA, SUGERIDO, MED_IMP, \r\n                                       PRECIO_IMP, nvl(BASEIMPONIBLE,0) BASEIMPONIBLE, PARTIDAARANCELARIA,\r\n                                       CLASIFICACION, COD_CABYS,CODIGO_DESCUENTO,NVL(IVACOBRADOFABRICA,0) IVACOBRADOFABRICA,NVL(IVAASUMIDOEMISOR,0) IVAASUMIDOEMISOR,\r\n                                       REG_MEDICAMENTO,FOR_FARMACEUTICA,CODIGO_COMBO,CODIGO_BONIF,LINEACOMBO FROM VENDOCDETFED \r\n                                       WHERE (CODIGO_COMBO IS NULL OR CODIGO_COD=CODIGO_COMBO OR CODIGO_BONIF IS NOT NULL) AND CLAVE = '" + TE.Clave + "' ORDER BY LINEADETALLE";
					OracleCommand oraCommTEDET = oc.CreateCommand();
					oraCommTEDET.CommandText = sqlQry;
					OracleDataReader orTEDET = oraCommTEDET.ExecuteReader();
					List<LineaDetalle> LDetalle = new List<LineaDetalle>();
					while (orTEDET.Read())
					{
						List<LineaDetalleSurtido> lDetalleSurtido = null;
						LineaDetalle = new LineaDetalle();
						LineaDetalle.NumeroLinea = numLinea;
						if (orTEDET["COD_CABYS"].ToString() != null && orTEDET["COD_CABYS"].ToString().Trim().Length > 0)
						{
							LineaDetalle.CodigoCABYS = orTEDET["COD_CABYS"].ToString().Trim();
						}
						if (orTEDET["REG_MEDICAMENTO"].ToString() != null && orTEDET["REG_MEDICAMENTO"].ToString().Trim().Length > 0)
						{
							LineaDetalle.RegistroMedicamento = orTEDET["REG_MEDICAMENTO"].ToString().Trim();
						}
						if (orTEDET["FOR_FARMACEUTICA"].ToString() != null && orTEDET["FOR_FARMACEUTICA"].ToString().Trim().Length > 0)
						{
							LineaDetalle.FormaFarmaceutica = orTEDET["FOR_FARMACEUTICA"].ToString().Trim();
						}
						LineaDetalle.Cantidad = decimal.Parse(orTEDET["CANTIDAD"].ToString());
						LineaDetalle.UnidadMedida = orTEDET["UNIDADMEDIDA"].ToString();
						LineaDetalle.Detalle = orTEDET["DETALLE"].ToString();
						LineaDetalle.PrecioUnitario = Math.Round(decimal.Parse(orTEDET["PRECIOUNITARIO"].ToString()), 5);
						if (!string.IsNullOrEmpty(orTEDET["CODIGO_COMBO"].ToString()) && string.IsNullOrEmpty(orTEDET["CODIGO_BONIF"].ToString()))
						{
							string sqlQrySur = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO_TIPO, CODIGO_COD, CANTIDAD, \r\n                                       UNIDADMEDIDA, UNIDADMEDIDACOMERCIAL, DETALLE, \r\n                                       PRECIOUNITARIO, MONTOTOTAL, MONTODESCUENTO, \r\n                                       NATURALEZADESCUENTO, SUBTOTAL, TOTALIMPUESTOS, \r\n                                       MONTOTOTALLINEA, SUGERIDO, MED_IMP, \r\n                                       PRECIO_IMP, NVL(BASEIMPONIBLE,0) BASEIMPONIBLE, PARTIDAARANCELARIA,\r\n                                       CLASIFICACION, COD_CABYS,CODIGO_DESCUENTO,NVL(IVACOBRADOFABRICA,0) IVACOBRADOFABRICA,NVL(IVAASUMIDOEMISOR,0) IVAASUMIDOEMISOR,\r\n                                       REG_MEDICAMENTO,FOR_FARMACEUTICA,CODIGO_COMBO,CODIGO_BONIF,LINEACOMBO FROM VENDOCDETFED \r\n                                       WHERE CODIGO_COD<>CODIGO_COMBO AND (CODIGO_COMBO ='" + orTEDET["CODIGO_COMBO"].ToString() + "' and CODIGO_BONIF IS  NULL) AND CLAVE = '" + TE.Clave + "' ORDER BY LINEADETALLE";
							LineaDetalle.Cantidad = 1m;
							OracleCommand oraCommDETSur = oc.CreateCommand();
							oraCommDETSur.CommandText = sqlQrySur;
							OracleDataReader orDETSur = oraCommDETSur.ExecuteReader();
							CodigoComercialSurtido codigoComercialSurtido = null;
							decimal imponibleSurtido = default(decimal);
							decimal MontoTotalSurtido = default(decimal);
							decimal SubTotalSurtido = default(decimal);
							decimal MontoTotalImpuesto = default(decimal);
							decimal MontoTotalLinea = default(decimal);
							decimal PrecioSurtido = default(decimal);
							decimal MontoDescuento = default(decimal);
							while (orDETSur.Read())
							{
								LineaDetalleSurtido Surtido = new LineaDetalleSurtido();
								codigoComercialSurtido = null;
								codigoComercialSurtido = new CodigoComercialSurtido();
								codigoComercialSurtido.CodigoSurtido = orDETSur["CODIGO_COD"].ToString();
								codigoComercialSurtido.TipoSurtido = orDETSur["CODIGO_TIPO"].ToString();
								Surtido.CodigoComercialSurtido = codigoComercialSurtido;
								if (orDETSur["COD_CABYS"].ToString() != null && orDETSur["COD_CABYS"].ToString().Trim().Length > 0)
								{
									Surtido.CodigoCABYSSurtido = orDETSur["COD_CABYS"].ToString().Trim();
								}
								Surtido.CantidadSurtido = decimal.Parse(orDETSur["CANTIDAD"].ToString());
								Surtido.UnidadMedidaSurtido = orDETSur["UNIDADMEDIDA"].ToString();
								Surtido.DetalleSurtido = orDETSur["DETALLE"].ToString();
								Surtido.PrecioUnitarioSurtido = Math.Round(decimal.Parse(orDETSur["PRECIOUNITARIO"].ToString()), 5);
								PrecioSurtido += Surtido.PrecioUnitarioSurtido * Surtido.CantidadSurtido;
								MontoTotalLinea += Math.Round(decimal.Parse(orDETSur["MONTOTOTALLINEA"].ToString()), 5);
								Surtido.MontoTotalSurtido = Math.Round(decimal.Parse(orDETSur["MONTOTOTAL"].ToString()), 5);
								MontoTotalSurtido += Surtido.MontoTotalSurtido;
								Surtido.SubTotalSurtido = Math.Round(decimal.Parse(orDETSur["SUBTOTAL"].ToString()), 5);
								SubTotalSurtido += Surtido.SubTotalSurtido;
								if (Math.Round(decimal.Parse(orDETSur["BASEIMPONIBLE"].ToString()), 5) > 0m)
								{
									Surtido.BaseImponibleSurtido = Math.Round(decimal.Parse(orDETSur["BASEIMPONIBLE"].ToString()), 5);
									imponibleSurtido += Surtido.BaseImponibleSurtido.Value;
								}
								if (Math.Round(decimal.Parse(orDETSur["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
								{
									Surtido.IVACobradoFabricaSurtido = Math.Round(decimal.Parse(orDETSur["IVACOBRADOFABRICA"].ToString()), 5);
								}
								DescuentoSurtido TDescuentoSurtido = null;
								if (!string.IsNullOrEmpty(orDETSur["MONTODESCUENTO"].ToString()) && Math.Round(decimal.Parse(orDETSur["MONTODESCUENTO"].ToString()), 5) > 0m)
								{
									TDescuentoSurtido = new DescuentoSurtido();
									TDescuentoSurtido.MontoDescuentoSurtido = Math.Round(decimal.Parse(orDETSur["MONTODESCUENTO"].ToString()), 5);
									MontoDescuento += TDescuentoSurtido.MontoDescuentoSurtido;
									TDescuentoSurtido.CodigoDescuentoSurtido = orDETSur["CODIGO_DESCUENTO"].ToString();
									Surtido.DescuentoSurtido = TDescuentoSurtido;
									TDescuentoSurtido = null;
								}
								try
								{
									string sqlQryIvaSur = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO, TARIFA, MONTO, \r\n                                       EXONERA_TIPODOC, EXONERA_NUMDOC, EXONERA_NOMINSTIT, \r\n                                       EXONERA_FECHAEMISION, EXONERA_MONTOIMP, EXONERA_PORCCOMPRA, \r\n                                       CODIGOTARIFA, FACTORIVA FROM VENDOCDETIMPFED WHERE Clave = '" + TE.Clave + "' AND LineaDetalle = " + orDETSur["LINEADETALLE"].ToString();
									OracleCommand oraCommIVASurt = oc.CreateCommand();
									oraCommIVASurt.CommandText = sqlQryIvaSur;
									OracleDataReader orivaSurt = oraCommIVASurt.ExecuteReader();
									ImpuestoSurtido LImpuesto = null;
									ImpuestoSurtido ImpuestoSurt = null;
									while (orivaSurt.Read())
									{
										ImpuestoSurt = new ImpuestoSurtido();
										ImpuestoSurt.CodigoImpuestoSurtido = orivaSurt["CODIGO"].ToString();
										ImpuestoSurt.CodigoTarifaIVASurtido = orivaSurt["CODIGOTARIFA"].ToString();
										if (!string.IsNullOrEmpty(orivaSurt["TARIFA"].ToString()))
										{
											ImpuestoSurt.TarifaSurtido = Math.Round(Convert.ToDouble(orivaSurt["TARIFA"]), 5);
										}
										ImpuestoSurt.MontoImpuestoSurtido = Math.Round(decimal.Parse(orivaSurt["MONTO"].ToString()), 5);
										MontoTotalImpuesto += ImpuestoSurt.MontoImpuestoSurtido;
										if (ImpuestoSurt != null)
										{
											LImpuesto = ImpuestoSurt;
										}
									}
									Surtido.ImpuestoSurtido = LImpuesto;
									orivaSurt.Close();
								}
								catch (Exception ex)
								{
									WriteMessageOnLog("ERROR orivaSurt: " + ex.Message);
								}
								if (lDetalleSurtido == null)
								{
									lDetalleSurtido = new List<LineaDetalleSurtido>();
								}
								lDetalleSurtido.Add(Surtido);
							}
							LineaDetalle.BaseImponible = imponibleSurtido;
							LineaDetalle.MontoTotal = MontoTotalSurtido - MontoDescuento;
							LineaDetalle.SubTotal = SubTotalSurtido;
							LineaDetalle.PrecioUnitario = PrecioSurtido - MontoDescuento;
							LineaDetalle.ImpuestoAsumidoEmisorFabrica = default(decimal);
							Impuesto LSImpuesto = null;
							LSImpuesto = new Impuesto();
							LSImpuesto.Codigo = "01";
							LSImpuesto.Monto = MontoTotalImpuesto;
							LineaDetalle.Impuesto = LSImpuesto;
							LineaDetalle.ImpuestoNeto = MontoTotalImpuesto;
							LineaDetalle.MontoTotalLinea = MontoTotalLinea;
							if (lDetalleSurtido != null)
							{
								LineaDetalle.DetalleSurtido = lDetalleSurtido;
							}
							CodigoComercial = null;
							CodigoComercial = new CodigoComercialType();
							CodigoComercial.Codigo = orTEDET["CODIGO_COD"].ToString();
							CodigoComercial.Tipo = "03";
							LineaDetalle.CodigoComercial = CodigoComercial;
						}
						else
						{
							CodigoComercial = null;
							CodigoComercial = new CodigoComercialType();
							CodigoComercial.Codigo = orTEDET["CODIGO_COD"].ToString();
							CodigoComercial.Tipo = orTEDET["CODIGO_TIPO"].ToString();
							LineaDetalle.CodigoComercial = CodigoComercial;
							LineaDetalle.MontoTotal = Math.Round(decimal.Parse(orTEDET["MONTOTOTAL"].ToString()), 5);
							LineaDetalle.SubTotal = Math.Round(decimal.Parse(orTEDET["SUBTOTAL"].ToString()), 5);
							if (Math.Round(decimal.Parse(orTEDET["BASEIMPONIBLE"].ToString()), 5) > 0m)
							{
								LineaDetalle.BaseImponible = Math.Round(decimal.Parse(orTEDET["BASEIMPONIBLE"].ToString()), 5);
							}
							if (Math.Round(decimal.Parse(orTEDET["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
							{
								LineaDetalle.IVACobradoFabrica = Math.Round(decimal.Parse(orTEDET["IVACOBRADOFABRICA"].ToString()), 5);
							}
							if (Math.Round(decimal.Parse(orTEDET["IVAASUMIDOEMISOR"].ToString()), 5) >= 0m)
							{
								LineaDetalle.ImpuestoAsumidoEmisorFabrica = Math.Round(decimal.Parse(orTEDET["IVAASUMIDOEMISOR"].ToString()), 5);
							}
							Descuento TDescuento = null;
							if (!string.IsNullOrEmpty(orTEDET["MONTODESCUENTO"].ToString()) && Math.Round(decimal.Parse(orTEDET["MONTODESCUENTO"].ToString()), 5) > 0m)
							{
								TDescuento = new Descuento();
								TDescuento.MontoDescuento = Math.Round(decimal.Parse(orTEDET["MONTODESCUENTO"].ToString()), 5);
								TDescuento.NaturalezaDescuento = orTEDET["NATURALEZADESCUENTO"].ToString();
								TDescuento.CodigoDescuento = orTEDET["CODIGO_DESCUENTO"].ToString();
								LineaDetalle.Descuento = TDescuento;
								TDescuento = null;
							}
						}
						if (string.IsNullOrEmpty(orTEDET["CODIGO_COMBO"].ToString()) || !string.IsNullOrEmpty(orTEDET["CODIGO_BONIF"].ToString()))
						{
							try
							{
								sqlQry = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO, TARIFA, MONTO, \r\n                                       EXONERA_TIPODOC, EXONERA_NUMDOC, EXONERA_NOMINSTIT, \r\n                                       EXONERA_FECHAEMISION, EXONERA_MONTOIMP, EXONERA_PORCCOMPRA, \r\n                                       CODIGOTARIFA, FACTORIVA,EXONERA_ARTICULO,EXONERA_INCISO FROM VENDOCDETIMPFED WHERE Clave = '" + TE.Clave + "' AND LineaDetalle = " + orTEDET["LINEADETALLE"].ToString();
								OracleCommand oraCommFEDETTAX = oc.CreateCommand();
								oraCommFEDETTAX.CommandText = sqlQry;
								OracleDataReader orFEDETTAX = oraCommFEDETTAX.ExecuteReader();
								decimal MontoTotalImpuesto2 = default(decimal);
								Impuesto LImpuesto2 = null;
								bool help2 = false;
								while (orFEDETTAX.Read())
								{
									Impuesto = new Impuesto();
									Impuesto.Codigo = orFEDETTAX["CODIGO"].ToString();
									Impuesto.CodigoTarifaIVA = orFEDETTAX["CODIGOTARIFA"].ToString();
									if (!string.IsNullOrEmpty(orFEDETTAX["TARIFA"].ToString()))
									{
										Impuesto.Tarifa = Math.Round(Convert.ToDouble(orFEDETTAX["TARIFA"]), 5);
									}
									Impuesto.Monto = Math.Round(decimal.Parse(orFEDETTAX["MONTO"].ToString()), 5);
									MontoTotalImpuesto2 += Impuesto.Monto;
									Exoneracion = null;
									help2 = false;
									if (!string.IsNullOrEmpty(orFEDETTAX["EXONERA_TIPODOC"].ToString()))
									{
										Exoneracion = new ExoneracionType();
										Exoneracion.TipoDocumentoEX1 = orFEDETTAX["EXONERA_TIPODOC"].ToString();
										Exoneracion.NumeroDocumento = orFEDETTAX["EXONERA_NUMDOC"].ToString();
										Exoneracion.NombreInstitucion = orFEDETTAX["EXONERA_NOMINSTIT"].ToString();
										Exoneracion.FechaEmisionEX = orFEDETTAX["EXONERA_FECHAEMISION"].ToString();
										if (!string.IsNullOrEmpty(orFEDETTAX["EXONERA_MONTOIMP"].ToString()))
										{
											Exoneracion.MontoExoneracion = Math.Round(decimal.Parse(orFEDETTAX["EXONERA_MONTOIMP"].ToString()), 5);
										}
										if (!string.IsNullOrEmpty(orFEDETTAX["EXONERA_PORCCOMPRA"].ToString()))
										{
											Exoneracion.TarifaExonerada = Convert.ToInt16(orFEDETTAX["EXONERA_PORCCOMPRA"]);
										}
										if (!string.IsNullOrEmpty(orFEDETTAX["EXONERA_ARTICULO"].ToString()))
										{
											Exoneracion.Articulo = orFEDETTAX["EXONERA_ARTICULO"].ToString();
										}
										if (!string.IsNullOrEmpty(orFEDETTAX["EXONERA_INCISO"].ToString()))
										{
											Exoneracion.Inciso = orFEDETTAX["EXONERA_INCISO"].ToString();
										}
										help2 = true;
										MontoTotalImpuesto2 -= Exoneracion.MontoExoneracion;
									}
									if (help2)
									{
										Impuesto.Exoneracion = Exoneracion;
									}
									if (Impuesto != null)
									{
										LImpuesto2 = Impuesto;
									}
								}
								LineaDetalle.Impuesto = LImpuesto2;
								LineaDetalle.ImpuestoNeto = MontoTotalImpuesto2;
								LineaDetalle.MontoTotalLinea = Math.Round(decimal.Parse(orTEDET["MONTOTOTALLINEA"].ToString()), 5);
								orFEDETTAX.Close();
							}
							catch (Exception ex2)
							{
								WriteMessageOnLog("ERROR orTEDETTAX: " + ex2.Message);
							}
						}
						LDetalle.Add(LineaDetalle);
						numLinea++;
					}
					TE.DetalleServicio = LDetalle;
					orTEDET.Close();
				}
				catch (Exception ex3)
				{
					WriteMessageOnLog("ERROR orTEDET: " + ex3.Message);
				}
				CodigoTipoMonedaType CodigoMoneda = new CodigoTipoMonedaType();
				CodigoMoneda.CodigoMoneda = orTE["CodigoMoneda"].ToString();
				CodigoMoneda.TipoCambio = Math.Round(decimal.Parse(orTE["TipoCambio"].ToString()), 5);
				ResumenFactura.CodigoTipoMoneda = CodigoMoneda;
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
				List<TotalImpuesto> LRMImpuestos = null;
				try
				{
					string sqlQry2 = "SELECT  CODIGO, CODIGOTARIFA, sum(NVL(MONTO,0)-NVL(EXONERA_MONTOIMP,0)) monto FROM VENDOCDETIMPFED WHERE Clave = '" + TE.Clave + "' group by CODIGO, CODIGOTARIFA ORDER BY CODIGO, CODIGOTARIFA";
					OracleCommand oraCommFEREMIMP = oc.CreateCommand();
					oraCommFEREMIMP.CommandText = sqlQry2;
					OracleDataReader orFEREMIMP = oraCommFEREMIMP.ExecuteReader();
					LRMImpuestos = new List<TotalImpuesto>();
					TotalImpuesto ResImpues = null;
					while (orFEREMIMP.Read())
					{
						ResImpues = new TotalImpuesto();
						ResImpues.Codigo = orFEREMIMP["CODIGO"].ToString();
						ResImpues.CodigoTarifaIVA = orFEREMIMP["CODIGOTARIFA"].ToString();
						ResImpues.TotalMontoImpuesto = Math.Round(decimal.Parse(orFEREMIMP["MONTO"].ToString()), 5);
						LRMImpuestos.Add(ResImpues);
					}
				}
				catch (Exception ex4)
				{
					WriteMessageOnLog("ERROR orFEREMIMP: " + ex4.Message);
				}
				ResumenFactura.TotalDesgloseImpuesto = new List<TotalImpuesto>();
				ResumenFactura.TotalDesgloseImpuesto = LRMImpuestos;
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
				List<MedioPagoType> MedioPagos = null;
				try
				{
					string sqlQry3 = "SELECT CLAVE, CONCEPTO, nvl(TOTAL_MEDIO_PAGO,0) TOTAL_MEDIO_PAGO FROM VENDOCMEDIOSPAGO WHERE Clave = '" + TE.Clave + "'";
					OracleCommand oraCommTEMEDPAGOS = oc.CreateCommand();
					oraCommTEMEDPAGOS.CommandText = sqlQry3;
					OracleDataReader orMEDPAGO = oraCommTEMEDPAGOS.ExecuteReader();
					while (orMEDPAGO.Read())
					{
						MedioPagoType nMedioPago = new MedioPagoType();
						nMedioPago.TipoMedioPago = orMEDPAGO["CONCEPTO"].ToString();
						nMedioPago.TotalMedioPago = Math.Round(Convert.ToDecimal(orTE["TotalComprobante"].ToString()), 5);
						if (MedioPagos == null)
						{
							MedioPagos = new List<MedioPagoType>();
						}
						if (nMedioPago.TotalMedioPago > 0m)
						{
							MedioPagos.Add(nMedioPago);
						}
					}
				}
				catch (Exception ex5)
				{
					WriteMessageOnLog("ERROR oraCommTEMEDPAGOS: " + ex5.Message);
				}
				if (MedioPagos != null)
				{
					ResumenFactura.MedioPago = new List<MedioPagoType>();
					ResumenFactura.MedioPago = MedioPagos;
				}
				TE.ResumenFactura = ResumenFactura;
				bool helpRef = false;
				if (!string.IsNullOrEmpty(orTE["INFOREF_NUMERO"].ToString()))
				{
					InformacionReferencia.TipoDocIR = orTE["InfoRef_TipoDoc"].ToString();
					InformacionReferencia.Numero = orTE["InfoRef_Numero"].ToString();
					InformacionReferencia.FechaEmisionIR = orTE["InfoRef_FechaEmision"].ToString();
					InformacionReferencia.Codigo = orTE["InfoRef_Codigo"].ToString();
					InformacionReferencia.Razon = orTE["InfoRef_Razon"].ToString();
					helpRef = true;
				}
				if (helpRef)
				{
					TE.InformacionReferencia = InformacionReferencia;
				}
				try
				{
					string sqlQry4 = "SELECT * FROM vendocotrfed WHERE Clave = '" + TE.Clave + "' ORDER BY LINEADETALLE";
					OracleCommand oraCommFEDETOTR = oc.CreateCommand();
					oraCommFEDETOTR.CommandText = sqlQry4;
					OracleDataReader orFEDETOTRO = oraCommFEDETOTR.ExecuteReader();
					List<OtroTexto> LDetalleOt = new List<OtroTexto>();
					while (orFEDETOTRO.Read())
					{
						OtroTexto Otro = new OtroTexto();
						Otro.codigo = orFEDETOTRO["NOMBRECAMPO"].ToString();
						Otro.Value = orFEDETOTRO["valorcampo"].ToString();
						LDetalleOt.Add(Otro);
					}
					if (!string.IsNullOrEmpty(orTE["OBSERVACION"].ToString()))
					{
						OtroTexto OtroO = new OtroTexto();
						OtroO.Value = orTE["OBSERVACION"].ToString();
						LDetalleOt.Add(OtroO);
						OtroO = null;
					}
					TE.Otros = LDetalleOt;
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
					string sqlQry = "SELECT * FROM VENDOCDETFED WHERE Clave = '" + NC.Clave + "'";
					OracleCommand oraCommNCDET = oc.CreateCommand();
					oraCommNCDET.CommandText = sqlQry;
					OracleDataReader orNCDET = oraCommNCDET.ExecuteReader();
					List<LineaDetalle> LDetalle = new List<LineaDetalle>();
					while (orNCDET.Read())
					{
						LineaDetalle = new LineaDetalle();
						LineaDetalle.NumeroLinea = Convert.ToInt64(orNCDET["LineaDetalle"]);
						CodigoComercial = null;
						CodigoComercial = new CodigoComercialType();
						CodigoComercial.Tipo = orNCDET["Codigo_Tipo"].ToString();
						CodigoComercial.Codigo = orNCDET["Codigo_Cod"].ToString();
						LineaDetalle.CodigoComercial = CodigoComercial;
						if (orNCDET["COD_CABYS"].ToString() != null && orNCDET["COD_CABYS"].ToString().Trim().Length > 0)
						{
							LineaDetalle.CodigoCABYS = orNCDET["COD_CABYS"].ToString().Trim();
						}
						if (orNCDET["REG_MEDICAMENTO"].ToString() != null && orNCDET["REG_MEDICAMENTO"].ToString().Trim().Length > 0)
						{
							LineaDetalle.RegistroMedicamento = orNCDET["REG_MEDICAMENTO"].ToString().Trim();
						}
						if (orNCDET["FOR_FARMACEUTICA"].ToString() != null && orNCDET["FOR_FARMACEUTICA"].ToString().Trim().Length > 0)
						{
							LineaDetalle.FormaFarmaceutica = orNCDET["FOR_FARMACEUTICA"].ToString().Trim();
						}
						LineaDetalle.Cantidad = decimal.Parse(orNCDET["Cantidad"].ToString());
						LineaDetalle.UnidadMedida = orNCDET["UnidadMedida"].ToString();
						if (!string.IsNullOrEmpty(orNCDET["UNIDADMEDIDACOMERCIAL"].ToString()))
						{
							LineaDetalle.UnidadMedidaComercial = orNCDET["UNIDADMEDIDACOMERCIAL"].ToString();
						}
						LineaDetalle.Detalle = orNCDET["Detalle"].ToString();
						LineaDetalle.PrecioUnitario = Math.Round(decimal.Parse(orNCDET["PrecioUnitario"].ToString()), 5);
						LineaDetalle.MontoTotal = Math.Round(decimal.Parse(orNCDET["MontoTotal"].ToString()), 5);
						Descuento TDescuento = null;
						if (!string.IsNullOrEmpty(orNCDET["MontoDescuento"].ToString()) && Math.Round(decimal.Parse(orNCDET["MontoDescuento"].ToString()), 5) > 0m)
						{
							TDescuento = new Descuento();
							TDescuento.MontoDescuento = Math.Round(decimal.Parse(orNCDET["MontoDescuento"].ToString()), 5);
							TDescuento.NaturalezaDescuento = orNCDET["NaturalezaDescuento"].ToString();
							TDescuento.CodigoDescuento = orNCDET["CODIGO_DESCUENTO"].ToString();
							LineaDetalle.Descuento = TDescuento;
							TDescuento = null;
						}
						LineaDetalle.BaseImponible = Math.Round(decimal.Parse(orNCDET["SUBTOTAL"].ToString()), 5);
						LineaDetalle.SubTotal = Math.Round(decimal.Parse(orNCDET["SubTotal"].ToString()), 5);
						LineaDetalle.MontoTotalLinea = Math.Round(decimal.Parse(orNCDET["MontoTotalLinea"].ToString()), 5);
						if (Math.Round(decimal.Parse(orNCDET["BaseImponible"].ToString()), 5) > 0m)
						{
							LineaDetalle.BaseImponible = Math.Round(decimal.Parse(orNCDET["BaseImponible"].ToString()), 5);
						}
						LineaDetalle.ImpuestoAsumidoEmisorFabrica = Math.Round(decimal.Parse(orNCDET["IVAASUMIDOEMISOR"].ToString()), 5);
						if (Math.Round(decimal.Parse(orNCDET["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
						{
							LineaDetalle.IVACobradoFabrica = Math.Round(decimal.Parse(orNCDET["IVACOBRADOFABRICA"].ToString()), 5);
						}
						try
						{
							sqlQry = "SELECT * FROM VENDOCDETIMPFED WHERE Clave = '" + NC.Clave + "' AND LineaDetalle = " + LineaDetalle.NumeroLinea;
							OracleCommand oraCommFEDETTAX = oc.CreateCommand();
							oraCommFEDETTAX.CommandText = sqlQry;
							OracleDataReader orNCDETTAX = oraCommFEDETTAX.ExecuteReader();
							decimal MontoTotalImpuesto = default(decimal);
							Impuesto LImpuesto = null;
							bool help = false;
							while (orNCDETTAX.Read())
							{
								Impuesto = new Impuesto();
								Impuesto.Codigo = orNCDETTAX["Codigo"].ToString();
								Impuesto.CodigoTarifaIVA = orNCDETTAX["CodigoTarifa"].ToString();
								if (!string.IsNullOrEmpty(orNCDETTAX["Tarifa"].ToString()))
								{
									Impuesto.Tarifa = Math.Round(Convert.ToDouble(orNCDETTAX["Tarifa"]), 5);
								}
								Impuesto.Monto = Math.Round(decimal.Parse(orNCDETTAX["Monto"].ToString()), 5);
								MontoTotalImpuesto += Impuesto.Monto;
								Exoneracion = null;
								help = false;
								if (!string.IsNullOrEmpty(orNCDETTAX["Exonera_TipoDoc"].ToString()))
								{
									Exoneracion = new ExoneracionType();
									Exoneracion.TipoDocumentoEX1 = orNCDETTAX["Exonera_TipoDoc"].ToString();
									Exoneracion.NumeroDocumento = orNCDETTAX["Exonera_NumDoc"].ToString();
									Exoneracion.NombreInstitucion = orNCDETTAX["Exonera_NomInstit"].ToString();
									Exoneracion.FechaEmisionEX = orNCDETTAX["Exonera_FechaEmision"].ToString();
									if (!string.IsNullOrEmpty(orNCDETTAX["Exonera_MontoImp"].ToString()))
									{
										Exoneracion.MontoExoneracion = Math.Round(decimal.Parse(orNCDETTAX["Exonera_MontoImp"].ToString()), 5);
									}
									if (!string.IsNullOrEmpty(orNCDETTAX["Exonera_PorcCompra"].ToString()))
									{
										Exoneracion.TarifaExonerada = Convert.ToInt16(orNCDETTAX["Exonera_PorcCompra"]);
									}
									MontoTotalImpuesto -= Exoneracion.MontoExoneracion;
									help = true;
								}
								if (help)
								{
									Impuesto.Exoneracion = Exoneracion;
								}
								if (Impuesto != null)
								{
									LImpuesto = Impuesto;
								}
							}
							LineaDetalle.Impuesto = LImpuesto;
							LineaDetalle.ImpuestoNeto = MontoTotalImpuesto;
							orNCDETTAX.Close();
						}
						catch (Exception ex)
						{
							WriteMessageOnLog("ERROR orNCDETTAX: " + ex.Message);
						}
						LDetalle.Add(LineaDetalle);
					}
					NC.DetalleServicio = LDetalle;
					orNCDET.Close();
				}
				catch (Exception ex2)
				{
					WriteMessageOnLog("ERROR orNCDET: " + ex2.Message);
				}
				CodigoTipoMonedaType CodigoMoneda = new CodigoTipoMonedaType();
				CodigoMoneda.CodigoMoneda = orNC["CodigoMoneda"].ToString();
				CodigoMoneda.TipoCambio = Math.Round(decimal.Parse(orNC["TipoCambio"].ToString()), 5);
				ResumenFactura.CodigoTipoMoneda = CodigoMoneda;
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
				List<TotalImpuesto> LRMImpuestos = null;
				try
				{
					string sqlQry2 = "SELECT  CODIGO, CODIGOTARIFA,sum(MONTO-EXONERA_MONTOIMP)monto FROM VENDOCDETIMPFED WHERE Clave = '" + NC.Clave + "' group by CODIGO, CODIGOTARIFA ORDER BY CODIGO, CODIGOTARIFA";
					OracleCommand oraCommFEREMIMP = oc.CreateCommand();
					oraCommFEREMIMP.CommandText = sqlQry2;
					OracleDataReader orFEREMIMP = oraCommFEREMIMP.ExecuteReader();
					LRMImpuestos = new List<TotalImpuesto>();
					TotalImpuesto ResImpues = null;
					while (orFEREMIMP.Read())
					{
						ResImpues = new TotalImpuesto();
						ResImpues.Codigo = orFEREMIMP["CODIGO"].ToString();
						ResImpues.CodigoTarifaIVA = orFEREMIMP["CODIGOTARIFA"].ToString();
						ResImpues.TotalMontoImpuesto = Math.Round(decimal.Parse(orFEREMIMP["MONTO"].ToString()), 5);
						LRMImpuestos.Add(ResImpues);
					}
				}
				catch (Exception ex3)
				{
					WriteMessageOnLog("ERROR orFEREMIMP: " + ex3.Message);
				}
				ResumenFactura.TotalDesgloseImpuesto = new List<TotalImpuesto>();
				ResumenFactura.TotalDesgloseImpuesto = LRMImpuestos;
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
				List<MedioPagoType> MedioPagos = null;
				try
				{
					string sqlQry3 = "SELECT CLAVE, CONCEPTO, nvl(TOTAL_MEDIO_PAGO,0) TOTAL_MEDIO_PAGO FROM VENDOCMEDIOSPAGO WHERE Clave = '" + NC.Clave + "'";
					OracleCommand oraCommFEMEDPAGOS = oc.CreateCommand();
					oraCommFEMEDPAGOS.CommandText = sqlQry3;
					OracleDataReader orMEDPAGO = oraCommFEMEDPAGOS.ExecuteReader();
					while (orMEDPAGO.Read())
					{
						MedioPagoType nMedioPago = new MedioPagoType();
						nMedioPago.TipoMedioPago = orMEDPAGO["CONCEPTO"].ToString();
						nMedioPago.TotalMedioPago = Math.Round(decimal.Parse(orMEDPAGO["TOTAL_MEDIO_PAGO"].ToString()), 5);
						if (MedioPagos == null)
						{
							MedioPagos = new List<MedioPagoType>();
						}
						if (nMedioPago.TotalMedioPago > 0m)
						{
							MedioPagos.Add(nMedioPago);
						}
					}
				}
				catch (Exception ex4)
				{
					WriteMessageOnLog("ERROR oraCommFEMEDPAGOS: " + ex4.Message);
				}
				if (MedioPagos != null)
				{
					ResumenFactura.MedioPago = new List<MedioPagoType>();
					ResumenFactura.MedioPago = MedioPagos;
				}
				NC.ResumenFactura = ResumenFactura;
				bool helpref = false;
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
					helpref = true;
				}
				if (helpref)
				{
					NC.InformacionReferencia = InformacionReferencia;
				}
				List<OtroTexto> LDetalleOt = new List<OtroTexto>();
				OtroTexto Otro = new OtroTexto();
				Otro.Value = orNC["OBSERVACION"].ToString();
				LDetalleOt.Add(Otro);
				NC.Otros = LDetalleOt;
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
					string sqlQry = "SELECT * FROM VENDOCDETFED WHERE Clave = '" + ND.Clave + "'";
					OracleCommand oraCommFEDET = oc.CreateCommand();
					oraCommFEDET.CommandText = sqlQry;
					OracleDataReader orNDDET = oraCommFEDET.ExecuteReader();
					List<LineaDetalle> LDetalle = new List<LineaDetalle>();
					while (orNDDET.Read())
					{
						LineaDetalle = new LineaDetalle();
						LineaDetalle.NumeroLinea = Convert.ToInt64(orNDDET["LineaDetalle"]);
						CodigoComercial = null;
						CodigoComercial = new CodigoComercialType();
						CodigoComercial.Tipo = orNDDET["Codigo_Tipo"].ToString();
						CodigoComercial.Codigo = orNDDET["Codigo_Cod"].ToString();
						LineaDetalle.CodigoComercial = CodigoComercial;
						if (orNDDET["COD_CABYS"].ToString() != null && orNDDET["COD_CABYS"].ToString().Trim().Length > 0)
						{
							LineaDetalle.CodigoCABYS = orNDDET["COD_CABYS"].ToString().Trim();
						}
						if (orNDDET["REG_MEDICAMENTO"].ToString() != null && orNDDET["REG_MEDICAMENTO"].ToString().Trim().Length > 0)
						{
							LineaDetalle.RegistroMedicamento = orNDDET["REG_MEDICAMENTO"].ToString().Trim();
						}
						if (orNDDET["FOR_FARMACEUTICA"].ToString() != null && orNDDET["FOR_FARMACEUTICA"].ToString().Trim().Length > 0)
						{
							LineaDetalle.FormaFarmaceutica = orNDDET["FOR_FARMACEUTICA"].ToString().Trim();
						}
						LineaDetalle.Cantidad = decimal.Parse(orNDDET["Cantidad"].ToString());
						LineaDetalle.UnidadMedida = orNDDET["UnidadMedida"].ToString();
						LineaDetalle.Detalle = orNDDET["Detalle"].ToString();
						LineaDetalle.PrecioUnitario = Math.Round(decimal.Parse(orNDDET["PrecioUnitario"].ToString()), 5);
						LineaDetalle.MontoTotal = Math.Round(decimal.Parse(orNDDET["MontoTotal"].ToString()), 5);
						Descuento TDescuento = null;
						if (!string.IsNullOrEmpty(orNDDET["MontoDescuento"].ToString()) && Math.Round(decimal.Parse(orNDDET["MontoDescuento"].ToString()), 5) > 0m)
						{
							TDescuento = new Descuento();
							TDescuento.MontoDescuento = Math.Round(decimal.Parse(orNDDET["MontoDescuento"].ToString()), 5);
							TDescuento.NaturalezaDescuento = orNDDET["NaturalezaDescuento"].ToString();
							TDescuento.CodigoDescuento = orNDDET["CODIGO_DESCUENTO"].ToString();
							LineaDetalle.Descuento = TDescuento;
							TDescuento = null;
						}
						LineaDetalle.SubTotal = Math.Round(decimal.Parse(orNDDET["SubTotal"].ToString()), 5);
						LineaDetalle.MontoTotalLinea = Math.Round(decimal.Parse(orNDDET["MontoTotalLinea"].ToString()), 5);
						LineaDetalle.BaseImponible = Math.Round(decimal.Parse(orNDDET["SUBTOTAL"].ToString()), 5);
						if (Math.Round(decimal.Parse(orNDDET["BaseImponible"].ToString()), 5) > 0m)
						{
							LineaDetalle.BaseImponible = Math.Round(decimal.Parse(orNDDET["BaseImponible"].ToString()), 5);
						}
						LineaDetalle.ImpuestoAsumidoEmisorFabrica = Math.Round(decimal.Parse(orNDDET["IVAASUMIDOEMISOR"].ToString()), 5);
						if (Math.Round(decimal.Parse(orNDDET["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
						{
							LineaDetalle.IVACobradoFabrica = Math.Round(decimal.Parse(orNDDET["IVACOBRADOFABRICA"].ToString()), 5);
						}
						try
						{
							sqlQry = "SELECT * FROM VENDOCDETIMPFED WHERE Clave = '" + ND.Clave + "' AND LineaDetalle = " + LineaDetalle.NumeroLinea;
							OracleCommand oraCommNDDETTAX = oc.CreateCommand();
							oraCommNDDETTAX.CommandText = sqlQry;
							OracleDataReader orNDDETTAX = oraCommNDDETTAX.ExecuteReader();
							decimal MontoTotalImpuesto = default(decimal);
							Impuesto LImpuesto = null;
							bool help = false;
							while (orNDDETTAX.Read())
							{
								Impuesto = new Impuesto();
								Impuesto.Codigo = orNDDETTAX["Codigo"].ToString();
								Impuesto.CodigoTarifaIVA = orNDDETTAX["CodigoTarifa"].ToString();
								if (!string.IsNullOrEmpty(orNDDETTAX["Tarifa"].ToString()))
								{
									Impuesto.Tarifa = Convert.ToDouble(orNDDETTAX["Tarifa"]);
								}
								Impuesto.Monto = Math.Round(decimal.Parse(orNDDETTAX["Monto"].ToString()), 5);
								MontoTotalImpuesto += Impuesto.Monto;
								Exoneracion = null;
								help = false;
								if (!string.IsNullOrEmpty(orNDDETTAX["Exonera_TipoDoc"].ToString()))
								{
									Exoneracion.TipoDocumentoEX1 = orNDDETTAX["Exonera_TipoDoc"].ToString();
									Exoneracion.NumeroDocumento = orNDDETTAX["Exonera_NumDoc"].ToString();
									Exoneracion.NombreInstitucion = orNDDETTAX["Exonera_NomInstit"].ToString();
									Exoneracion.FechaEmisionEX = orNDDETTAX["Exonera_FechaEmision"].ToString();
									if (!string.IsNullOrEmpty(orNDDETTAX["Exonera_MontoImp"].ToString()))
									{
										Exoneracion.MontoExoneracion = Math.Round(decimal.Parse(orNDDETTAX["Exonera_MontoImp"].ToString()), 5);
									}
									if (!string.IsNullOrEmpty(orNDDETTAX["Exonera_PorcCompra"].ToString()))
									{
										Exoneracion.TarifaExonerada = Convert.ToInt16(orNDDETTAX["Exonera_PorcCompra"]);
									}
									help = true;
								}
								if (help)
								{
									Impuesto.Exoneracion = Exoneracion;
								}
								if (Impuesto != null)
								{
									LImpuesto = Impuesto;
								}
							}
							LineaDetalle.Impuesto = LImpuesto;
							LineaDetalle.ImpuestoNeto = MontoTotalImpuesto;
							orNDDETTAX.Close();
						}
						catch (Exception ex)
						{
							WriteMessageOnLog("ERROR orNDDETTAX: " + ex.Message);
						}
						LDetalle.Add(LineaDetalle);
					}
					DetalleServicio.LineaDetalle = LDetalle;
					orNDDET.Close();
				}
				catch (Exception ex2)
				{
					WriteMessageOnLog("ERROR orNDDET: " + ex2.Message);
				}
				CodigoTipoMonedaType CodigoMoneda = new CodigoTipoMonedaType();
				CodigoMoneda.CodigoMoneda = orND["CodigoMoneda"].ToString();
				CodigoMoneda.TipoCambio = Math.Round(decimal.Parse(orND["TipoCambio"].ToString()), 5);
				ResumenFactura.CodigoTipoMoneda = CodigoMoneda;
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
				List<TotalImpuesto> LRMImpuestos = null;
				try
				{
					string sqlQry2 = "SELECT  CODIGO, CODIGOTARIFA, sum(MONTO-EXONERA_MONTOIMP) monto FROM VENDOCDETIMPFED WHERE Clave = '" + ND.Clave + "' group by CODIGO, CODIGOTARIFA ORDER BY CODIGO, CODIGOTARIFA";
					OracleCommand oraCommFEREMIMP = oc.CreateCommand();
					oraCommFEREMIMP.CommandText = sqlQry2;
					OracleDataReader orFEREMIMP = oraCommFEREMIMP.ExecuteReader();
					LRMImpuestos = new List<TotalImpuesto>();
					TotalImpuesto ResImpues = null;
					while (orFEREMIMP.Read())
					{
						ResImpues = new TotalImpuesto();
						ResImpues.Codigo = orFEREMIMP["CODIGO"].ToString();
						ResImpues.CodigoTarifaIVA = orFEREMIMP["CODIGOTARIFA"].ToString();
						ResImpues.TotalMontoImpuesto = Math.Round(decimal.Parse(orFEREMIMP["MONTO"].ToString()), 5);
						LRMImpuestos.Add(ResImpues);
					}
				}
				catch (Exception ex3)
				{
					WriteMessageOnLog("ERROR orFEREMIMP: " + ex3.Message);
				}
				ResumenFactura.TotalDesgloseImpuesto = new List<TotalImpuesto>();
				ResumenFactura.TotalDesgloseImpuesto = LRMImpuestos;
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
				List<MedioPagoType> MedioPagos = null;
				try
				{
					string sqlQry3 = "SELECT CLAVE, CONCEPTO, nvl(TOTAL_MEDIO_PAGO,0) TOTAL_MEDIO_PAGO FROM VENDOCMEDIOSPAGO WHERE Clave = '" + ND.Clave + "'";
					OracleCommand oraCommFEMEDPAGOS = oc.CreateCommand();
					oraCommFEMEDPAGOS.CommandText = sqlQry3;
					OracleDataReader orMEDPAGO = oraCommFEMEDPAGOS.ExecuteReader();
					while (orMEDPAGO.Read())
					{
						MedioPagoType nMedioPago = new MedioPagoType();
						nMedioPago.TipoMedioPago = orMEDPAGO["CONCEPTO"].ToString();
						nMedioPago.TotalMedioPago = Math.Round(decimal.Parse(orMEDPAGO["TOTAL_MEDIO_PAGO"].ToString()), 5);
						if (MedioPagos == null)
						{
							MedioPagos = new List<MedioPagoType>();
						}
						if (nMedioPago.TotalMedioPago > 0m)
						{
							MedioPagos.Add(nMedioPago);
						}
					}
				}
				catch (Exception ex4)
				{
					WriteMessageOnLog("ERROR oraCommFEMEDPAGOS: " + ex4.Message);
				}
				if (MedioPagos != null)
				{
					ResumenFactura.MedioPago = new List<MedioPagoType>();
					ResumenFactura.MedioPago = MedioPagos;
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
				List<OtroTexto> LDetalleOt = new List<OtroTexto>();
				OtroTexto Otro = new OtroTexto();
				Otro.Value = orND["OBSERVACION"].ToString();
				LDetalleOt.Add(Otro);
				NC.Otros = LDetalleOt;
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
					string sqlQry = "SELECT * FROM VENDOCDETFED WHERE Clave = '" + FC.Clave + "'";
					OracleCommand oraCommFCDET = oc.CreateCommand();
					oraCommFCDET.CommandText = sqlQry;
					OracleDataReader orFCDET = oraCommFCDET.ExecuteReader();
					List<LineaDetalle> LDetalle = new List<LineaDetalle>();
					while (orFCDET.Read())
					{
						LineaDetalle = new LineaDetalle();
						LineaDetalle.NumeroLinea = Convert.ToInt64(orFCDET["LineaDetalle"]);
						CodigoComercial = null;
						CodigoComercial = new CodigoComercialType();
						CodigoComercial.Codigo = orFCDET["Codigo_Cod"].ToString();
						CodigoComercial.Tipo = orFCDET["Codigo_Tipo"].ToString();
						LineaDetalle.CodigoComercial = CodigoComercial;
						if (orFCDET["COD_CABYS"].ToString() != null && orFCDET["COD_CABYS"].ToString().Trim().Length > 0)
						{
							LineaDetalle.CodigoCABYS = orFCDET["COD_CABYS"].ToString().Trim();
						}
						if (orFCDET["REG_MEDICAMENTO"].ToString() != null && orFCDET["REG_MEDICAMENTO"].ToString().Trim().Length > 0)
						{
							LineaDetalle.RegistroMedicamento = orFCDET["REG_MEDICAMENTO"].ToString().Trim();
						}
						if (orFCDET["FOR_FARMACEUTICA"].ToString() != null && orFCDET["FOR_FARMACEUTICA"].ToString().Trim().Length > 0)
						{
							LineaDetalle.FormaFarmaceutica = orFCDET["FOR_FARMACEUTICA"].ToString().Trim();
						}
						LineaDetalle.Cantidad = decimal.Parse(orFCDET["Cantidad"].ToString());
						LineaDetalle.UnidadMedida = orFCDET["UnidadMedida"].ToString();
						LineaDetalle.Detalle = orFCDET["Detalle"].ToString();
						LineaDetalle.PrecioUnitario = Math.Round(decimal.Parse(orFCDET["PrecioUnitario"].ToString()), 5);
						LineaDetalle.MontoTotal = Math.Round(decimal.Parse(orFCDET["MontoTotal"].ToString()), 5);
						Descuento TDescuento = null;
						if (!string.IsNullOrEmpty(orFCDET["MontoDescuento"].ToString()) && Math.Round(decimal.Parse(orFCDET["MontoDescuento"].ToString()), 5) > 0m)
						{
							TDescuento = new Descuento();
							TDescuento.MontoDescuento = Math.Round(decimal.Parse(orFCDET["MontoDescuento"].ToString()), 5);
							TDescuento.NaturalezaDescuento = orFCDET["NaturalezaDescuento"].ToString();
							TDescuento.CodigoDescuento = orFCDET["CODIGO_DESCUENTO"].ToString();
							LineaDetalle.Descuento = TDescuento;
							TDescuento = null;
						}
						LineaDetalle.BaseImponible = Math.Round(decimal.Parse(orFCDET["SUBTOTAL"].ToString()), 5);
						LineaDetalle.SubTotal = Math.Round(decimal.Parse(orFCDET["SubTotal"].ToString()), 5);
						LineaDetalle.MontoTotalLinea = Math.Round(decimal.Parse(orFCDET["MontoTotalLinea"].ToString()), 5);
						if (Math.Round(decimal.Parse(orFCDET["IVAASUMIDOEMISOR"].ToString()), 5) > 0m)
						{
							LineaDetalle.ImpuestoAsumidoEmisorFabrica = Math.Round(decimal.Parse(orFCDET["IVAASUMIDOEMISOR"].ToString()), 5);
						}
						if (Math.Round(decimal.Parse(orFCDET["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
						{
							LineaDetalle.IVACobradoFabrica = Math.Round(decimal.Parse(orFCDET["IVACOBRADOFABRICA"].ToString()), 5);
						}
						try
						{
							sqlQry = "SELECT * FROM VENDOCDETIMPFED WHERE Clave = '" + FC.Clave + "' AND LineaDetalle = " + LineaDetalle.NumeroLinea;
							OracleCommand oraCommFCDETTAX = oc.CreateCommand();
							oraCommFCDETTAX.CommandText = sqlQry;
							OracleDataReader orFCDETTAX = oraCommFCDETTAX.ExecuteReader();
							decimal MontoTotalImpuesto = default(decimal);
							Impuesto LImpuesto = null;
							bool help = false;
							while (orFCDETTAX.Read())
							{
								Impuesto = new Impuesto();
								Impuesto.Codigo = orFCDETTAX["Codigo"].ToString();
								Impuesto.CodigoTarifaIVA = orFCDETTAX["CodigoTarifa"].ToString();
								if (!string.IsNullOrEmpty(orFCDETTAX["Tarifa"].ToString()))
								{
									Impuesto.Tarifa = Math.Round(Convert.ToDouble(orFCDETTAX["Tarifa"]), 5);
								}
								Impuesto.Monto = Math.Round(decimal.Parse(orFCDETTAX["Monto"].ToString()), 5);
								MontoTotalImpuesto += Impuesto.Monto;
								Exoneracion = null;
								help = false;
								if (!string.IsNullOrEmpty(orFCDETTAX["Exonera_TipoDoc"].ToString()))
								{
									Exoneracion = new ExoneracionType();
									Exoneracion.TipoDocumentoEX1 = orFCDETTAX["Exonera_TipoDoc"].ToString();
									Exoneracion.NumeroDocumento = orFCDETTAX["Exonera_NumDoc"].ToString();
									Exoneracion.NombreInstitucion = orFCDETTAX["Exonera_NomInstit"].ToString();
									Exoneracion.FechaEmisionEX = orFCDETTAX["Exonera_FechaEmision"].ToString();
									if (!string.IsNullOrEmpty(orFCDETTAX["Exonera_MontoImp"].ToString()))
									{
										Exoneracion.MontoExoneracion = Math.Round(decimal.Parse(orFCDETTAX["Exonera_MontoImp"].ToString()), 5);
									}
									if (!string.IsNullOrEmpty(orFCDETTAX["Exonera_PorcCompra"].ToString()))
									{
										Exoneracion.TarifaExonerada = Convert.ToInt16(orFCDETTAX["Exonera_PorcCompra"]);
									}
									help = true;
								}
								if (help)
								{
									Impuesto.Exoneracion = Exoneracion;
								}
								if (Impuesto != null)
								{
									LImpuesto = Impuesto;
								}
							}
							LineaDetalle.Impuesto = LImpuesto;
							LineaDetalle.ImpuestoNeto = MontoTotalImpuesto;
							orFCDETTAX.Close();
						}
						catch (Exception ex)
						{
							WriteMessageOnLog("ERROR orFCDETTAX: " + ex.Message);
						}
						LDetalle.Add(LineaDetalle);
					}
					FC.DetalleServicio = LDetalle;
					orFCDET.Close();
				}
				catch (Exception ex2)
				{
					WriteMessageOnLog("ERROR orFCDET: " + ex2.Message);
				}
				CodigoTipoMonedaType CodigoMoneda = new CodigoTipoMonedaType();
				CodigoMoneda.CodigoMoneda = orFC["CodigoMoneda"].ToString();
				CodigoMoneda.TipoCambio = Math.Round(decimal.Parse(orFC["TipoCambio"].ToString()), 5);
				ResumenFacturaTypeC ResumenFacturaC = new ResumenFacturaTypeC();
				ResumenFacturaC.CodigoTipoMoneda = CodigoMoneda;
				if (!string.IsNullOrEmpty(orFC["TotalServGravados"].ToString()))
				{
					ResumenFacturaC.TotalServGravados = Math.Round(decimal.Parse(orFC["TotalServGravados"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TOTALSERVEXENTOS"].ToString()))
				{
					ResumenFacturaC.TotalServExentos = Math.Round(decimal.Parse(orFC["TOTALSERVEXENTOS"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TotalMercanciasGravadas"].ToString()))
				{
					ResumenFacturaC.TotalMercanciasGravadas = Math.Round(decimal.Parse(orFC["TotalMercanciasGravadas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TotalMercanciasExentas"].ToString()))
				{
					ResumenFacturaC.TotalMercanciasExentas = Math.Round(decimal.Parse(orFC["TotalMercanciasExentas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TotalGravado"].ToString()))
				{
					ResumenFacturaC.TotalGravado = Math.Round(decimal.Parse(orFC["TotalGravado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TotalExento"].ToString()))
				{
					ResumenFacturaC.TotalExento = Math.Round(decimal.Parse(orFC["TotalExento"].ToString()), 5);
				}
				ResumenFacturaC.TotalVenta = Math.Round(decimal.Parse(orFC["TotalVenta"].ToString()), 5);
				if (!string.IsNullOrEmpty(orFC["TotalDescuentos"].ToString()))
				{
					ResumenFacturaC.TotalDescuentos = Math.Round(Math.Round(decimal.Parse(orFC["TotalDescuentos"].ToString()), 6), 5);
					ResumenFacturaC.TotalDescuentos = Math.Round(ResumenFacturaC.TotalDescuentos, 5);
				}
				ResumenFacturaC.TotalVentaNeta = Math.Round(decimal.Parse(orFC["TotalVentaNeta"].ToString()), 5);
				if (!string.IsNullOrEmpty(orFC["TotalImpuesto"].ToString()))
				{
					ResumenFacturaC.TotalImpuesto = Math.Round(decimal.Parse(orFC["TotalImpuesto"].ToString()), 5);
				}
				MedioPagoType MedioPagos = null;
				try
				{
					MedioPagoType nMedioPago = new MedioPagoType();
					nMedioPago.TipoMedioPago = "01";
					nMedioPago.TotalMedioPago = Math.Round(Convert.ToDecimal(orFC["TotalComprobante"].ToString()), 5);
					if (MedioPagos == null)
					{
						MedioPagos = new MedioPagoType();
					}
					if (nMedioPago.TotalMedioPago > 0m)
					{
						MedioPagos = nMedioPago;
					}
				}
				catch (Exception ex3)
				{
					WriteMessageOnLog("ERROR oraCommFEMEDPAGOS: " + ex3.Message);
				}
				if (MedioPagos != null)
				{
					ResumenFacturaC.MedioPago = new MedioPagoType();
					ResumenFacturaC.MedioPago = MedioPagos;
				}
				ResumenFacturaC.TotalComprobante = Math.Round(Convert.ToDecimal(orFC["TotalComprobante"].ToString()), 5);
				if (!string.IsNullOrEmpty(orFC["TotalExonerado"].ToString()))
				{
					ResumenFacturaC.TotalExonerado = Math.Round(decimal.Parse(orFC["TotalExonerado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TotalServExonerado"].ToString()))
				{
					ResumenFacturaC.TotalServExonerado = Math.Round(decimal.Parse(orFC["TotalServExonerado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TotalMercExonerada"].ToString()))
				{
					ResumenFacturaC.TotalMercExonerada = Math.Round(decimal.Parse(orFC["TotalMercExonerada"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFC["TotalOtrosCargos"].ToString()))
				{
					ResumenFacturaC.TotalOtrosCargos = Math.Round(decimal.Parse(orFC["TotalOtrosCargos"].ToString()), 5);
				}
				FC.ResumenFactura = ResumenFacturaC;
				ResumenFacturaC = null;
				bool helpRef = false;
				if (!string.IsNullOrEmpty(orFC["InfoRef_TipoDoc"].ToString()))
				{
					InformacionReferencia = new InformacionReferenciaType();
					InformacionReferencia.TipoDocIR = orFC["InfoRef_TipoDoc"].ToString();
					InformacionReferencia.Numero = orFC["InfoRef_Numero"].ToString();
					InformacionReferencia.FechaEmisionIR = orFC["InfoRef_FechaEmision"].ToString();
					InformacionReferencia.Codigo = orFC["InfoRef_Codigo"].ToString();
					InformacionReferencia.Razon = orFC["InfoRef_Razon"].ToString();
					helpRef = true;
				}
				if (helpRef)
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
					string sqlQry = "SELECT * FROM VENDOCDETFED WHERE Clave = '" + FEE.Clave + "'";
					OracleCommand oraCommFEEDET = oc.CreateCommand();
					oraCommFEEDET.CommandText = sqlQry;
					OracleDataReader orFEEDET = oraCommFEEDET.ExecuteReader();
					List<LineaDetalle> LDetalle = new List<LineaDetalle>();
					while (orFEEDET.Read())
					{
						LineaDetalle = new LineaDetalle();
						LineaDetalle.NumeroLinea = Convert.ToInt64(orFEEDET["LineaDetalle"]);
						CodigoComercial = null;
						CodigoComercial = new CodigoComercialType();
						CodigoComercial.Codigo = orFEEDET["Codigo_Cod"].ToString();
						CodigoComercial.Tipo = orFEEDET["Codigo_Tipo"].ToString();
						LineaDetalle.CodigoComercial = CodigoComercial;
						if (orFEEDET["COD_CABYS"].ToString() != null && orFEEDET["COD_CABYS"].ToString().Trim().Length > 0)
						{
							LineaDetalle.CodigoCABYS = orFEEDET["COD_CABYS"].ToString().Trim();
						}
						if (orFEEDET["REG_MEDICAMENTO"].ToString() != null && orFEEDET["REG_MEDICAMENTO"].ToString().Trim().Length > 0)
						{
							LineaDetalle.RegistroMedicamento = orFEEDET["REG_MEDICAMENTO"].ToString().Trim();
						}
						if (orFEEDET["FOR_FARMACEUTICA"].ToString() != null && orFEEDET["FOR_FARMACEUTICA"].ToString().Trim().Length > 0)
						{
							LineaDetalle.FormaFarmaceutica = orFEEDET["FOR_FARMACEUTICA"].ToString().Trim();
						}
						if (orFEEDET["PARTIDAARANCELARIA"].ToString() != null && orFEEDET["PARTIDAARANCELARIA"].ToString().Trim().Length > 0)
						{
							LineaDetalle.PartidaArancelaria = orFEEDET["PARTIDAARANCELARIA"].ToString().Trim();
						}
						LineaDetalle.Cantidad = decimal.Parse(orFEEDET["Cantidad"].ToString());
						LineaDetalle.UnidadMedida = orFEEDET["UnidadMedida"].ToString();
						LineaDetalle.Detalle = orFEEDET["Detalle"].ToString();
						LineaDetalle.PrecioUnitario = Math.Round(decimal.Parse(orFEEDET["PrecioUnitario"].ToString()), 5);
						LineaDetalle.MontoTotal = Math.Round(decimal.Parse(orFEEDET["MontoTotal"].ToString()), 5);
						if (!string.IsNullOrEmpty(orFEEDET["MontoDescuento"].ToString()))
						{
							Descuento TDescuento = new Descuento();
							TDescuento.MontoDescuento = Math.Round(decimal.Parse(orFEEDET["MontoDescuento"].ToString()), 5);
							TDescuento.CodigoDescuento = orFEEDET["CODIGO_DESCUENTO"].ToString();
							TDescuento.NaturalezaDescuento = orFEEDET["NaturalezaDescuento"].ToString();
							LineaDetalle.Descuento = TDescuento;
							TDescuento = null;
						}
						LineaDetalle.SubTotal = Math.Round(decimal.Parse(orFEEDET["SubTotal"].ToString()), 5);
						LineaDetalle.MontoTotalLinea = Math.Round(decimal.Parse(orFEEDET["MontoTotalLinea"].ToString()), 5);
						if (Math.Round(decimal.Parse(orFEEDET["BaseImponible"].ToString()), 5) > 0m)
						{
							LineaDetalle.BaseImponible = Math.Round(decimal.Parse(orFEEDET["BaseImponible"].ToString()), 5);
						}
						if (Math.Round(decimal.Parse(orFEEDET["IVAASUMIDOEMISOR"].ToString()), 5) > 0m)
						{
							LineaDetalle.ImpuestoAsumidoEmisorFabrica = Math.Round(decimal.Parse(orFEEDET["IVAASUMIDOEMISOR"].ToString()), 5);
						}
						if (Math.Round(decimal.Parse(orFEEDET["IVACOBRADOFABRICA"].ToString()), 5) > 0m)
						{
							LineaDetalle.IVACobradoFabrica = Math.Round(decimal.Parse(orFEEDET["IVACOBRADOFABRICA"].ToString()), 5);
						}
						try
						{
							sqlQry = "SELECT * FROM VENDOCDETIMPFED WHERE Clave = '" + FEE.Clave + "' AND LineaDetalle = " + LineaDetalle.NumeroLinea;
							OracleCommand oraCommFEEDETTAX = oc.CreateCommand();
							oraCommFEEDETTAX.CommandText = sqlQry;
							OracleDataReader orFEEDETTAX = oraCommFEEDETTAX.ExecuteReader();
							decimal MontoTotalImpuesto = default(decimal);
							Impuesto LImpuesto = null;
							bool help = false;
							while (orFEEDETTAX.Read())
							{
								Impuesto = new Impuesto();
								Impuesto.Codigo = orFEEDETTAX["Codigo"].ToString();
								Impuesto.CodigoTarifaIVA = orFEEDETTAX["CodigoTarifa"].ToString();
								if (!string.IsNullOrEmpty(orFEEDETTAX["Tarifa"].ToString()))
								{
									Impuesto.Tarifa = Math.Round(Convert.ToDouble(orFEEDETTAX["Tarifa"]), 5);
								}
								Impuesto.Monto = Math.Round(decimal.Parse(orFEEDETTAX["Monto"].ToString()), 5);
								MontoTotalImpuesto += Impuesto.Monto;
								Exoneracion = null;
								help = false;
								if (!string.IsNullOrEmpty(orFEEDETTAX["Exonera_TipoDoc"].ToString()))
								{
									Exoneracion = new ExoneracionType();
									Exoneracion.TipoDocumentoEX1 = orFEEDETTAX["Exonera_TipoDoc"].ToString();
									Exoneracion.NumeroDocumento = orFEEDETTAX["Exonera_NumDoc"].ToString();
									Exoneracion.NombreInstitucion = orFEEDETTAX["Exonera_NomInstit"].ToString();
									Exoneracion.FechaEmisionEX = orFEEDETTAX["Exonera_FechaEmision"].ToString();
									if (!string.IsNullOrEmpty(orFEEDETTAX["Exonera_MontoImp"].ToString()))
									{
										Exoneracion.MontoExoneracion = Math.Round(decimal.Parse(orFEEDETTAX["Exonera_MontoImp"].ToString()), 5);
									}
									if (!string.IsNullOrEmpty(orFEEDETTAX["Exonera_PorcCompra"].ToString()))
									{
										Exoneracion.TarifaExonerada = Convert.ToInt16(orFEEDETTAX["Exonera_PorcCompra"]);
									}
									help = true;
								}
								if (help)
								{
									Impuesto.Exoneracion = Exoneracion;
								}
								if (Impuesto != null)
								{
									LImpuesto = Impuesto;
								}
							}
							LineaDetalle.Impuesto = LImpuesto;
							if (help)
							{
								LineaDetalle.ImpuestoNeto = MontoTotalImpuesto;
							}
							orFEEDETTAX.Close();
						}
						catch (Exception ex)
						{
							WriteMessageOnLog("ERROR orFEEDETTAX: " + ex.Message);
						}
						LDetalle.Add(LineaDetalle);
					}
					FEE.DetalleServicio = LDetalle;
					orFEEDET.Close();
				}
				catch (Exception ex2)
				{
					WriteMessageOnLog("ERROR orFEEDET: " + ex2.Message);
				}
				CodigoTipoMonedaType CodigoMoneda = new CodigoTipoMonedaType();
				CodigoMoneda.CodigoMoneda = orFEE["CodigoMoneda"].ToString();
				CodigoMoneda.TipoCambio = Math.Round(decimal.Parse(orFEE["TipoCambio"].ToString()), 5);
				ResumenFacturaTypeE ResumenFactura = new ResumenFacturaTypeE();
				ResumenFactura.CodigoTipoMoneda = CodigoMoneda;
				if (!string.IsNullOrEmpty(orFEE["TotalServGravados"].ToString()))
				{
					ResumenFactura.TotalServGravados = Math.Round(decimal.Parse(orFEE["TotalServGravados"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFEE["TOTALSERVEXENTOS"].ToString()))
				{
					ResumenFactura.TotalServExentos = Math.Round(decimal.Parse(orFEE["TOTALSERVEXENTOS"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFEE["TotalMercanciasGravadas"].ToString()))
				{
					ResumenFactura.TotalMercanciasGravadas = Math.Round(decimal.Parse(orFEE["TotalMercanciasGravadas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFEE["TotalMercanciasExentas"].ToString()))
				{
					ResumenFactura.TotalMercanciasExentas = Math.Round(decimal.Parse(orFEE["TotalMercanciasExentas"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFEE["TotalGravado"].ToString()))
				{
					ResumenFactura.TotalGravado = Math.Round(decimal.Parse(orFEE["TotalGravado"].ToString()), 5);
				}
				if (!string.IsNullOrEmpty(orFEE["TotalExento"].ToString()))
				{
					ResumenFactura.TotalExento = Math.Round(decimal.Parse(orFEE["TotalExento"].ToString()), 5);
				}
				ResumenFactura.TotalVenta = Math.Round(decimal.Parse(orFEE["TotalVenta"].ToString()), 5);
				if (!string.IsNullOrEmpty(orFEE["TotalDescuentos"].ToString()))
				{
					ResumenFactura.TotalDescuentos = Math.Round(Math.Round(decimal.Parse(orFEE["TotalDescuentos"].ToString()), 6), 5);
					ResumenFactura.TotalDescuentos = Math.Round(ResumenFactura.TotalDescuentos, 5);
				}
				ResumenFactura.TotalVentaNeta = Math.Round(decimal.Parse(orFEE["TotalVentaNeta"].ToString()), 5);
				if (!string.IsNullOrEmpty(orFEE["TotalImpuesto"].ToString()))
				{
					ResumenFactura.TotalImpuesto = Math.Round(decimal.Parse(orFEE["TotalImpuesto"].ToString()), 5);
				}
				ResumenFactura.TotalComprobante = Math.Round(Convert.ToDecimal(orFEE["TotalComprobante"].ToString()), 5);
				if (!string.IsNullOrEmpty(orFEE["TotalOtrosCargos"].ToString()))
				{
					ResumenFactura.TotalOtrosCargos = Math.Round(decimal.Parse(orFEE["TotalOtrosCargos"].ToString()), 5);
				}
				FEE.ResumenFactura = ResumenFactura;
				ResumenFactura = null;
				// En el ejecutable la asignación de FEE.InformacionReferencia era inalcanzable.
				try
				{
					string sqlQry2 = "SELECT * FROM vendocotrfed WHERE Clave = '" + FEE.Clave + "' ORDER BY LINEADETALLE";
					OracleCommand oraCommFEEDETOTR = oc.CreateCommand();
					oraCommFEEDETOTR.CommandText = sqlQry2;
					OracleDataReader orFEEDETOTRO = oraCommFEEDETOTR.ExecuteReader();
					List<OtroTexto> LDetalleOt = new List<OtroTexto>();
					while (orFEEDETOTRO.Read())
					{
						OtroTexto Otro = new OtroTexto();
						Otro.codigo = orFEEDETOTRO["NOMBRECAMPO"].ToString();
						Otro.Value = orFEEDETOTRO["valorcampo"].ToString();
						LDetalleOt.Add(Otro);
					}
					if (!string.IsNullOrEmpty(orFEE["OBSERVACION"].ToString()))
					{
						OtroTexto OtroO = new OtroTexto();
						OtroO.Value = orFEE["OBSERVACION"].ToString();
						LDetalleOt.Add(OtroO);
						OtroO = null;
					}
					FEE.Otros = LDetalleOt;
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
					string sqlQry = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO_TIPO, CODIGO_COD, CANTIDAD, \r\n                                       UNIDADMEDIDA, UNIDADMEDIDACOMERCIAL, DETALLE, \r\n                                       PRECIOUNITARIO, MONTOTOTAL, MONTODESCUENTO, \r\n                                       NATURALEZADESCUENTO, SUBTOTAL, TOTALIMPUESTOS, \r\n                                       MONTOTOTALLINEA, SUGERIDO, MED_IMP, \r\n                                       PRECIO_IMP, BASEIMPONIBLE, PARTIDAARANCELARIA, \r\n                                       CLASIFICACION, COD_CABYS,CODIGO_DESCUENTO,IVACOBRADOFABRICA,IVAASUMIDOEMISOR,REG_MEDICAMENTO,FOR_FARMACEUTICA FROM VENDOCDETFED WHERE CLAVE = '" + PE.Clave + "' ORDER BY LINEADETALLE";
					OracleCommand oraCommPEDET = oc.CreateCommand();
					oraCommPEDET.CommandText = sqlQry;
					OracleDataReader orPEDET = oraCommPEDET.ExecuteReader();
					List<LineaDetallePago> LDetalle = new List<LineaDetallePago>();
					while (orPEDET.Read())
					{
						LineaDetallePago = new LineaDetallePago();
						LineaDetallePago.NumeroLinea = Convert.ToInt64(orPEDET["LINEADETALLE"]);
						LineaDetallePago.Detalle = orPEDET["DETALLE"].ToString();
						LineaDetallePago.MontoTotal = Math.Round(decimal.Parse(orPEDET["MONTOTOTAL"].ToString()), 5);
						LineaDetallePago.SubTotal = Math.Round(decimal.Parse(orPEDET["SUBTOTAL"].ToString()), 5);
						try
						{
							sqlQry = "SELECT CIA, CLAVE, LINEADETALLE, \r\n                                       CODIGO, TARIFA, MONTO, \r\n                                       EXONERA_TIPODOC, EXONERA_NUMDOC, EXONERA_NOMINSTIT, \r\n                                       EXONERA_FECHAEMISION, EXONERA_MONTOIMP, EXONERA_PORCCOMPRA, \r\n                                       CODIGOTARIFA, FACTORIVA FROM VENDOCDETIMPFED WHERE Clave = '" + PE.Clave + "' AND LineaDetalle = " + orPEDET["LINEADETALLE"].ToString();
							OracleCommand oraCommPEDETTAX = oc.CreateCommand();
							oraCommPEDETTAX.CommandText = sqlQry;
							OracleDataReader orPEDETTAX = oraCommPEDETTAX.ExecuteReader();
							decimal MontoTotalImpuesto = default(decimal);
							Impuesto LImpuesto = null;
							bool help = false;
							while (orPEDETTAX.Read())
							{
								Impuesto = new Impuesto();
								Impuesto.Codigo = orPEDETTAX["CODIGO"].ToString();
								Impuesto.CodigoTarifaIVA = orPEDETTAX["CODIGOTARIFA"].ToString();
								if (!string.IsNullOrEmpty(orPEDETTAX["TARIFA"].ToString()))
								{
									Impuesto.Tarifa = Math.Round(Convert.ToDouble(orPEDETTAX["TARIFA"]), 5);
								}
								Impuesto.Monto = Math.Round(decimal.Parse(orPEDETTAX["MONTO"].ToString()), 5);
								MontoTotalImpuesto += Impuesto.Monto;
								Exoneracion = null;
								help = false;
								if (!string.IsNullOrEmpty(orPEDETTAX["EXONERA_TIPODOC"].ToString()))
								{
									Exoneracion = new ExoneracionType();
									Exoneracion.TipoDocumentoEX1 = orPEDETTAX["EXONERA_TIPODOC"].ToString();
									Exoneracion.NumeroDocumento = orPEDETTAX["EXONERA_NUMDOC"].ToString();
									Exoneracion.NombreInstitucion = orPEDETTAX["EXONERA_NOMINSTIT"].ToString();
									Exoneracion.FechaEmisionEX = orPEDETTAX["EXONERA_PECHAEMISION"].ToString();
									if (!string.IsNullOrEmpty(orPEDETTAX["EXONERA_MONTOIMP"].ToString()))
									{
										Exoneracion.MontoExoneracion = Math.Round(decimal.Parse(orPEDETTAX["EXONERA_MONTOIMP"].ToString()), 5);
									}
									if (!string.IsNullOrEmpty(orPEDETTAX["EXONERA_PORCCOMPRA"].ToString()))
									{
										Exoneracion.TarifaExonerada = Convert.ToInt16(orPEDETTAX["EXONERA_PORCCOMPRA"]);
									}
									help = true;
									MontoTotalImpuesto -= Exoneracion.MontoExoneracion;
								}
								if (help)
								{
									Impuesto.Exoneracion = Exoneracion;
								}
								if (Impuesto != null)
								{
									LImpuesto = Impuesto;
								}
							}
							LineaDetallePago.Impuesto = LImpuesto;
							LineaDetallePago.ImpuestoNeto = MontoTotalImpuesto;
							LineaDetallePago.MontoTotalLinea = Math.Round(decimal.Parse(orPEDET["MONTOTOTALLINEA"].ToString()), 5);
							orPEDETTAX.Close();
						}
						catch (Exception ex)
						{
							WriteMessageOnLog("ERROR orPEDETTAX: " + ex.Message);
						}
						LDetalle.Add(LineaDetallePago);
					}
					PE.DetalleServicio = LDetalle;
					orPEDET.Close();
				}
				catch (Exception ex2)
				{
					WriteMessageOnLog("ERROR orPEDET: " + ex2.Message);
				}
				CodigoTipoMonedaType CodigoMoneda = new CodigoTipoMonedaType();
				CodigoMoneda.CodigoMoneda = orPE["CodigoMoneda"].ToString();
				CodigoMoneda.TipoCambio = Math.Round(decimal.Parse(orPE["TipoCambio"].ToString()), 5);
				Resumenpago = new ResumenPago();
				Resumenpago.CodigoTipoMoneda = CodigoMoneda;
				Resumenpago.TotalVenta = Math.Round(decimal.Parse(orPE["TotalVenta"].ToString()), 5);
				Resumenpago.TotalVentaNeta = Math.Round(decimal.Parse(orPE["TotalVentaNeta"].ToString()), 5);
				List<TotalImpuesto> LRMImpuestos = null;
				try
				{
					string sqlQry2 = "SELECT  CODIGO, CODIGOTARIFA, sum(MONTO-EXONERA_MONTOIMP) monto FROM VENDOCDETIMPFED WHERE Clave = '" + PE.Clave + "' group by CODIGO, CODIGOTARIFA ORDER BY CODIGO, CODIGOTARIFA";
					OracleCommand oraCommPEREMIMP = oc.CreateCommand();
					oraCommPEREMIMP.CommandText = sqlQry2;
					OracleDataReader orPEREMIMP = oraCommPEREMIMP.ExecuteReader();
					LRMImpuestos = new List<TotalImpuesto>();
					TotalImpuesto ResImpues = null;
					while (orPEREMIMP.Read())
					{
						ResImpues = new TotalImpuesto();
						ResImpues.Codigo = orPEREMIMP["CODIGO"].ToString();
						ResImpues.CodigoTarifaIVA = orPEREMIMP["CODIGOTARIFA"].ToString();
						ResImpues.TotalMontoImpuesto = Math.Round(decimal.Parse(orPEREMIMP["MONTO"].ToString()), 5);
						LRMImpuestos.Add(ResImpues);
					}
				}
				catch (Exception ex3)
				{
					WriteMessageOnLog("ERROR orPEREMIMP: " + ex3.Message);
				}
				Resumenpago.TotalDesgloseImpuesto = new List<TotalImpuesto>();
				Resumenpago.TotalDesgloseImpuesto = LRMImpuestos;
				if (!string.IsNullOrEmpty(orPE["TotalImpuesto"].ToString()))
				{
					Resumenpago.TotalImpuesto = Math.Round(decimal.Parse(orPE["TotalImpuesto"].ToString()), 5);
				}
				List<MedioPagoType> MedioPagos = null;
				try
				{
					string sqlQry3 = "SELECT CLAVE, CONCEPTO, nvl(TOTAL_MEDIO_PAGO,0) TOTAL_MEDIO_PAGO FROM VENDOCMEDIOSPAGO WHERE Clave = '" + PE.Clave + "'";
					OracleCommand oraCommPEMEDPAGOS = oc.CreateCommand();
					oraCommPEMEDPAGOS.CommandText = sqlQry3;
					OracleDataReader orMEDPAGO = oraCommPEMEDPAGOS.ExecuteReader();
					while (orMEDPAGO.Read())
					{
						MedioPagoType nMedioPago = new MedioPagoType();
						nMedioPago.TipoMedioPago = orMEDPAGO["CONCEPTO"].ToString();
						nMedioPago.TotalMedioPago = Math.Round(decimal.Parse(orMEDPAGO["TOTAL_MEDIO_PAGO"].ToString()), 5);
						if (MedioPagos == null)
						{
							MedioPagos = new List<MedioPagoType>();
						}
						if (nMedioPago.TotalMedioPago > 0m)
						{
							MedioPagos.Add(nMedioPago);
						}
					}
				}
				catch (Exception ex4)
				{
					WriteMessageOnLog("ERROR oraCommPEMEDPAGOS: " + ex4.Message);
				}
				if (MedioPagos != null)
				{
					Resumenpago.MedioPago = new List<MedioPagoType>();
					Resumenpago.MedioPago = MedioPagos;
				}
				Resumenpago.TotalComprobante = Math.Round(Convert.ToDecimal(orPE["TotalComprobante"].ToString()), 5);
				PE.ResumenFactura = Resumenpago;
				Resumenpago = null;
				bool helpref = false;
				if (!string.IsNullOrEmpty(orPE["INFOREF_NUMERO"].ToString()))
				{
					InformacionReferencia.TipoDocIR = orPE["InfoRef_TipoDoc"].ToString();
					InformacionReferencia.Numero = orPE["InfoRef_Numero"].ToString();
					InformacionReferencia.FechaEmisionIR = orPE["InfoRef_FechaEmision"].ToString();
					InformacionReferencia.Codigo = orPE["InfoRef_Codigo"].ToString();
					InformacionReferencia.Razon = orPE["InfoRef_Razon"].ToString();
					helpref = true;
				}
				if (helpref)
				{
					PE.InformacionReferencia = InformacionReferencia;
				}
				try
				{
					string sqlQry4 = "SELECT * FROM vendocotrfed WHERE Clave = '" + PE.Clave + "' ORDER BY LINEADETALLE";
					OracleCommand oraCommPEDETOTR = oc.CreateCommand();
					oraCommPEDETOTR.CommandText = sqlQry4;
					OracleDataReader orPEDETOTRO = oraCommPEDETOTR.ExecuteReader();
					List<OtroTexto> LDetalleOt = new List<OtroTexto>();
					while (orPEDETOTRO.Read())
					{
						OtroTexto Otro = new OtroTexto();
						Otro.codigo = orPEDETOTRO["NOMBRECAMPO"].ToString();
						Otro.Value = orPEDETOTRO["valorcampo"].ToString();
						LDetalleOt.Add(Otro);
					}
					if (!string.IsNullOrEmpty(orPE["OBSERVACION"].ToString()))
					{
						OtroTexto OtroO = new OtroTexto();
						OtroO.Value = orPE["OBSERVACION"].ToString();
						LDetalleOt.Add(OtroO);
						OtroO = null;
					}
					if (LDetalleOt.Count > 0)
					{
						PE.Otros = LDetalleOt;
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
