using Microsoft.Data.SqlClient;

namespace Sistema_ERP;

internal static class ConfigurarConexionValidacion
{
    internal static void Validar(SqlConnectionStringBuilder destino)
    {
        if (string.IsNullOrWhiteSpace(destino.DataSource))
            throw new InvalidOperationException("Escribe el servidor o la instancia de SQL Server.");
        string baseDatos = destino.InitialCatalog.Trim();
        if (baseDatos.Length == 0)
            throw new InvalidOperationException("Escribe el nombre de la base de datos del ERP.");
        if (baseDatos.Length > 128 || new[] { "master", "model", "msdb", "tempdb" }.Contains(baseDatos, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("El nombre debe ser una base de datos del ERP, no una base del sistema.");
        if (!destino.IntegratedSecurity)
        {
            if (string.IsNullOrWhiteSpace(destino.UserID)) throw new InvalidOperationException("Escribe el usuario de SQL Server.");
            if (string.IsNullOrEmpty(destino.Password)) throw new InvalidOperationException("Escribe la contraseña de SQL Server.");
        }
    }
}
