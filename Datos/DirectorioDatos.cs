using System.Data;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;

namespace Sistema_ERP
{
    public static class DirectorioDatos
    {
        public static DataTable Listar(TipoDirectorio tipo, bool incluirInactivos = false)
        {
            string procedimiento = tipo switch { TipoDirectorio.Clientes => "dbo.usp_Directorio_ListarClientes", TipoDirectorio.Proveedores => "dbo.usp_Directorio_ListarProveedores", TipoDirectorio.Empleados => "dbo.usp_Directorio_ListarEmpleados", _ => throw new ArgumentOutOfRangeException(nameof(tipo)) };
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.directorio);
            using var adaptador = Procedimientos.Adaptador(procedimiento, conexion);
            adaptador.SelectCommand.Parameters.Add("@incluir", SqlDbType.Bit).Value = incluirInactivos;
            var tabla = new DataTable(); adaptador.Fill(tabla); return tabla;
        }

        public static DataTable Tiendas()
        {
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.directorio);
            using var adaptador = Procedimientos.Adaptador("dbo.usp_Directorio_Tiendas", conexion);
            var tabla = new DataTable(); adaptador.Fill(tabla); return tabla;
        }

        public static void Agregar(TipoDirectorio tipo, string nombre, string telefono, string correo,
            string identificador, string direccion, string contacto, int? tienda)
            => Guardar(tipo, null, nombre, telefono, correo, identificador, direccion, contacto, tienda);

        public static bool Editar(TipoDirectorio tipo, int id, string nombre, string telefono, string correo,
            string identificador, string direccion, string contacto, int? tienda)
        {
            GuardarDirectorioValidacion.Edicion(id);
            return Guardar(tipo, id, nombre, telefono, correo, identificador, direccion, contacto, tienda);
        }

        private static bool Guardar(TipoDirectorio tipo, int? id, string nombre, string telefono, string correo,
            string identificador, string direccion, string contacto, int? tienda)
        {

            GuardarDirectorioValidacion.Validar(tipo, nombre, telefono, correo, identificador, direccion, contacto, tienda);
            if (tipo == TipoDirectorio.Proveedores)
            {
                var proveedor = new Proveedor
                {
                    IdProveedor = id ?? 0,
                    NombreEmpresa = nombre,
                    Telefono = telefono,
                    Correo = correo,
                    Rtn = identificador,
                    Direccion = direccion,
                    Contacto = contacto
                };
                if (id.HasValue) return ProveedorDatos.Editar(proveedor);
                ProveedorDatos.Agregar(proveedor); return true;
            }
            string procedimiento = tipo == TipoDirectorio.Empleados ? "dbo.usp_Directorio_GuardarEmpleados" : "dbo.usp_Directorio_GuardarClientes";
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.directorio, gestionar: true);
            using var comando = Procedimientos.Crear(procedimiento, conexion);
            foreach (var (campo, largo, valor) in new[] { ("@nombre",150,nombre), ("@telefono",30,telefono),
                ("@correo",254,correo), ("@identificador",30,identificador), ("@direccion",300,direccion) })
                comando.Parameters.Add(campo, campo == "@identificador" && tipo == TipoDirectorio.Clientes ? SqlDbType.VarChar : SqlDbType.NVarChar, largo).Value =
                    string.IsNullOrWhiteSpace(valor) ? DBNull.Value : valor.Trim();
            comando.Parameters.Add("@tienda", SqlDbType.Int).Value = (object?)tienda ?? DBNull.Value;
            comando.Parameters.Add("@id", SqlDbType.Int).Value = (object?)id ?? DBNull.Value;
            return (int)comando.ExecuteScalar() > 0;
        }

        public static bool Desactivar(TipoDirectorio tipo, int id, string motivo)
            => CambiarEstado(tipo, id, false, motivo);
        public static bool Reactivar(TipoDirectorio tipo, int id) => CambiarEstado(tipo, id, true, "");

        private static bool CambiarEstado(TipoDirectorio tipo, int id, bool activar, string motivo)
        {

            CambiarEstadoDirectorioValidacion.Validar(id, activar, motivo);
            string procedimiento = tipo switch { TipoDirectorio.Clientes => "dbo.usp_Directorio_CambiarEstadoClientes", TipoDirectorio.Proveedores => "dbo.usp_Directorio_CambiarEstadoProveedores", TipoDirectorio.Empleados => "dbo.usp_Directorio_CambiarEstadoEmpleados", _ => throw new ArgumentOutOfRangeException(nameof(tipo)) };
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.directorio, gestionar: true);
            using var comando = Procedimientos.Crear(procedimiento, conexion);
            comando.Parameters.Add("@id", SqlDbType.Int).Value = id;
            comando.Parameters.Add("@anterior", SqlDbType.Bit).Value = !activar;
            comando.Parameters.Add("@motivo", SqlDbType.NVarChar, 300).Value = motivo.Trim();
            return (int)comando.ExecuteScalar() > 0;
        }
    }
}
