using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

string raiz = Path.GetFullPath(args.FirstOrDefault() ?? ".");
var errores = new List<string>();
var referencias = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
var declaraciones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
int archivos = 0;
foreach (string archivo in Directory.EnumerateFiles(raiz, "*.cs", SearchOption.AllDirectories))
{
    string relativo = Path.GetRelativePath(raiz, archivo).Replace('\\', '/');
    if (relativo.Split('/').Any(p => p is "Pruebas" or "bin" or "obj" or "artifacts" or ".git")) continue;
    archivos++;
    var root = CSharpSyntaxTree.ParseText(File.ReadAllText(archivo)).GetRoot();
    void Error(SyntaxNode n, string mensaje) => errores.Add($"{relativo}:{n.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: {mensaje}");
    foreach (var nodo in root.DescendantNodes().OfType<ExpressionSyntax>())
    {
        string? texto = nodo switch
        {
            LiteralExpressionSyntax l when l.IsKind(SyntaxKind.StringLiteralExpression) => l.Token.ValueText,
            InterpolatedStringExpressionSyntax i => string.Concat(i.Contents.OfType<InterpolatedStringTextSyntax>().Select(t => t.TextToken.ValueText)),
            _ => null
        };
        if (texto is not null)
        {
            if (Regex.IsMatch(texto, @"(?is)^\s*(?:SELECT|INSERT|UPDATE|DELETE|MERGE|EXEC(?:UTE)?|DECLARE|CREATE|ALTER|DROP|TRUNCATE|WITH)\s+\S"))
                Error(nodo, "SQL incrustado en el código de aplicación.");
            if (Regex.IsMatch(texto, @"\Adbo\.usp_\w+\z")) referencias.Add(texto);
        }
        if (nodo is ObjectCreationExpressionSyntax c && c.Type.ToString() == "SqlCommand" && relativo is not "Datos/Procedimientos.cs" and not "Datos/ScriptsBaseDatos.cs")
            Error(c, "Crear el comando mediante Procedimientos.Crear.");
        if (nodo is ObjectCreationExpressionSyntax a && a.Type.ToString() == "SqlDataAdapter" && a.ArgumentList?.Arguments.Count != 1)
            Error(a, "El adaptador debe recibir un comando de procedimiento almacenado.");
        if (nodo is AssignmentExpressionSyntax asignacion && asignacion.Left.ToString().EndsWith(".CommandText", StringComparison.Ordinal))
            Error(asignacion, "No reasignar CommandText para ejecutar SQL directo.");
        if (nodo is InvocationExpressionSyntax crear && crear.Expression is MemberAccessExpressionSyntax miembro && miembro.Name.Identifier.Text == "CreateCommand")
            Error(crear, "Crear el comando mediante Procedimientos.Crear.");
        if (nodo is InvocationExpressionSyntax llamada && llamada.Expression.ToString() == "ScriptsBaseDatos.Crear" && relativo is not "Datos/PreparacionBaseDatos.cs" and not "Datos/ScriptsBaseDatos.cs")
            Error(llamada, "La ejecución de scripts está reservada a la instalación de la base.");
    }
    if (relativo is "Datos/Procedimientos.cs" or "Datos/ScriptsBaseDatos.cs" && !root.DescendantNodes().OfType<AssignmentExpressionSyntax>().Any(a => a.Left.ToString() == "CommandType" && a.Right.ToString() == "CommandType.StoredProcedure"))
        errores.Add(relativo + ": falta CommandType.StoredProcedure.");
}
foreach (string archivo in new[] { "007_catalogos_procedimientos.sql", "008_operaciones_procedimientos.sql" })
{
    string script = File.ReadAllText(Path.Combine(raiz, "Datos/Migraciones", archivo));
    foreach (Match m in Regex.Matches(script, @"(?i)CREATE OR ALTER PROCEDURE\s+(dbo\.\w+)"))
        if (!declaraciones.Add(m.Groups[1].Value)) errores.Add("Procedimiento duplicado: " + m.Groups[1].Value);
    if (Regex.IsMatch(script, @"(?i)sp_executesql|\bEXEC(?:UTE)?\s*[(@]"))
        errores.Add(archivo + ": las operaciones de negocio deben usar SQL estático dentro del procedimiento.");
}
foreach (string referencia in referencias.Except(declaraciones, StringComparer.OrdinalIgnoreCase))
    errores.Add("El procedimiento referenciado no se instala: " + referencia);
if (errores.Count > 0)
{
    foreach (string error in errores) Console.Error.WriteLine(error);
    return 1;
}
Console.WriteLine($"OK: {archivos} archivos C# de aplicación sin SQL incrustado; {referencias.Count} referencias resueltas en {declaraciones.Count} procedimientos. Comandos y scripts usan StoredProcedure.");
return 0;
