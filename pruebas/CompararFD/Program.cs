using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

// Comparación estática. No se utiliza Assembly.Load ni se ejecutan los binarios.
if (args.Length != 2 || args[1] is not ("Release" or "Debug" or "CRnew"))
{
    Console.Error.WriteLine("Desde la raíz ejecute dotnet run --project pruebas/CompararFD -- RUTA_A_FD.zip Release|Debug|CRnew");
    return 2;
}

try
{
    const string nombre = "NAVIUSXMLGeneratorServiceCR";
    var original = "FD/" + nombre + (args[1] == "CRnew" ? "new" : "") + ".exe";
    using var zip = ZipFile.OpenRead(args[0]);
    var entrada = zip.GetEntry(original) ?? throw new FileNotFoundException(original);
    if (entrada.Length > 4 * 1024 * 1024) throw new InvalidDataException("Tamaño de origen inesperado.");
    using var origen = entrada.Open();
    using var memoria = new MemoryStream();
    origen.CopyTo(memoria);
    memoria.Position = 0;
    using var compilado = File.OpenRead(Path.Combine("Servicio", "bin", "x64", args[1], "net462", nombre + ".exe"));
    var previo = Inventario(memoria);
    var nuevo = Inventario(compilado);
    var correcto = true;
    foreach (var (grupo, valores) in previo)
    {
        bool iguales = nuevo[grupo].SetEquals(valores);
        Console.WriteLine($"{(iguales ? "OK" : "DIF")}  {grupo}  {valores.Count} / {nuevo[grupo].Count}");
        if (!iguales)
        {
            correcto = false;
            foreach (var falta in valores.Except(nuevo[grupo]).Take(3)) Console.Error.WriteLine($"  Falta {falta}");
            foreach (var extra in nuevo[grupo].Except(valores).Take(3)) Console.Error.WriteLine($"  Adicional {extra}");
        }
    }
    return correcto ? 0 : 1;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    return 2;
}

static Dictionary<string, HashSet<string>> Inventario(Stream binario)
{
    using var pe = new PEReader(binario, PEStreamOptions.LeaveOpen);
    var md = pe.GetMetadataReader();
    var nombres = new Nombres();
    var datos = new Dictionary<string, HashSet<string>>();
    foreach (var grupo in new[] { "Identidad y arquitectura", "Referencias", "Tipos", "Métodos y accesores",
        "Campos", "Propiedades", "Atributos XML y JSON", "Literales SQL iniciales", "Recursos" })
        datos.Add(grupo, new(StringComparer.Ordinal));

    void Atributos(string miembro, CustomAttributeHandleCollection lista)
    {
        foreach (var h in lista)
        {
            var atributo = md.GetCustomAttribute(h);
            if (atributo.Constructor.Kind != HandleKind.MemberReference) continue;
            var contenedor = md.GetMemberReference((MemberReferenceHandle)atributo.Constructor).Parent;
            if (contenedor.Kind != HandleKind.TypeReference) continue;
            var tipo = nombres.GetTypeFromReference(md, (TypeReferenceHandle)contenedor);
            if (tipo.StartsWith("System.Xml.Serialization.") || tipo.StartsWith("Newtonsoft.Json."))
                datos["Atributos XML y JSON"].Add($"{miembro} {tipo} {Convert.ToHexString(md.GetBlobBytes(atributo.Value))}");
        }
    }

    var a = md.GetAssemblyDefinition();
    datos["Identidad y arquitectura"].Add($"{md.GetString(a.Name)} {a.Version} {pe.PEHeaders.CoffHeader.Machine}");
    foreach (var h in md.AssemblyReferences)
    {
        var r = md.GetAssemblyReference(h);
        datos["Referencias"].Add($"{md.GetString(r.Name)} {r.Version} {Convert.ToHexString(md.GetBlobBytes(r.PublicKeyOrToken))}");
    }
    foreach (var h in md.TypeDefinitions)
    {
        var t = md.GetTypeDefinition(h);
        if (md.GetString(t.Name).StartsWith('<')) continue; // Módulo y tipos auxiliares del compilador.
        var tipo = nombres.GetTypeFromDefinition(md, h);
        datos["Tipos"].Add(tipo);
        Atributos(tipo, t.GetCustomAttributes());
        foreach (var m in t.GetMethods().Select(md.GetMethodDefinition))
            datos["Métodos y accesores"].Add($"{tipo}.{md.GetString(m.Name)}{Nombres.Firma(m.DecodeSignature(nombres,null))}");
        foreach (var f in t.GetFields().Select(md.GetFieldDefinition))
        {
            var campo = $"{tipo}.{md.GetString(f.Name)} {f.DecodeSignature(nombres,null)}";
            datos["Campos"].Add(campo);
            Atributos(campo, f.GetCustomAttributes());
        }
        foreach (var p in t.GetProperties().Select(md.GetPropertyDefinition))
        {
            var propiedad = $"{tipo}.{md.GetString(p.Name)}{Nombres.Firma(p.DecodeSignature(nombres,null))}";
            datos["Propiedades"].Add(propiedad);
            Atributos(propiedad, p.GetCustomAttributes());
        }
    }
    var bloque = pe.GetSectionData(pe.PEHeaders.CorHeader!.ResourcesDirectory.RelativeVirtualAddress);
    foreach (var recurso in md.ManifestResources.Select(md.GetManifestResource))
    {
        if (!recurso.Implementation.IsNil) continue;
        int inicio = checked((int)recurso.Offset);
        var lector = bloque.GetReader(inicio, bloque.Length - inicio);
        var bytes = lector.ReadBytes(lector.ReadInt32());
        datos["Recursos"].Add(md.GetString(recurso.Name) + " " + Convert.ToHexString(SHA256.HashData(bytes)));
    }
    var sql = new Regex(@"^\s*(SELECT|UPDATE|INSERT|DELETE|MERGE)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    for (var h = md.GetNextHandle(default(UserStringHandle)); !h.IsNil; h = md.GetNextHandle(h))
    {
        var texto = md.GetUserString(h);
        if (sql.IsMatch(texto))
            datos["Literales SQL iniciales"].Add(Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(texto))));
    }
    return datos;
}
