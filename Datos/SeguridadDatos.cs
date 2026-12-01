using System.Data;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;

namespace Sistema_ERP
{
    public enum TipoSeguridad { Usuarios, Roles, Permisos }

    public static class SeguridadDatos
    {
        public static DataTable Listar(TipoSeguridad tipo, bool inactivos)
        {
            string procedimiento = tipo switch { TipoSeguridad.Usuarios => "dbo.usp_Seguridad_ListarUsuarios", TipoSeguridad.Roles => "dbo.usp_Seguridad_ListarRoles", TipoSeguridad.Permisos => "dbo.usp_Seguridad_ListarPermisos", _ => throw new ArgumentOutOfRangeException(nameof(tipo)) };
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.seguridad);
            using var adaptador = Procedimientos.Adaptador(procedimiento, conexion);
            adaptador.SelectCommand.Parameters.Add("@inactivos", SqlDbType.Bit).Value = inactivos;
            var resultado = new DataTable();
            adaptador.Fill(resultado);
            return resultado;
        }

        public static DataTable Empleados()
        {
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.seguridad);
            using var adaptador = Procedimientos.Adaptador("dbo.usp_Seguridad_Empleados", conexion);
            var tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        public static DataTable Asignaciones(TipoSeguridad tipo, int? id)
        {
            if (tipo == TipoSeguridad.Permisos) return new DataTable();
            bool usuario = tipo == TipoSeguridad.Usuarios;
            string procedimiento = usuario ? "dbo.usp_Seguridad_AsignacionesUsuarios" : "dbo.usp_Seguridad_AsignacionesRoles";
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.seguridad);
            using var adaptador = Procedimientos.Adaptador(procedimiento, conexion);
            adaptador.SelectCommand.Parameters.Add("@id", SqlDbType.Int).Value = (object?)id ?? DBNull.Value;
            var tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        internal static DataTable CatalogoPermisosParaRol(int? idRol)
        {
            using (var conexion = Conexion.AbrirConexion())
            using (var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable))
            {
                int usuario = AutorizacionDatos.Exigir(conexion, Modulos.seguridad, gestionar: true, transaccion: transaccion);
                foreach (var pantalla in CatalogoPermisos.Pantallas)
                    foreach (var (accion, descripcion) in new[] { ("CONSULTAR", pantalla.Consulta), ("GESTIONAR", pantalla.Gestion) })
                    {
                        using var comando = Procedimientos.Crear("dbo.usp_Seguridad_AsegurarPermiso", conexion, transaccion);
                        comando.Parameters.Add("@modulo", SqlDbType.VarChar, 50).Value = pantalla.Modulo;
                        comando.Parameters.Add("@accion", SqlDbType.VarChar, 30).Value = accion;
                        comando.Parameters.Add("@descripcion", SqlDbType.NVarChar, 300).Value = descripcion;
                        comando.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                        comando.ExecuteNonQuery();
                    }
                transaccion.Commit();
            }
            return Asignaciones(TipoSeguridad.Roles, idRol);
        }

        public static DataTable PermisosPorRol()
        {
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.seguridad);
            using var adaptador = Procedimientos.Adaptador("dbo.usp_Seguridad_PermisosPorRol", conexion);
            var tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        public static int Guardar(TipoSeguridad tipo, int? id, byte[]? version, string primero,
            string segundo, string descripcion, int? empleado, string contrasena, int[] asignaciones)
        {

            primero = primero.Trim(); segundo = segundo.Trim(); descripcion = descripcion.Trim();
            string? hash = null;
            switch (tipo)
            {
                case TipoSeguridad.Usuarios:
                    if (GuardarUsuarioValidacion.Validar(id, primero, empleado, contrasena)) hash = ClaveSegura.Crear(contrasena);
                    break;
                case TipoSeguridad.Roles: GuardarRolValidacion.Validar(primero, segundo, descripcion); break;
                case TipoSeguridad.Permisos: GuardarPermisoValidacion.Validar(primero, segundo, descripcion); break;
            }
            using var conexion = Conexion.AbrirConexion();
            using var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
            AutorizacionDatos.Exigir(conexion, Modulos.seguridad, gestionar: true, transaccion: transaccion);
            if (tipo == TipoSeguridad.Usuarios)
            {
                using var comprobar = Procedimientos.Crear("dbo.usp_Seguridad_Guardar", conexion, transaccion);
                comprobar.Parameters.Add("@empleado", SqlDbType.Int).Value = empleado!.Value;
                comprobar.Parameters.Add("@id", SqlDbType.Int).Value = (object?)id ?? DBNull.Value;
                GuardarUsuarioValidacion.EmpleadoActivo(Convert.ToInt32(comprobar.ExecuteScalar()) == 1);
            }
            using var comando = Procedimientos.Crear(tipo switch { TipoSeguridad.Usuarios => "dbo.usp_Seguridad_GuardarUsuarios", TipoSeguridad.Roles => "dbo.usp_Seguridad_GuardarRoles", TipoSeguridad.Permisos => "dbo.usp_Seguridad_GuardarPermisos", _ => throw new ArgumentOutOfRangeException(nameof(tipo)) }, conexion, transaccion);
            comando.Parameters.Add("@primero", tipo == TipoSeguridad.Usuarios ? SqlDbType.NVarChar : SqlDbType.VarChar, tipo == TipoSeguridad.Roles ? 30 : 50).Value = primero;
            comando.Parameters.Add("@segundo", tipo == TipoSeguridad.Permisos ? SqlDbType.VarChar : SqlDbType.NVarChar, tipo == TipoSeguridad.Roles ? 80 : 30).Value = segundo;
            comando.Parameters.Add("@descripcion", SqlDbType.NVarChar, 300).Value = descripcion;
            comando.Parameters.Add("@empleado", SqlDbType.Int).Value = (object?)empleado ?? DBNull.Value;
            comando.Parameters.Add("@hash", SqlDbType.NVarChar, 512).Value = (object?)hash ?? DBNull.Value;
            comando.Parameters.Add("@id", SqlDbType.Int).Value = (object?)id ?? DBNull.Value;
            comando.Parameters.Add("@version", SqlDbType.Timestamp, 8).Value = (object?)version ?? DBNull.Value;
            int resultado = Convert.ToInt32(comando.ExecuteScalar());
            GuardarRegistroSeguridadValidacion.Resultado(id, resultado);
            int registro = id ?? resultado;
            if (tipo != TipoSeguridad.Permisos) GuardarAsignaciones(conexion, transaccion, tipo, registro, asignaciones);
            transaccion.Commit();
            return registro;
        }

        private static void GuardarAsignaciones(SqlConnection conexion, SqlTransaction transaccion, TipoSeguridad tipo, int id, int[] seleccion)
        {
            bool usuario = tipo == TipoSeguridad.Usuarios;
            string leerProcedimiento = usuario ? "dbo.usp_Seguridad_LeerAsignacionesUsuarios" : "dbo.usp_Seguridad_LeerAsignacionesRoles";
            string guardarProcedimiento = usuario ? "dbo.usp_Seguridad_GuardarAsignacionUsuarios" : "dbo.usp_Seguridad_GuardarAsignacionRoles";
            var seleccionados = seleccion.ToHashSet();
            var existentes = new Dictionary<int, bool>();
            using (var leer = Procedimientos.Crear(leerProcedimiento, conexion, transaccion))
            {
                leer.Parameters.Add("@id", SqlDbType.Int).Value = id;
                using var lector = leer.ExecuteReader();
                while (lector.Read()) existentes.Add(lector.GetInt32(0), lector.GetBoolean(1));
            }
            foreach (int relacionado in existentes.Keys.Union(seleccionados))
            {
                bool activar = seleccionados.Contains(relacionado);
                if (existentes.TryGetValue(relacionado, out bool previo) && previo == activar) continue;
                using var comando = Procedimientos.Crear(guardarProcedimiento, conexion, transaccion);
                comando.Parameters.Add("@id", SqlDbType.Int).Value = id;
                comando.Parameters.Add("@destino", SqlDbType.Int).Value = relacionado;
                comando.Parameters.Add("@activo", SqlDbType.Bit).Value = activar;
                comando.ExecuteNonQuery();
            }
        }

        public static void CambiarEstado(TipoSeguridad tipo, int id, byte[] version, bool activar, string motivo)
        {
            CambiarEstadoSeguridadValidacion.Motivo(activar, motivo);
            string procedimiento = tipo switch { TipoSeguridad.Usuarios => "dbo.usp_Seguridad_CambiarEstadoUsuarios", TipoSeguridad.Roles => "dbo.usp_Seguridad_CambiarEstadoRoles", TipoSeguridad.Permisos => "dbo.usp_Seguridad_CambiarEstadoPermisos", _ => throw new ArgumentOutOfRangeException(nameof(tipo)) };
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.seguridad, gestionar: true);
            using var comando = Procedimientos.Crear(procedimiento, conexion);
            comando.Parameters.Add("@id", SqlDbType.Int).Value = id;
            comando.Parameters.Add("@version", SqlDbType.Timestamp, 8).Value = version;
            comando.Parameters.Add("@activar", SqlDbType.Bit).Value = activar;
            comando.Parameters.Add("@motivo", SqlDbType.NVarChar, 300).Value = motivo.Trim();
            CambiarEstadoSeguridadValidacion.Resultado(Convert.ToInt32(comando.ExecuteScalar()));
        }

    }
}
