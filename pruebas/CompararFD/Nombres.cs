using System.Collections.Immutable;
using System.Reflection.Metadata;

// Los índices de tipos varían al recompilar. Se comparan nombres y firmas resueltas.
sealed class Nombres : ISignatureTypeProvider<string, object?>
{
    static string Completo(MetadataReader md, StringHandle ns, StringHandle nombre)
        => ns.IsNil ? md.GetString(nombre) : md.GetString(ns) + "." + md.GetString(nombre);

    public string GetTypeFromDefinition(MetadataReader md, TypeDefinitionHandle h, byte kind = 0)
    {
        var tipo = md.GetTypeDefinition(h);
        return tipo.IsNested ? GetTypeFromDefinition(md, tipo.GetDeclaringType()) + "+" + md.GetString(tipo.Name)
            : Completo(md, tipo.Namespace, tipo.Name);
    }

    public string GetTypeFromReference(MetadataReader md, TypeReferenceHandle h, byte kind = 0)
    {
        var t = md.GetTypeReference(h);
        return t.ResolutionScope.Kind == HandleKind.TypeReference
            ? GetTypeFromReference(md, (TypeReferenceHandle)t.ResolutionScope) + "+" + md.GetString(t.Name)
            : Completo(md, t.Namespace, t.Name);
    }

    public string GetTypeFromSpecification(MetadataReader md, object? contexto, TypeSpecificationHandle h, byte kind)
        => md.GetTypeSpecification(h).DecodeSignature(this, contexto);
    public string GetArrayType(string tipo, ArrayShape forma) => tipo + "[" + new string(',', forma.Rank - 1) + "]";
    public string GetSZArrayType(string tipo) => tipo + "[]";
    public string GetByReferenceType(string tipo) => tipo + "&";
    public string GetPointerType(string tipo) => tipo + "*";
    public string GetPinnedType(string tipo) => tipo + " pinned";
    public string GetPrimitiveType(PrimitiveTypeCode tipo) => tipo.ToString();
    public string GetGenericInstantiation(string tipo, ImmutableArray<string> args) => tipo + "<" + string.Join(",", args) + ">";
    public string GetGenericMethodParameter(object? contexto, int i) => "!!" + i;
    public string GetGenericTypeParameter(object? contexto, int i) => "!" + i;
    public string GetModifiedType(string modificador, string tipo, bool requerido) => $"{modificador}/{requerido}/{tipo}";
    public string GetFunctionPointerType(MethodSignature<string> firma) => "fn" + Firma(firma);
    public static string Firma(MethodSignature<string> firma) =>
        $"({string.Join(",", firma.ParameterTypes)}) -> {firma.ReturnType}";
}
