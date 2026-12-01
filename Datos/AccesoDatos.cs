using System.Data;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;

namespace Sistema_ERP
{
    internal sealed record AccesoUsuario(int Id, string Nombre, string Roles, bool CambiarClave, byte[] Version, long? Sesion);
    internal sealed record ResultadoAcceso(AccesoUsuario? Usuario, string? Error)
    {
        internal static ResultadoAcceso Rechazado(string mensaje) => new(null, mensaje);
    }

    internal static class AccesoDatos
    {
        private static readonly string hashSimulado = ClaveSegura.Crear(Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)));

        internal static ResultadoAcceso Ingresar(string usuario, string clave)
        {
            usuario = usuario.Trim();
            if (!IniciarSesionValidacion.Credenciales(usuario, clave))
                return ResultadoAcceso.Rechazado("Introduce un usuario y una contraseña válidos.");
            using var conexion = Conexion.AbrirConexion();
            using var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
            CrearAdministradorTemporal(conexion, transaccion);
            using var consultar = Procedimientos.Crear("dbo.usp_Acceso_Ingresar", conexion, transaccion);
            consultar.Parameters.Add("@usuario", SqlDbType.NVarChar, 50).Value = usuario;
            int? id = null;
            string nombre = "", hash = hashSimulado;
            bool activo = false, cambiar = false;
            byte[] version = [];
            DateTime? bloqueo = null;
            using (var lector = consultar.ExecuteReader())
            {
                if (lector.Read())
                {
                    id = lector.GetInt32(0); nombre = lector.GetString(1); hash = lector.GetString(2);
                    activo = lector.GetBoolean(3) && lector.GetBoolean(4);
                    bloqueo = lector.IsDBNull(5) ? null : lector.GetDateTime(5);
                    cambiar = lector.GetBoolean(6); version = (byte[])lector[7];
                }
            }
            bool correcta = ClaveSegura.Verificar(clave, hash);
            using var reloj = Procedimientos.Crear("dbo.usp_Acceso_Ingresar_2", conexion, transaccion);
            DateTime ahora = (DateTime)reloj.ExecuteScalar()!;
            string resultado = !id.HasValue || !correcta ? "INVALIDO" : !activo ? "INACTIVO" : bloqueo > ahora ? "BLOQUEADO" : "EXITOSO";
            if (id.HasValue && activo && bloqueo > ahora) resultado = "BLOQUEADO";
            if (id.HasValue && activo && resultado == "INVALIDO")
            {
                using var fallo = Procedimientos.Crear("dbo.usp_Acceso_Ingresar_3", conexion, transaccion);
                fallo.Parameters.Add("@id", SqlDbType.Int).Value = id.Value;
                fallo.ExecuteNonQuery();
            }
            using var evento = Procedimientos.Crear("dbo.usp_Acceso_Ingresar_4", conexion, transaccion);
            evento.Parameters.Add("@id", SqlDbType.Int).Value = (object?)id ?? DBNull.Value;
            evento.Parameters.Add("@usuario", SqlDbType.NVarChar, 50).Value = usuario;
            evento.Parameters.Add("@resultado", SqlDbType.VarChar, 30).Value = resultado;
            evento.Parameters.Add("@equipo", SqlDbType.NVarChar, 150).Value = Environment.MachineName;
            evento.ExecuteNonQuery();
            if (resultado != "EXITOSO")
            {
                transaccion.Commit();
                return ResultadoAcceso.Rechazado(resultado == "BLOQUEADO"
                    ? "La cuenta está bloqueada temporalmente. Espera 15 minutos antes de volver a intentarlo."
                    : "Usuario o contraseña incorrectos, o cuenta no disponible. Revisa tus datos e inténtalo de nuevo.");
            }
            long? sesion = null;
            string roles;
            using (var consultarRoles = Procedimientos.Crear("dbo.usp_Acceso_Ingresar_5", conexion, transaccion))
            {
                consultarRoles.Parameters.Add("@id", SqlDbType.Int).Value = id!.Value;
                using var lector = consultarRoles.ExecuteReader();
                var nombres = new List<string>();
                while (lector.Read()) nombres.Add(lector.GetString(0));
                roles = nombres.Count == 0 ? "Sin roles asignados" : string.Join(", ", nombres);
            }
            if (!cambiar)
            {
                using var crear = Procedimientos.Crear("dbo.usp_Acceso_Ingresar_6", conexion, transaccion);
                crear.Parameters.Add("@id", SqlDbType.Int).Value = id!.Value;
                crear.Parameters.Add("@token", SqlDbType.Binary, 32).Value = SHA256.HashData(RandomNumberGenerator.GetBytes(32));
                crear.Parameters.Add("@equipo", SqlDbType.NVarChar, 150).Value = Environment.MachineName;
                sesion = Convert.ToInt64(crear.ExecuteScalar());
            }
            transaccion.Commit();
            return new ResultadoAcceso(new AccesoUsuario(id!.Value, nombre, roles, cambiar, version, sesion), null);
        }

        internal static ResultadoAcceso IngresarConPasskey(string usuario, IntPtr propietario)
            => Passkeys.Ingresar(usuario, propietario);

        private static void CrearAdministradorTemporal(SqlConnection conexion, SqlTransaction transaccion)
        {
            using var comprobar = Procedimientos.Crear("dbo.usp_Acceso_CrearAdministradorTemporal", conexion, transaccion);
            if (Convert.ToInt32(comprobar.ExecuteScalar()) != 0) return;

            using var crear = Procedimientos.Crear("dbo.usp_Acceso_CrearAdministradorTemporal_2", conexion, transaccion);
            crear.Parameters.Add("@hash", SqlDbType.NVarChar, 512).Value = ClaveSegura.CrearTemporalAdministrador();
            crear.ExecuteNonQuery();
        }

        internal static void CambiarClave(AccesoUsuario acceso, string anterior, string nueva)
        {
            CambiarClaveValidacion.Validar(acceso.CambiarClave, anterior, nueva);
            string hash = ClaveSegura.Crear(nueva);
            using var conexion = Conexion.AbrirConexion();
            using var comando = Procedimientos.Crear("dbo.usp_Acceso_CambiarClave", conexion);
            comando.Parameters.Add("@hash", SqlDbType.NVarChar, 512).Value = hash;
            comando.Parameters.Add("@id", SqlDbType.Int).Value = acceso.Id;
            comando.Parameters.Add("@version", SqlDbType.Timestamp, 8).Value = acceso.Version;
            CambiarClaveValidacion.CuentaActualizada(Convert.ToInt32(comando.ExecuteScalar()));
        }

        internal static bool Vigente(AccesoUsuario acceso)
        {
            using var conexion = Conexion.AbrirConexion();
            using var comando = Procedimientos.Crear("dbo.usp_Acceso_Vigente", conexion);
            comando.Parameters.Add("@sesion", SqlDbType.BigInt).Value = (object?)acceso.Sesion ?? DBNull.Value;
            comando.Parameters.Add("@id", SqlDbType.Int).Value = acceso.Id;
            return Convert.ToInt32(comando.ExecuteScalar()) == 1;
        }

        internal static void Cerrar(AccesoUsuario acceso)
        {
            using var conexion = Conexion.AbrirConexion();
            using var comando = Procedimientos.Crear("dbo.usp_Acceso_Cerrar", conexion);
            comando.Parameters.Add("@sesion", SqlDbType.BigInt).Value = (object?)acceso.Sesion ?? DBNull.Value;
            comando.Parameters.Add("@id", SqlDbType.Int).Value = acceso.Id;
            comando.ExecuteNonQuery();
        }
    }
}
