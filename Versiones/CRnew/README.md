# Diferencias entre las dos compilaciones

El ZIP da al archivo con sufijo `new` la fecha más antigua. Los dos ejecutables declaran la misma versión de ensamblado, 1.0.0.0. La configuración `CRnew` sirve para comparar el comportamiento de agosto con el de septiembre.

| Ejecutable en FD.zip | Fecha de la entrada | Configuración de la solución |
| --- | --- | --- |
| `NAVIUSXMLGeneratorServiceCR.exe` | 8 de septiembre de 2025 | `Debug` o `Release` |
| `NAVIUSXMLGeneratorServiceCRnew.exe` | 28 de agosto de 2025 | `CRnew` |

El PDB del servicio coincide por identificador de depuración con la edición de septiembre. Para comparar ambas compilaciones se descompilaron también sin símbolos y con las mismas referencias. Solo cambiaron dos archivos C# y los seis recursos resultaron idénticos. En esta carpeta se conservan esos dos archivos de agosto. Los otros 54 se comparten con la versión principal. Los nombres locales como `text4` en la variante se deben a la falta de símbolos coincidentes.

## Cambios que introdujo la edición de septiembre

| Área | Qué cambió frente a agosto |
| --- | --- |
| Exoneraciones | `ExoneracionType` especifica el orden de diez elementos XML. En factura y tiquete se leen `EXONERA_ARTICULO` y `EXONERA_INCISO` cuando tienen valor. |
| Detalles de factura y tiquete | Las consultas de líneas y surtidos convierten a cero con `NVL` valores nulos de `BASEIMPONIBLE`, `IVACOBRADOFABRICA` e `IVAASUMIDOEMISOR`. |
| Resumen de impuestos | En esos dos comprobantes se calcula `SUM(NVL(MONTO,0)-NVL(EXONERA_MONTOIMP,0))`. En agosto se usaba `SUM(MONTO-EXONERA_MONTOIMP)`. |
| Notas de crédito | Para `NCG` o `DCR`, el valor local de copias pasa a cero con plazo 0 o 1. En agosto se comprobaba solo el plazo 0. Esto no demuestra que se envíe una orden a la impresora. |
| Diagnóstico | Se agregaron mensajes durante el arranque, la autenticación y la lectura de impuestos. Las copias recuperadas omiten los valores sensibles de los registros. |

Las dos configuraciones producen un archivo llamado `NAVIUSXMLGeneratorServiceCR.exe` en directorios distintos. Usan el mismo nombre de servicio de Windows. La selección de una configuración no modifica la base de datos ni inicia el servicio.
