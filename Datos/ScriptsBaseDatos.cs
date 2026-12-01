using System.Data;
using Microsoft.Data.SqlClient;

namespace Sistema_ERP.Datos;

// Solo preparación y diagnóstico del esquema. Las operaciones de negocio usan Procedimientos.
internal static class ScriptsBaseDatos
{
    internal static string Leer(string recurso)
    {
        using Stream? contenido = typeof(ScriptsBaseDatos).Assembly.GetManifestResourceStream(recurso);
        if (contenido is null) throw new InvalidOperationException($"No se encontró el script integrado {recurso}.");
        using var lector = new StreamReader(contenido, detectEncodingFromByteOrderMarks: true);
        return lector.ReadToEnd();
    }

    internal static SqlCommand Crear(string script, SqlConnection conexion, SqlTransaction? transaccion = null)
    {
        var comando = new SqlCommand("sys.sp_executesql", conexion, transaccion)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 180
        };
        comando.Parameters.Add("@stmt", SqlDbType.NVarChar, -1).Value = script;
        return comando;
    }

    internal static SqlCommand Diagnostico(string recurso, SqlConnection conexion, string? baseDatos = null)
    {
        var comando = Crear(Leer("Sistema_ERP.Setup." + recurso + ".sql"), conexion);
        if (baseDatos is not null)
        {
            comando.Parameters.Add("@params", SqlDbType.NVarChar, -1).Value = "@base nvarchar(128)";
            comando.Parameters.Add("@base", SqlDbType.NVarChar, 128).Value = baseDatos;
        }
        return comando;
    }
}
