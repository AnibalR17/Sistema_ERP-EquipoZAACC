using Microsoft.Data.SqlClient;

namespace Sistema_ERP.Clases
{
    public static class Conexion
    {
        private static string ObtenerCadenaConexion()
        {
            string? configurada = LeerCadenaConfigurada();
            if (!string.IsNullOrWhiteSpace(configurada)) return configurada;

            throw new InvalidOperationException(
                "Configure la conexión a SQL Server para poder iniciar el sistema.");
        }

        internal static string? LeerCadenaConfigurada()
        {
            // Una conexión explícita permite pruebas aisladas y despliegues sin alterar la configuración guardada.
            string? variable = Environment.GetEnvironmentVariable("SISTEMA_ERP_CONNECTION_STRING");
            if (!string.IsNullOrWhiteSpace(variable)) return variable;

            string? protegida = ConfiguracionConexion.Leer();
            if (!string.IsNullOrWhiteSpace(protegida)) return protegida;

            string ruta = Path.Combine(AppContext.BaseDirectory, "connection.local.txt");
            if (!File.Exists(ruta)) return null;
            string local = File.ReadAllText(ruta).Trim();
            return string.IsNullOrWhiteSpace(local) ? null : local;
        }

        internal static void GuardarCadenaConexion(string cadena) => ConfiguracionConexion.Guardar(cadena);

        public static SqlConnection CrearConexion() => new(ObtenerCadenaConexion());

        public static SqlConnection AbrirConexion()
        {
            SqlConnection conexion = CrearConexion();

            try
            {
                conexion.Open();
                using var contexto = Procedimientos.Crear("dbo.usp_Conexion_AbrirConexion", conexion);
                contexto.Parameters.Add("@usuario", System.Data.SqlDbType.Int).Value = (object?)SesionActual.Usuario?.Id ?? DBNull.Value;
                contexto.ExecuteNonQuery();
                return conexion;
            }
            catch
            {
                conexion.Dispose();
                throw;
            }
        }
    }
}
