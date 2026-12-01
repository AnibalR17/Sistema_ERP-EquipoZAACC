using Microsoft.Data.SqlClient;
using System.Data;
using System.Text.RegularExpressions;

namespace Sistema_ERP;
internal static class BuscarContenidoValidacion
{
    internal static void Validar(string texto, int? tienda)
    {
        ValidacionDatos.Longitud(texto, 150, "La búsqueda");
        if (tienda is <= 0) throw new ArgumentException("Selecciona una tienda válida.");
    }

    internal static void Detalle(int id)
    {
        if (!ValidacionDatos.IdValido(id)) throw new ArgumentException("Selecciona un registro para ver su detalle.");
    }
}

internal static class CambiarTemaValidacion
{
    internal static void Validar(TemaVisual tema)
    {
        if (!Enum.IsDefined(tema)) throw new ArgumentOutOfRangeException(nameof(tema));
    }
}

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

internal static class ConsultarHistorialValidacion
{
    internal static void Fechas(DateTime? desde, DateTime? hasta)
    {
        if (desde?.Date > hasta?.Date) throw new ArgumentException("La fecha desde no puede ser posterior a la fecha hasta.");
        if (hasta?.Date == DateTime.MaxValue.Date) throw new ArgumentException("Selecciona una fecha final anterior al 31/12/9999.");
    }

    internal static void Compras(string estado, DateTime? desde, DateTime? hasta)
    {
        if (estado.Length > 0 && estado is not ("BORRADOR" or "CONFIRMADA" or "ANULADA")) throw new ArgumentException("Selecciona un estado de compra válido.");
        Fechas(desde, hasta);
    }
}

internal sealed class ErrorCampoValidacion(string campo, string mensaje) : ArgumentException(mensaje)
{
    internal string Campo { get; } = campo;

    internal static void Comprobar(string campo, Action validacion)
    {
        try { validacion(); }
        catch (ArgumentException ex) { throw new ErrorCampoValidacion(campo, ex.Message); }
    }
}

internal static class ExportarCatalogoValidacion
{
    internal static void Validar(int filas)
    {
        if (filas == 0) throw new ArgumentException("No hay productos para exportar con los filtros actuales.");
    }
}

internal static class ExportarReciboValidacion
{
    internal static void Validar(string contenido)
    {
        ValidacionDatos.Obligatorio(contenido, "El contenido del recibo");
    }
}

internal static class GuardarCaiValidacion
{
    internal static void VersionActual(DataTable anterior, byte[]? version)
    {
        if (anterior.Rows.Count > 1 || !ValidacionDatos.MismaVersion(anterior.Rows.Count == 0 ? null : (byte[])anterior.Rows[0][0], version))
            throw new InvalidOperationException("El CAI cambió en otra ventana. Actualiza la configuración antes de guardar.");
    }
    internal static int Tienda(int? tienda) => tienda ?? throw new ArgumentException("Selecciona una tienda.");

    internal static string? Normalizar(string? cai)
    {
        string valor = Regex.Replace(cai ?? "", @"\s", "").ToUpperInvariant();
        if (valor.Length == 0) return null;
        ValidacionDatos.NoSoloCeros(valor, "CAI");
        if (Regex.IsMatch(valor, "^[A-Z0-9]{32}$")) valor = string.Join("-", Enumerable.Range(0, 5).Select(i => valor.Substring(i * 6, 6)).Append(valor[30..]));
        if (!Regex.IsMatch(valor, "^[A-Z0-9]{6}(?:-[A-Z0-9]{6}){4}-[A-Z0-9]{2}$"))
            throw new ArgumentException("Introduce el CAI autorizado con formato XXXXXX-XXXXXX-XXXXXX-XXXXXX-XXXXXX-XX (37 caracteres).");
        return valor;
    }
}

internal static class SeleccionarOpcionValidacion
{
    internal static int Validar(string texto, IReadOnlyList<string> opciones, int actual)
    {
        bool Coincide(string opcion) => string.Equals(opcion, texto, StringComparison.CurrentCultureIgnoreCase);
        if (actual >= 0 && actual < opciones.Count && Coincide(opciones[actual])) return actual;
        for (int i = 0; i < opciones.Count; i++) if (Coincide(opciones[i])) return i;
        if (texto.Length == 0) return -1;
        throw new ArgumentException("Selecciona una opción existente de la lista. Puedes escribir para buscarla.");
    }
}
