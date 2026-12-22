# Mapa del servicio NAVIUSXMLFECR

[Program.cs](../Servicio/Program.cs) crea el servicio y lo entrega a `ServiceBase.Run`. [ProjectInstaller.cs](../Servicio/ProjectInstaller.cs) declara inicio automático con la cuenta de Windows `LocalService`. El registro del servicio se llama `NAVIUSXMLFECR` en ambas versiones.

Los métodos de esta guía están en [NAVIUSXMLFECR.cs](../Servicio/NAVIUSXMLFECR.cs). Los nombres de los modelos enlazan a la declaración que usa el serializador.

## Qué método revisar para cada comprobante

| Código del consecutivo | Modelo XML | Carga desde Oracle | Campo del reporte externo en GEN_COMPANIA |
| --- | --- | --- | --- |
| 01 | [FacturaElectronica](../Servicio/Modelos/FacturaElectronica.cs) | `LoadValuesToFE` | `REP_FACTURA` |
| 02 | [NotaDebitoElectronica](../Servicio/Modelos/NotaDebitoElectronica.cs) | `LoadValuesToND` | `REP_NOTADEBITO` |
| 03 | [NotaCreditoElectronica](../Servicio/Modelos/NotaCreditoElectronica.cs) | `LoadValuesToNC` | `REP_DEVTIQUETE` si `TipDev=TQ`, en otro caso `REP_NOTACREDITO` |
| 04 | [TiqueteElectronico](../Servicio/Modelos/TiqueteElectronico.cs) | `LoadValuesToTE` | `REP_TIQUETE` |
| 08 | [FacturaElectronicaCompra](../Servicio/Modelos/FacturaElectronicaCompra.cs) | `LoadValuesToFC` | `REP_FACTSIMPLI` |
| 09 | [FacturaElectronicaExportacion](../Servicio/Modelos/FacturaElectronicaExportacion.cs) | `LoadValuesToFEE` | `REP_EXPORTACION` |
| 10 | [ReciboElectronicoPago](../Servicio/Modelos/ReciboElectronicoPago.cs) | `LoadValuesToPE` | No se encontró una llamada a `Load` para el tipo 10 en `generaPDF` |

La consulta obtiene el tipo con `SUBSTR(NumeroConsecutivo, 9, 2)`. El ciclo recorre del 01 al 10, aunque el bloque que construye los comprobantes tiene solo los siete casos anteriores. En exportación, `LoadValuesToFEE` usa internamente `Initialize_DataModels("05")` para crear el objeto que se serializa como 09. La colección de ese comprobante es de tipo `List<LineaDetalle>`.

## Recorrido del documento

```mermaid
flowchart TD
    A["OnStart"] --> B["Cargar compañías y correo"]
    B --> C["Crear tokens por compañía"]
    C --> D["Temporizador de documentos"]
    C --> E["Renovar sesiones cada 230 s"]
    D --> F["Ejecutar y leer pendientes"]
    F --> G["Construir XML y firmar"]
    G --> H["Marcar G e intentar PDF"]
    H --> I{"Firma verificada"}
    I -->|Sí| J["Iniciar POST y marcar E"]
    I -->|No| K["Registrar error"]
    J --> L["Consultar el lote E u O"]
    K --> L
    L --> M["Marcar C y consultar Hacienda"]
    M --> N{"Respuesta"}
    N -->|Mensaje 1| O["Marcar A y evaluar correo"]
    N -->|Mensaje 3| P["Marcar R"]
    N -->|Error HTTP| Q["Volver a P"]
```

El diagrama resume el ciclo y las ramas que cambian el estado. La consulta se hace al terminar el lote de generación. También puede incluir documentos de ciclos anteriores. El paso de un documento a otro estado puede interrumpirse si hay excepciones o respuestas sin XML.

### Entrada y temporizadores

- `OnStart` obtiene las compañías con certificado y las cuentas de respaldo, llama a `CreaTokens` y configura los temporizadores. `Intervalo` se multiplica por 1 000, por lo que un valor de 10 equivale a diez segundos. Conviene usar un entero positivo.
- `CrearXML` invoca `Ejecutar` cuando `enviando` está desactivado. `RefrescaToken` restablece los indicadores de envío y consulta y llama a `refrescar`. La rutina solicita el cierre de sesión y vuelve a crear los tokens.
- `Ejecutar` une dos grupos por tipo con `UNION ALL`. Uno toma hasta 25 registros en P o G con `EXPORTADO='S'` y proyecta N como valor de trabajo. El otro toma hasta 25 en P con `EXPORTADO='N'`. Por tanto, pueden entrar hasta 50 por tipo y ciclo. `generaPDF` vuelve a leer el indicador real.

### XML, firma y PDF

`GenerateXML` serializa el objeto, agrega el espacio de nombres v4.4, carga el certificado indicado por la compañía y llama a `SignXml`. La firma usa FirmaXadesNet. `VerifyXmlFile` comprueba la firma con `SignedXml`. Esta comprobación no valida el XML frente a un esquema XSD.

`generaPDF` consulta los nombres de los archivos externos y genera `output.PNG` con [CodigoQR.cs](../Servicio/Reportes/CodigoQR.cs). El directorio `Reporte` debe permitir leer los reportes y escribir el QR. Verificá los nombres reales en Oracle. Las plantillas externas y las incrustadas pueden tener nombres parecidos y contenido distinto. Tras exportar el PDF el servicio marca `EXPORTADO='S'`.

El tipo 10 llega a `generaPDF` sin una selección explícita de plantilla. Conviene comprobar ese caso en un entorno con Crystal Reports antes de depender del PDF del recibo de pago.

### Envío, consulta y correo

`CreaTokens` obtiene las credenciales por compañía. `TokenCIA` busca el token en memoria. El método llamado `RequestAccessToken` realiza el POST del comprobante en JSON con el XML en Base64. `Consultar` recoge hasta 25 registros de cada tipo en estado E u O y llama a `ConsultaH`, que usa GET y guarda la respuesta en `H<clave>.xml`. `lee_respuesta` interpreta `Mensaje` y `DetalleMensaje`.

Al recibir una aceptación con correo, `Enviar` vuelve a consultar los destinatarios de tipo FE en Oracle y prepara el PDF, el XML y la respuesta. `EnvioContin` y `EnviarConting` intentan usar las cuentas de respaldo en determinadas condiciones de error. El resultado de correo se escribe en `ENVIO_CORREO`, separado del estado fiscal.

## Lectura de estados de VENDOCENCFED

| Estado | Qué indica el código |
| --- | --- |
| P | Candidato a generación o reintento tras una consulta HTTP fallida |
| G | Terminó la llamada a `GenerateXML`. El método puede capturar un error internamente. |
| E | Se inició la operación de envío. La respuesta HTTP puede seguir pendiente. |
| O | La consulta admite este estado de entrada. En la ruta analizada no se encontró quién lo asigna. |
| C | Se inició una consulta a Hacienda. Una excepción o un mensaje sin respuesta XML puede dejarlo aquí. |
| A | Se leyó `Mensaje = 1`. El envío de correo se evalúa después. |
| R | Se leyó `Mensaje = 3`. Revisar el detalle devuelto. |

`actualiza_estado` abre una conexión aparte y actualiza por `CLAVE`. Guarda `MENSAJE_HACIENDA` con un límite de 3 000 caracteres y `ESTADO_HACIENDA` con el indicador recibido.

## Dependencias de Oracle

| Objeto | Responsabilidad observada |
| --- | --- |
| `VENDOCENCFED` | Encabezado, claves, totales, referencias, estados, exportación y correo |
| `VENDOCDETFED` | Líneas, cantidades, descuentos, CABYS, IVA asumido y componentes de surtidos |
| `VENDOCDETIMPFED` | Impuestos por clave y línea, tarifas y exoneraciones |
| `VENDOCMEDIOSPAGO` | Concepto e importe por medio de pago |
| `VENDOCOTRFED` | Textos adicionales, ordenados por línea |
| `GEN_COMPANIA` | Entorno, configuración de firma, cuentas por compañía y nombres de reportes |
| `GEN_CLIENTE` y `GEN_CLIE_CORREOS` | Destinatarios de facturación y nombres para el mensaje |
| `GEN_SENDMAIL` y `CXC_CORREO` | Cuenta SMTP principal y cuentas de respaldo |
| `documentodigital.CodigoActividad` | Código de actividad cuando falta en el encabezado |

[OraConn.cs](../Servicio/Oracle/OraConn.cs) conserva además llamadas a `consecutivoSerie`, `documentodigital.Inserta_CXPDOCFE`, `documentodigital.Inserta_CXPDOCFERE` y `clasifica_cxpfe`. El ciclo principal usa directamente `OracleConnection` y `OracleCommand`. La presencia de estas funciones auxiliares no confirma su ejecución en ese ciclo. La implementación PL/SQL reside fuera del ejecutable.

## Hallazgos de mantenimiento

1. **Nota de débito sin detalle.** `LoadValuesToND` carga `DetalleServicio.LineaDetalle = LDetalle`. En el código intermedio del original, la instrucción `IL_0cf6` escribe el campo de `DetalleServicioType`. `GenerateXML` serializa el objeto `ND`, cuyo campo `ND.DetalleServicio` queda sin asignar. Se preservó la operación original. Las dos últimas [pruebas de modelos](../pruebas/ModelosXml/Program.cs) reproducen la diferencia entre llenar el auxiliar y asignar la lista a la nota. Para corregirla en una revisión funcional, el punto de cambio es la asignación a `ND.DetalleServicio`.
2. **Impuesto asumido y valores nulos.** En factura y tiquete, la edición de septiembre consulta `NVL(IVAASUMIDOEMISOR,0)` y asigna el campo con valores mayores o iguales a cero. Las notas de crédito y débito usan `decimal.Parse` directamente sobre el valor del lector. Un nulo puede interrumpir la carga de líneas. En compra y exportación se asigna el campo si el valor es positivo. [LineaDetalle.cs](../Servicio/Modelos/LineaDetalle.cs) decide la presencia del elemento XML con `HasValue`.
3. **Envío asíncrono.** `RequestAccessToken` y `ConsultaH` devuelven `async void`. La marca E puede escribirse antes de que termine el POST. Para investigar un documento pendiente hay que comparar estado, respuesta y bitácora.
4. **Información en bitácoras.** La versión original imprimía datos de autenticación. Se retiraron esas concatenaciones en el código recuperado. Los mensajes de excepciones y las claves de documento todavía pueden contener datos operativos, por lo que el acceso a la carpeta de registros debe limitarse.

## Claves de configuración que afectan al flujo

Conservá la escritura exacta de las claves de [la plantilla](../Servicio/App.config.example), incluidas `IdentityProviderPord`, `ClientIDPord` y `APISanbox`.

- `OracleConnectionString` controla las conexiones del servicio. `USUARIO`, `PASSWORD` y `SID` se usan también para Crystal Reports.
- `PROD = 'N'` selecciona `IdentityProvider`, `ClientID` y `APISanbox`. El resto sigue la rama de producción. El código concatena los sufijos de autenticación y la clave de consulta con las URL de base.
- `Certificado` es el directorio. El nombre de archivo y el PIN los aporta la fila de la compañía. El importador no extrae certificados.
- `XMLFilesOutputPath` recibe el XML firmado. El correo busca el XML junto al PDF. Para una prueba simple configurá ambos directorios con la misma ruta. Mantené la barra final en las rutas que se concatenan directamente, como `PDF`, `Reporte` y `Certificado`.
- `Ruta_Bitacora` recibe los registros diarios. La cuenta del servicio necesita los permisos correspondientes en los directorios de prueba.
