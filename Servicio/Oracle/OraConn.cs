using System;
using System.Data;
using Oracle.DataAccess.Client;

namespace NAVIUSXMLGeneratorServiceCR
{
	internal class OraConn
	{
		public OracleConnection coneccion = null;

		public OracleCommand command = null;

		public OracleDataReader reader = null;

		public OracleDataAdapter adapter = null;

		public OracleCommandBuilder builder = null;

		public DataSet data = null;

		public DataSet cambios = null;

		public void closebd()
		{
			if (coneccion.State == ConnectionState.Open)
			{
				coneccion.Close();
			}
		}

		public void openbd()
		{
			if (coneccion.State == ConnectionState.Closed)
			{
				coneccion.Open();
			}
		}

		public void conectar(string servicio, string usuario, string password)
		{
			if (coneccion == null)
			{
				try
				{
					coneccion = new OracleConnection();
					coneccion.ConnectionString = "Data Source=" + servicio + ";User Id=" + usuario + ";Password=" + password + ";";
				}
				catch (Exception)
				{
				}
			}
		}

		public void cerrar()
		{
			if (coneccion != null)
			{
				coneccion.Close();
				coneccion.Dispose();
				coneccion = null;
			}
		}

		public string getdatoss(string sql)
		{
			string result = "";
			try
			{
				if (coneccion.State.ToString().ToUpper().Equals("CLOSED"))
				{
					coneccion.Open();
				}
				command = new OracleCommand(sql, coneccion);
				reader = command.ExecuteReader();
				if (reader.Read())
				{
					result = reader[0].ToString().Trim();
				}
				if (command != null)
				{
					command.Dispose();
					command = null;
				}
				if (reader != null)
				{
					reader.Dispose();
					reader = null;
				}
			}
			catch (Exception ex)
			{
				return "error" + ex.Message;
			}
			return result;
		}

		public DataSet getdatos(string Sql)
		{
			data = new DataSet();
			try
			{
				if (coneccion.State.ToString().Equals("Closed"))
				{
					coneccion.Open();
				}
				adapter = new OracleDataAdapter(Sql, coneccion);
				adapter.Fill(data);
			}
			catch (Exception)
			{
				return null;
			}
			return data;
		}

		public string ConsecutivoSerie(string pCia, string pCaja, string pOrigen)
		{
			string result = "";
			OracleCommand cmd = null;
			try
			{
				if (coneccion.State.ToString().Equals("Closed"))
				{
					coneccion.Open();
				}
				cmd = new OracleCommand("consecutivoSerie", coneccion);
				cmd.CommandType = CommandType.StoredProcedure;
				cmd.Parameters.Add("Return_Value", OracleDbType.Decimal, 1, ParameterDirection.ReturnValue);
				cmd.Parameters.Add("Vcia", OracleDbType.Char).Value = pCia;
				cmd.Parameters.Add("Vcaja", OracleDbType.Char).Value = pCaja;
				cmd.Parameters.Add("Vclase", OracleDbType.Char).Value = pOrigen;
				cmd.Parameters.Add("Vserie", OracleDbType.Char).Value = null;
				cmd.Parameters.Add("Valias", OracleDbType.Char).Value = null;
				cmd.Parameters.Add("Vcant", OracleDbType.Decimal).Value = 1;
				cmd.ExecuteScalar();
				result = cmd.Parameters["Return_Value"].Value.ToString();
				cmd.Dispose();
				cmd = null;
				return result;
			}
			catch (Exception ex)
			{
				cmd.Dispose();
				cmd = null;
				return ex.Message.ToString();
			}
		}

		public string agrega_CXPDOCFE(string pCIA, string pTipoEmisor, string pIdEmisor, string pNomEmisor, string pComEmisor, string pArchivo, string pClaveEmisor, string pConseEmisor, string TotalComprobante, string TotalImpuesto, string pTipoReceptor, string pIdReceptor, string pArchivopdf, string pCorrEmisor, string pFechaemision, string pTipoFac, string pCodMoneda, decimal pTipCambio)
		{
			try
			{
				if (coneccion.State.ToString().Equals("Closed"))
				{
					coneccion.Open();
				}
				OracleCommand cmd = new OracleCommand();
				cmd.CommandText = "documentodigital.Inserta_CXPDOCFE";
				cmd.CommandType = CommandType.StoredProcedure;
				cmd.Connection = coneccion;
				cmd.Parameters.Add(new OracleParameter("pCIA", OracleDbType.Varchar2)).Value = pCIA;
				cmd.Parameters.Add(new OracleParameter("pTipoEmisor", OracleDbType.Varchar2)).Value = pTipoEmisor;
				cmd.Parameters.Add(new OracleParameter("pIdEmisor", OracleDbType.Varchar2)).Value = pIdEmisor;
				cmd.Parameters.Add(new OracleParameter("pNomEmisor", OracleDbType.Varchar2)).Value = pNomEmisor;
				cmd.Parameters.Add(new OracleParameter("pComEmisor", OracleDbType.Varchar2)).Value = pComEmisor;
				cmd.Parameters.Add(new OracleParameter("pArchivo", OracleDbType.Varchar2)).Value = pArchivo;
				cmd.Parameters.Add(new OracleParameter("pClaveEmisor", OracleDbType.Varchar2)).Value = pClaveEmisor;
				cmd.Parameters.Add(new OracleParameter("pConseEmisor", OracleDbType.Varchar2)).Value = pConseEmisor;
				cmd.Parameters.Add(new OracleParameter("TotalComprobante", OracleDbType.Decimal)).Value = TotalComprobante;
				cmd.Parameters.Add(new OracleParameter("TotalImpuesto", OracleDbType.Decimal)).Value = TotalImpuesto;
				cmd.Parameters.Add(new OracleParameter("pTipoReceptor", OracleDbType.Varchar2)).Value = pTipoReceptor;
				cmd.Parameters.Add(new OracleParameter("pIdReceptor", OracleDbType.Varchar2)).Value = pIdReceptor;
				cmd.Parameters.Add(new OracleParameter("pArchivopdf", OracleDbType.Varchar2)).Value = pArchivopdf;
				cmd.Parameters.Add(new OracleParameter("pCorrEmisor", OracleDbType.Varchar2)).Value = pCorrEmisor;
				cmd.Parameters.Add(new OracleParameter("pFechaemision", OracleDbType.Varchar2)).Value = pFechaemision.Substring(0, 10);
				cmd.Parameters.Add(new OracleParameter("pTipoFac", OracleDbType.Varchar2)).Value = pTipoFac;
				cmd.Parameters.Add(new OracleParameter("pCodMoneda", OracleDbType.Varchar2)).Value = pCodMoneda;
				cmd.Parameters.Add(new OracleParameter("pTipCambio", OracleDbType.Decimal)).Value = pTipCambio;
				cmd.ExecuteNonQuery();
				return "OK";
			}
			catch (Exception ex)
			{
				return ex.Message;
			}
		}

		public string clasifica_cxpfe()
		{
			try
			{
				if (coneccion.State.ToString().Equals("Closed"))
				{
					coneccion.Open();
				}
				OracleCommand cmd = new OracleCommand();
				cmd.CommandText = "clasifica_cxpfe";
				cmd.CommandType = CommandType.StoredProcedure;
				cmd.Connection = coneccion;
				cmd.ExecuteNonQuery();
				return "OK";
			}
			catch (Exception ex)
			{
				return ex.Message;
			}
		}

		public string agrega_CXPDOCFERE(string pCIA, string pTipoEmisor, string pIdEmisor, string pNomEmisor, string pComEmisor, string pArchivo, string pClaveEmisor, string pConseEmisor, string TotalComprobante, string TotalImpuesto, string pTipoReceptor, string pIdReceptor, string pArchivopdf, string pCorrEmisor, string pFechaemision, string ERROR)
		{
			try
			{
				if (coneccion.State.ToString().Equals("Closed"))
				{
					coneccion.Open();
				}
				OracleCommand cmd = new OracleCommand();
				cmd.CommandText = "documentodigital.Inserta_CXPDOCFERE";
				cmd.CommandType = CommandType.StoredProcedure;
				cmd.Connection = coneccion;
				cmd.Parameters.Add(new OracleParameter("pCIA", OracleDbType.Varchar2)).Value = pCIA;
				cmd.Parameters.Add(new OracleParameter("pTipoEmisor", OracleDbType.Varchar2)).Value = pTipoEmisor;
				cmd.Parameters.Add(new OracleParameter("pIdEmisor", OracleDbType.Varchar2)).Value = pIdEmisor;
				cmd.Parameters.Add(new OracleParameter("pNomEmisor", OracleDbType.Varchar2)).Value = pNomEmisor;
				cmd.Parameters.Add(new OracleParameter("pComEmisor", OracleDbType.Varchar2)).Value = pComEmisor;
				cmd.Parameters.Add(new OracleParameter("pArchivo", OracleDbType.Varchar2)).Value = pArchivo;
				cmd.Parameters.Add(new OracleParameter("pClaveEmisor", OracleDbType.Varchar2)).Value = pClaveEmisor;
				cmd.Parameters.Add(new OracleParameter("pConseEmisor", OracleDbType.Varchar2)).Value = pConseEmisor;
				cmd.Parameters.Add(new OracleParameter("TotalComprobante", OracleDbType.Decimal)).Value = TotalComprobante;
				cmd.Parameters.Add(new OracleParameter("TotalImpuesto", OracleDbType.Decimal)).Value = TotalImpuesto;
				cmd.Parameters.Add(new OracleParameter("pTipoReceptor", OracleDbType.Varchar2)).Value = pTipoReceptor;
				cmd.Parameters.Add(new OracleParameter("pIdReceptor", OracleDbType.Varchar2)).Value = pIdReceptor;
				cmd.Parameters.Add(new OracleParameter("pArchivopdf", OracleDbType.Varchar2)).Value = pArchivopdf;
				cmd.Parameters.Add(new OracleParameter("pCorrEmisor", OracleDbType.Varchar2)).Value = pCorrEmisor;
				cmd.Parameters.Add(new OracleParameter("pFechaemision", OracleDbType.Varchar2)).Value = pFechaemision.Substring(0, 10);
				cmd.Parameters.Add(new OracleParameter("pERROR", OracleDbType.Varchar2)).Value = ERROR;
				cmd.ExecuteNonQuery();
				return "OK";
			}
			catch (Exception ex)
			{
				return ex.Message;
			}
		}

		public bool insertupdate(string Sql)
		{
			bool result = false;
			OracleTransaction trans = null;
			try
			{
				if (coneccion.State.ToString().Equals("Closed"))
				{
					coneccion.Open();
				}
				trans = coneccion.BeginTransaction();
				command = new OracleCommand(Sql, coneccion);
				command.ExecuteNonQuery();
				trans.Commit();
				command.Dispose();
				command = null;
				trans.Dispose();
				trans = null;
			}
			catch (Exception)
			{
				trans.Rollback();
				command.Dispose();
				command = null;
				trans.Dispose();
				trans = null;
				return false;
			}
			return result;
		}
	}
}
