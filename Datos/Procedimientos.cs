using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace Sistema_ERP;

internal static class Procedimientos
{
    internal static SqlCommand Crear(string nombre, SqlConnection conexion, SqlTransaction? transaccion = null)
    {
        if (!Regex.IsMatch(nombre, @"\Adbo\.usp_[A-Za-z0-9_]+\z", RegexOptions.CultureInvariant))
            throw new ArgumentException("Se requiere el nombre de un procedimiento almacenado del ERP.", nameof(nombre));
        return new SqlCommand(nombre, conexion, transaccion) { CommandType = CommandType.StoredProcedure };
    }

    internal static SqlDataAdapter Adaptador(string nombre, SqlConnection conexion)
        => new(Crear(nombre, conexion));
}
