# Ingeniería inversa de NAVIUSXMLGeneratorServiceCR

Servicio de Windows para la facturación electrónica de Costa Rica. El proyecto recuperado en C# consulta Oracle, genera comprobantes XML v4.4, firma los documentos, exporta PDF con Crystal Reports, se comunica con Hacienda y envía correos.

**Para modificar la lógica, empezá por [NAVIUSXMLFECR.cs](Servicio/NAVIUSXMLFECR.cs).** El [mapa del servicio](docs/Servicio.md) relaciona cada comprobante con su método, sus tablas y los estados que actualiza.

## Abrir y compilar

La solución apunta a **.NET Framework 4.6.2 y x64**. El importador y las pruebas independientes usan el SDK de .NET 8. Conservá el archivo original `FD.zip` fuera del repositorio. En una terminal de PowerShell, desde la raíz de la rama `chat`, ajustá la ruta del ZIP y ejecutá lo siguiente.

```powershell
$fd = "C:\Descargas\FD.zip"
dotnet run --project herramientas/PrepararFD -- "$fd"
dotnet build NAVIUSXMLGeneratorServiceCR.sln -c Release
```

Luego podés abrir [NAVIUSXMLGeneratorServiceCR.sln](NAVIUSXMLGeneratorServiceCR.sln) en Visual Studio con desarrollo de escritorio .NET y elegir `Release | x64`. La salida es `Servicio/bin/x64/Release/net462/NAVIUSXMLGeneratorServiceCR.exe`. Se trata de un servicio de Windows. La compilación y las pruebas de este repositorio no lo instalan ni lo inician.

| Configuración | Fuente recuperada | Uso |
| --- | --- | --- |
| `Release` y `Debug` | `NAVIUSXMLGeneratorServiceCR.exe`, 8 de septiembre de 2025 | Versión principal, con símbolos coincidentes |
| `CRnew` | `NAVIUSXMLGeneratorServiceCRnew.exe`, 28 de agosto de 2025 | [Comparar la edición anterior](Versiones/CRnew/README.md) |

Las fechas corresponden a las entradas del ZIP. La versión denominada `new` es la anterior según esas fechas. Ambas declaran la versión de ensamblado 1.0.0.0.

## Archivos que se mantienen fuera de Git

[PrepararFD](herramientas/PrepararFD/Program.cs) comprueba los tamaños y los valores SHA-256 del [manifiesto](herramientas/PrepararFD/archivos.sha256). Lee los recursos del ejecutable como datos. Si encuentra una copia local modificada, se detiene y la conserva.

| Directorio local | Contenido |
| --- | --- |
| `privado/lib/` | 22 DLL del paquete original |
| `privado/Incrustados/` | Cuatro reportes y dos archivos de recursos que se incorporan al compilar |
| `privado/Reportes/` | 14 archivos externos de Crystal Reports y seis imágenes de la instalación |

El ZIP original contiene información sensible. El importador excluye certificados, archivos de configuración, credenciales, bitácoras, ejecutables y símbolos de depuración de la salida. Mantené `privado/`, `bin/`, `obj/` y cualquier paquete de instalación fuera de Git.

El proyecto usa [App.config.example](Servicio/App.config.example), con 47 claves y valores de prueba o vacíos. Si necesitás configuración local, copiá la plantilla a `privado/App.config` y editá únicamente esa copia. El proceso de compilación toma el archivo privado si existe. Al quitarlo y recompilar vuelve a copiar la plantilla.

## Pruebas reproducibles

La primera orden solo necesita el SDK y las fuentes de los modelos. Las comparaciones siguientes usan el ZIP original y los ejecutables recompilados en cada configuración.

```powershell
dotnet run --project pruebas/ModelosXml
dotnet run --project pruebas/CompararFD -- "$fd" Release
dotnet build NAVIUSXMLGeneratorServiceCR.sln -c CRnew
dotnet run --project pruebas/CompararFD -- "$fd" CRnew
```

Se verificaron las tres configuraciones con el SDK 8.0.428. Cada compilación limpia terminó con cero errores y dos avisos, `CS0169` y `CS0414`. Se conservaron los campos privados `_apiClient` y `vEstado` porque pertenecen al ensamblado original. Las 13 comprobaciones de serialización pasaron con datos sintéticos. Incluyen el caso en que la nota de débito se queda sin detalle.

[CompararFD](pruebas/CompararFD/Program.cs) compara metadatos sin ejecutar los servicios. El resultado coincidió con el original correspondiente en cada grupo.

| Elementos comparados | Principal | CRnew |
| --- | ---: | ---: |
| Tipos de aplicación | 59 | 59 |
| Firmas de métodos, constructores y accesores | 388 | 388 |
| Campos, incluidos los de respaldo de propiedades | 416 | 416 |
| Propiedades | 139 | 139 |
| Atributos de serialización XML y JSON | 171 | 161 |
| Literales distintos que comienzan con una instrucción SQL | 32 | 28 |
| Referencias de ensamblado | 20 | 20 |
| Recursos idénticos por SHA-256 | 6 | 6 |

La comparación de literales abarca el inicio de las cadenas SQL. Hay consultas que se completan concatenando otros fragmentos en ejecución. La coincidencia estructural no demuestra equivalencia funcional, aceptación fiscal ni igualdad binaria.

## Antes de una prueba de integración

- El primer proceso de restauración descarga las referencias de .NET Framework desde NuGet. Para Oracle se admite una copia propia de `Oracle.DataAccess.dll` en `privado/lib/`. En su ausencia se usa `odp.net.x64` 112.3.20 solo como referencia de compilación. El ensamblado esperado es `Oracle.DataAccess` 4.112.3.0 de 64 bits.
- El servidor Windows necesita el cliente Oracle x64 con ODP.NET no administrado y el entorno de ejecución de Crystal Reports compatible con los ensamblados 13.0.3500.0. Revisá la referencia de Crystal a `log4net` 1.2.10.0 con token `692fbea5521e1304`. Esa DLL no estaba en el ZIP.
- Usá una base de pruebas, cuentas de prueba, certificados de prueba y un destino de correo controlado. Revisá `GEN_COMPANIA.PROD` antes de iniciar el servicio. Solo el valor `N` elige las rutas de pruebas.
- No se validaron la instalación en Windows, la conexión real con Oracle, la firma con un certificado, la exportación con Crystal Reports ni los intercambios con Hacienda y SMTP.

## Alcance de la recuperación

Se reconstruyeron 56 archivos C# de la aplicación, la solución y el proyecto. Se utilizó ILSpyCmd 9.1.0.7988 con las referencias de la aplicación. El PDB aportó nombres locales en la edición principal. Se conservaron los espacios de nombres, los modelos y las reglas observadas. Los comentarios originales, la estructura exacta de la solución y todos los nombres locales no se pueden deducir por completo. Las bibliotecas de terceros se tratan como dependencias.

Los cambios deliberados frente a la descompilación abarcan la plantilla local, la eliminación de datos sensibles de varios mensajes de bitácora, el uso de `ConfigurationManager.AppSettings` en dos lecturas, la eliminación de asignaciones locales sin uso y la anotación de una rama inalcanzable de exportación. La plantilla declara 4.6.2, el destino que figura en el ejecutable y los símbolos. El archivo de configuración entregado declaraba 4.5.2.

**Hallazgo para revisar antes de operar.** El ejecutable principal original registra la conexión de Oracle, el usuario y la contraseña de Hacienda y los tokens. Revisá el acceso a los registros históricos y rotá las credenciales expuestas. La copia recuperada omite esos valores. El [mapa del servicio](docs/Servicio.md) detalla además el problema de la nota de débito y otros puntos que requieren validación.
