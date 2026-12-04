using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace Sistema_ERP.Datos;

internal static class PreparacionBaseDatos
{
    private const string recursoEsquema = "Sistema_ERP.Setup.Esquema.sql";
    private const string recursoTriggers = "Sistema_ERP.Setup.Triggers.sql";
    private const string recursoBitacora = "Sistema_ERP.Setup.Bitacora.sql";
    private const string recursoPasskeys = "Sistema_ERP.Setup.Passkeys.sql";
    private const string recursoCatalogos = "Sistema_ERP.Setup.Catalogos.sql";
    private const string recursoOperaciones = "Sistema_ERP.Setup.Operaciones.sql";
    private const string versionProcedimientos = "20261203.1";

    internal static bool Asegurar(Action<string> informar)
    {
        using var configuracion = Clases.Conexion.CrearConexion();
        var cadena = new SqlConnectionStringBuilder(configuracion.ConnectionString);
        string baseDatos = cadena.InitialCatalog.Trim();
        if (baseDatos.Length == 0)
            throw new InvalidOperationException("La cadena de conexión debe indicar la base de datos del ERP, por ejemplo Database=EquipoZAACC.");
        if (baseDatos.Length > 128 || new[] { "master", "model", "msdb", "tempdb" }.Contains(baseDatos, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("La cadena de conexión debe apuntar a una base de datos del ERP, no a una base del sistema.");

        cadena.InitialCatalog = "master";
        using var conexion = new SqlConnection(cadena.ConnectionString);
        conexion.Open();

        bool existe = ExisteBase(conexion, baseDatos);
        if (!existe)
        {
            EjecutarRecurso(conexion, recursoEsquema, baseDatos, "esquema de la base de datos", informar);
            conexion.ChangeDatabase(baseDatos);
            AplicarObjetosFaltantes(conexion, baseDatos, informar);
            VerificarPreparacion(conexion);
            return true;
        }

        conexion.ChangeDatabase(baseDatos);
        var estado = LeerEstado(conexion);
        if (estado.objetos == 0)
        {
            EjecutarRecurso(conexion, recursoEsquema, baseDatos, "esquema de la base de datos", informar);
            conexion.ChangeDatabase(baseDatos);
            AplicarObjetosFaltantes(conexion, baseDatos, informar);
            VerificarPreparacion(conexion);
            return true;
        }

        if (!estado.usuario)
            throw new InvalidOperationException($"La base «{baseDatos}» ya contiene objetos, pero no tiene dbo.Usuario. No se ejecutó el esquema para proteger esos datos. Seleccione la base ERP correcta o migre esa base por separado.");
        if (!estado.inventarioTienda || !estado.auditoria)
            throw new InvalidOperationException($"La base «{baseDatos}» tiene un esquema incompleto o anterior. Se requiere dbo.InventarioTienda y dbo.Auditoria; no se modificaron sus datos.");

        bool cambios = AplicarObjetosFaltantes(conexion, baseDatos, informar);
        VerificarPreparacion(conexion);
        return cambios;
    }

    private static bool AplicarProcedimientos(SqlConnection conexion, string baseDatos, Action<string> informar)
    {
        try
        {
            using var version = Procedimientos.Crear("dbo.usp_Sistema_VersionProcedimientos", conexion);
            if (Convert.ToString(version.ExecuteScalar()) == versionProcedimientos)
            {
                using var verificar = Procedimientos.Crear("dbo.usp_Sistema_VerificarProcedimientos", conexion);
                verificar.ExecuteNonQuery();
                return false;
            }
        }
        catch (SqlException ex) when (ex.Number is 2812 or 51001) { }

        using var transaccion = conexion.BeginTransaction();
        EjecutarRecurso(conexion, recursoCatalogos, baseDatos, "procedimientos de catálogos", informar, transaccion);
        EjecutarRecurso(conexion, recursoOperaciones, baseDatos, "procedimientos de operaciones", informar, transaccion);
        using var comprobacion = Procedimientos.Crear("dbo.usp_Sistema_VerificarProcedimientos", conexion, transaccion);
        comprobacion.ExecuteNonQuery();
        transaccion.Commit();
        return true;
    }

    private static void VerificarPreparacion(SqlConnection conexion)
    {
        var estado = LeerEstado(conexion);
        if (!estado.usuario || !estado.inventarioTienda || !estado.auditoria ||
            !estado.triggersNegocio || !estado.bitacora || !estado.passkeys)
            throw new InvalidOperationException("La preparación terminó sin dejar instalados el esquema, los triggers y la tabla de passkeys requeridos.");
    }

    private static bool AplicarObjetosFaltantes(SqlConnection conexion, string baseDatos, Action<string> informar)
    {
        bool cambios = false;
        var estado = LeerEstado(conexion);
        if (!estado.triggersNegocio)
        {
            EjecutarRecurso(conexion, recursoTriggers, baseDatos, "triggers de inventario, ventas y seguridad", informar);
            cambios = true;
            estado = LeerEstado(conexion);
        }
        if (!estado.bitacora)
        {
            EjecutarRecurso(conexion, recursoBitacora, baseDatos, "triggers de bitácora", informar);
            cambios = true;
            estado = LeerEstado(conexion);
        }
        if (!estado.passkeys)
        {
            EjecutarRecurso(conexion, recursoPasskeys, baseDatos, "activación de passkeys", informar);
            cambios = true;
        }
        cambios |= AplicarProcedimientos(conexion, baseDatos, informar);
        return cambios;
    }

    private static bool ExisteBase(SqlConnection conexion, string baseDatos)
    {
        using var comando = ScriptsBaseDatos.Diagnostico("ExisteBase", conexion, baseDatos);
        return Convert.ToInt32(comando.ExecuteScalar()) == 1;
    }

    private static (int objetos, bool usuario, bool inventarioTienda, bool auditoria, bool triggersNegocio,
        bool bitacora, bool passkeys) LeerEstado(SqlConnection conexion)
    {
        using var comando = ScriptsBaseDatos.Diagnostico("Estado", conexion);
        using var lector = comando.ExecuteReader();
        if (!lector.Read()) throw new InvalidOperationException("No se pudo consultar el estado del esquema ERP.");
        return (lector.GetInt32(0), !lector.IsDBNull(1), !lector.IsDBNull(2), !lector.IsDBNull(3),
            lector.GetInt32(4) == 5, lector.GetInt32(5) == 1, lector.GetInt32(6) == 1);
    }

    private static void EjecutarRecurso(SqlConnection conexion, string nombreRecurso, string baseDatos,
        string nombrePaso, Action<string> informar, SqlTransaction? transaccion = null)
    {
        informar($"Aplicando {nombrePaso}…");
        string script = AdaptarBaseDatos(ScriptsBaseDatos.Leer(nombreRecurso), baseDatos);
        string[] lotes = Regex.Split(script, @"(?im)^[ \t]*GO[ \t]*(?:--[^\r\n]*)?\r?$");
        int numeroLote = 0;
        foreach (string lote in lotes)
        {
            if (string.IsNullOrWhiteSpace(lote)) continue;
            numeroLote++;
            try
            {
                if (Regex.IsMatch(lote, @"(?is)^\s*USE\s+"))
                {
                    conexion.ChangeDatabase(baseDatos);
                    continue;
                }
                using var comando = ScriptsBaseDatos.Crear(lote, conexion, transaccion);
                comando.ExecuteNonQuery();
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException($"Falló «{nombrePaso}», lote {numeroLote}: {ex.Message}", ex);
            }
        }
    }

    private static string AdaptarBaseDatos(string script, string baseDatos)
    {
        string literal = baseDatos.Replace("'", "''", StringComparison.Ordinal);
        string identificador = new SqlCommandBuilder().QuoteIdentifier(baseDatos);
        script = script.Replace("DB_ID(N'EquipoZAACC')", $"DB_ID(N'{literal}')", StringComparison.OrdinalIgnoreCase);
        script = script.Replace("[EquipoZAACC]", identificador.Replace("'", "''", StringComparison.Ordinal), StringComparison.OrdinalIgnoreCase);
        return Regex.Replace(script, @"(?im)^([ \t]*USE[ \t]+)EquipoZAACC(?=[ \t]*;?[ \t]*\r?$)",
            match => match.Groups[1].Value + identificador);
    }
}
