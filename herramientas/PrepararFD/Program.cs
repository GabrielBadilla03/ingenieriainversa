using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

// Solamente se leen entradas del manifiesto. No se ejecuta ni carga el ensamblado
// como código. Los nombres de destino proceden del manifiesto incluido al compilar.
if (args.Length != 1 || !Directory.Exists("Servicio") || !File.Exists(".gitignore"))
{
    Console.Error.WriteLine("Desde la raíz del repositorio, ejecute dotnet run --project herramientas/PrepararFD -- RUTA_A_FD.zip");
    return 2;
}

try
{
    var lista = LeerManifiesto();
    using var zip = ZipFile.OpenRead(args[0]);
    var exe = lista.Single(f => f.Carpeta == "origen");
    using var memoria = new MemoryStream(Leer(zip, exe), writable: false);
    using var pe = new PEReader(memoria);
    var metadatos = pe.GetMetadataReader();
    var seccion = pe.GetSectionData(pe.PEHeaders.CorHeader!.ResourcesDirectory.RelativeVirtualAddress);
    var recursos = metadatos.ManifestResources.Select(metadatos.GetManifestResource)
        .Where(r => r.Implementation.IsNil)
        .ToDictionary(r => metadatos.GetString(r.Name), StringComparer.Ordinal);

    // Validar el conjunto antes de escribir. Una segunda ejecución conserva
    // los archivos idénticos y se detiene si detecta una modificación local.
    var pendientes = new List<(string Ruta, byte[] Datos)>();
    foreach (var archivo in lista.Where(a => a.Carpeta != "origen"))
    {
        byte[] datos;
        if (archivo.Carpeta == "Incrustados")
        {
            var r = recursos[archivo.Nombre];
            var lector = seccion.GetReader(checked((int)r.Offset), checked(archivo.Bytes + 4));
            if (lector.ReadInt32() != archivo.Bytes)
                throw new InvalidDataException($"Tamaño inesperado en {archivo.Nombre}.");
            datos = lector.ReadBytes(archivo.Bytes);
            Validar(archivo, datos);
        }
        else
        {
            datos = Leer(zip, archivo);
        }

        var destino = Path.Combine("privado", archivo.Carpeta, archivo.Nombre);
        if (File.Exists(destino))
        {
            if (!datos.AsSpan().SequenceEqual(File.ReadAllBytes(destino)))
                throw new IOException($"Se conserva el archivo local diferente {destino}. Muévalo antes de repetir la importación.");
        }
        else pendientes.Add((destino, datos));
    }

    foreach (var (ruta, datos) in pendientes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        using var fs = new FileStream(ruta, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        fs.Write(datos);
    }
    Console.WriteLine($"Verificados {lista.Count - 1} archivos. Nuevos en privado/ = {pendientes.Count}.");
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine($"Importación interrumpida. {error.Message}");
    return 1;
}

static List<Archivo> LeerManifiesto()
{
    using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FD.archivos")!;
    using var reader = new StreamReader(stream);
    var lista = new List<Archivo>();
    while (reader.ReadLine() is string linea)
    {
        var campos = linea.Split(' ', 3);
        var ruta = campos[2].Split('/');
        if (ruta.Length != 2 || ruta[1].IndexOfAny(new[] { '\\', ':' }) != -1 ||
            ruta[1] is "." or ".." || ruta[0] is not ("origen" or "lib" or "Reportes" or "Incrustados"))
            throw new InvalidDataException("Ruta no permitida en el manifiesto.");
        lista.Add(new Archivo(campos[0], int.Parse(campos[1]), ruta[0], ruta[1]));
    }
    return lista;
}

static byte[] Leer(ZipArchive zip, Archivo f)
{
    var entrada = zip.GetEntry("FD/" + f.Nombre) ?? throw new InvalidDataException($"Falta FD/{f.Nombre}.");
    if (entrada.Length != f.Bytes)
        throw new InvalidDataException($"Tamaño distinto en {f.Nombre}. Revise la versión de FD.zip.");
    using var origen = entrada.Open();
    var datos = new byte[f.Bytes];
    origen.ReadExactly(datos);
    if (origen.ReadByte() != -1) throw new InvalidDataException("Datos adicionales en " + f.Nombre);
    Validar(f, datos);
    return datos;
}

static void Validar(Archivo f, byte[] bytes)
{
    var hash = Convert.ToHexString(SHA256.HashData(bytes));
    if (!StringComparer.OrdinalIgnoreCase.Equals(hash, f.Sha256))
        throw new InvalidDataException($"SHA-256 distinto en {f.Nombre}. Revise la versión de FD.zip.");
}

record Archivo(string Sha256, int Bytes, string Carpeta, string Nombre);
