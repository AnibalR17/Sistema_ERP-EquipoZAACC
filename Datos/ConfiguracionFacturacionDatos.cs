using System.Data;
using System.Text.RegularExpressions;
using Sistema_ERP.Clases;
using static Sistema_ERP.FlujoVentaDatos;

namespace Sistema_ERP;

internal static class ConfiguracionFacturacionDatos
{
    internal static string? NormalizarCai(string? cai)
    { return GuardarCaiValidacion.Normalizar(cai); }

    internal static DataTable Obtener(int tienda)
    {
        using var cn = Conexion.AbrirConexion(); AutorizacionDatos.Exigir(cn, Modulos.configuracion);
        return Tabla(cn, null, "dbo.usp_ConfiguracionFacturacion_Obtener", ("@tienda", tienda));
    }

    internal static void Guardar(int tienda, string? cai, byte[]? version)
    {
        cai = NormalizarCai(cai);
        using var cn = Conexion.AbrirConexion(); using var tx = cn.BeginTransaction(IsolationLevel.Serializable);
        int usuario = AutorizacionDatos.Exigir(cn, Modulos.configuracion, gestionar: true, transaccion: tx);
        var anterior = Tabla(cn, tx, "dbo.usp_ConfiguracionFacturacion_Guardar", ("@tienda", tienda));
        GuardarCaiValidacion.VersionActual(anterior, version);
        Ejecutar(cn, tx, "dbo.usp_ConfiguracionFacturacion_Guardar_2", ("@tienda", tienda), ("@cai", cai), ("@usuario", usuario));
        tx.Commit();
    }
}
