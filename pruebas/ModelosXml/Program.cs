using System.Xml.Linq;
using System.Xml.Serialization;
using NAVIUSXMLGeneratorService;

// Pruebas de estructura de los modelos. No se inicia el servicio ni se necesitan credenciales.
static XElement Serializar(object comprobante)
{
    var documento = new XDocument();
    using (var salida = documento.CreateWriter())
        new XmlSerializer(comprobante.GetType()).Serialize(salida, comprobante);
    return documento.Root;
}

int total = 0;
void Verificar(bool condicion, string caso)
{
    if (!condicion) throw new InvalidOperationException(caso);
    Console.WriteLine($"OK  {caso}");
    total++;
}

var detalle = new List<LineaDetalle> {
    new LineaDetalle {
        NumeroLinea = 1, Detalle = "Prueba <A> & B", Cantidad = 2, PrecioUnitario = 12.5m,
        MontoTotal = 25, SubTotal = 25, MontoTotalLinea = 25,
        Impuesto = new Impuesto {
            Codigo = "01", Monto = 0, Exoneracion = new ExoneracionType {
                TipoDocumentoEX1 = "01", NumeroDocumento = "PRUEBA", Articulo = "2", Inciso = "A",
                NombreInstitucion = "Ejemplo", TarifaExonerada = 13, MontoExoneracion = 3.25m
            }
        }
    }
};
object[] documentos = {
    new FacturaElectronica { DetalleServicio = detalle },
    new NotaDebitoElectronica { DetalleServicio = detalle },
    new NotaCreditoElectronica { DetalleServicio = detalle },
    new TiqueteElectronico { DetalleServicio = detalle },
    new FacturaElectronicaCompra { DetalleServicio = detalle },
    new FacturaElectronicaExportacion { DetalleServicio = detalle },
    new ReciboElectronicoPago {
        DetalleServicio = new() { new LineaDetallePago { NumeroLinea = 1, MontoTotalLinea = 25 } }
    }
};
foreach (var doc in documentos)
{
    var xml = Serializar(doc);
    var linea = xml.Element("DetalleServicio")?.Elements("LineaDetalle").Single();
    Verificar(xml.Name == doc.GetType().Name && (int?)linea?.Element("NumeroLinea") == 1
        && (decimal?)linea?.Element("MontoTotalLinea") == 25m, doc.GetType().Name);
}

var factura = Serializar(documentos[0]);
var primera = factura.Descendants("LineaDetalle").Single();
Verificar(primera.Element("Detalle")?.Value == "Prueba <A> & B", "Texto del detalle");
var campos = primera.Descendants("Exoneracion").Single().Elements().Select(e => e.Name.LocalName);
Verificar(campos.SequenceEqual(new[] { "TipoDocumentoEX1", "NumeroDocumento", "Articulo",
    "Inciso", "NombreInstitucion", "TarifaExonerada", "MontoExoneracion" }), "Orden de Exoneracion");
Verificar(primera.Element("ImpuestoAsumidoEmisorFabrica") == null, "Impuesto opcional ausente");
detalle[0].ImpuestoAsumidoEmisorFabrica = 0m;
detalle[0].ImpuestoNeto = 0m;
var conCero = Serializar(documentos[0]).Descendants("LineaDetalle").Single();
Verificar((decimal?)conCero.Element("ImpuestoAsumidoEmisorFabrica") == 0m
    && conCero.Elements().TakeLast(4).Select(e => e.Name.LocalName)
        .SequenceEqual(new[] { "Impuesto", "ImpuestoAsumidoEmisorFabrica", "ImpuestoNeto", "MontoTotalLinea" }),
    "Cero explícito y orden de impuestos");
// Reproducción de la asignación observada en LoadValuesToND. No invoca Oracle.
// El comprobante del caso general se rellenó directamente, a diferencia de esta ruta.
var auxiliar = new DetalleServicioType { LineaDetalle = detalle };
var nota = new NotaDebitoElectronica { Clave = "PRUEBA" };
Verificar(Serializar(nota).Element("DetalleServicio") == null,
    "Nota de débito sin líneas cuando solo se llena el auxiliar");
nota.DetalleServicio = auxiliar.LineaDetalle;
Verificar(Serializar(nota).Descendants("LineaDetalle").Count() == 1,
    "Nota de débito con líneas asignadas al comprobante");
Console.WriteLine($"{total} comprobaciones correctas.");
