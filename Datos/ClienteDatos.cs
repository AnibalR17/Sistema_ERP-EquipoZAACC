using System.Data;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;

namespace Sistema_ERP.Datos
{

    public static class ClienteDatos
    {
        private const int uniqueIndex = 2601;
        private const int uniqueConstraint = 2627;

        public static DataTable Listar(bool incluirInactivos)
        {

            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.directorio);
            using var comando = Procedimientos.Crear("dbo.usp_Cliente_Listar", conexion);
            comando.Parameters.Add("@incluirInactivos", SqlDbType.Bit).Value = incluirInactivos;
            using var adaptador = new SqlDataAdapter(comando);
            var tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        public static int Agregar(Cliente cliente)
        {
            cliente.Validar();

            try
            {
                using SqlConnection conexion = Conexion.AbrirConexion();
                AutorizacionDatos.Exigir(conexion, Modulos.directorio, gestionar: true);
                using var comando = Procedimientos.Crear("dbo.usp_Cliente_Insertar", conexion);
                AgregarParametros(comando, cliente);
                return (int)comando.ExecuteScalar();
            }
            catch (SqlException ex) when (EsDuplicado(ex))
            {
                throw new InvalidOperationException("Ya existe un cliente con ese correo.", ex);
            }
        }

        public static bool Editar(Cliente cliente)
        {
            cliente.Validar();

            try
            {
                using SqlConnection conexion = Conexion.AbrirConexion();
                AutorizacionDatos.Exigir(conexion, Modulos.directorio, gestionar: true);
                using var comando = Procedimientos.Crear("dbo.usp_Cliente_Actualizar", conexion);
                AgregarParametros(comando, cliente);
                comando.Parameters.Add("@id", SqlDbType.Int).Value = cliente.IdCliente;
                return Convert.ToInt32(comando.ExecuteScalar()) > 0;
            }
            catch (SqlException ex) when (EsDuplicado(ex))
            {
                throw new InvalidOperationException("Ya existe otro cliente con ese correo.", ex);
            }
        }

        public static bool Desactivar(int idCliente, string motivo, int? desactivadoPor = null)
        {
            DesactivarRegistroValidacion.Cliente(motivo);

            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.directorio, gestionar: true);
            using var comando = Procedimientos.Crear("dbo.usp_Cliente_Desactivar", conexion);
            comando.Parameters.Add("@id", SqlDbType.Int).Value = idCliente;
            comando.Parameters.Add("@motivo", SqlDbType.NVarChar, 250).Value = motivo.Trim();
            comando.Parameters.Add("@desactivadoPor", SqlDbType.Int).Value = (object?)desactivadoPor ?? DBNull.Value;
            return Convert.ToInt32(comando.ExecuteScalar()) > 0;
        }

        public static bool Reactivar(int idCliente)
        {

            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.directorio, gestionar: true);
            using var comando = Procedimientos.Crear("dbo.usp_Cliente_Reactivar", conexion);
            comando.Parameters.Add("@id", SqlDbType.Int).Value = idCliente;
            return Convert.ToInt32(comando.ExecuteScalar()) > 0;
        }

        private static void AgregarParametros(SqlCommand comando, Cliente c)
        {
            comando.Parameters.Add("@nombre", SqlDbType.NVarChar, 150).Value = c.Nombre;
            comando.Parameters.Add("@telefono", SqlDbType.NVarChar, 30).Value = (object?)c.Telefono ?? DBNull.Value;
            comando.Parameters.Add("@correo", SqlDbType.NVarChar, 150).Value = (object?)c.Correo ?? DBNull.Value;
        }

        private static bool EsDuplicado(SqlException ex) => ex.Number is uniqueIndex or uniqueConstraint;
    }
}
