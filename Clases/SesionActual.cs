using System.Data;
using Microsoft.Data.SqlClient;

namespace Sistema_ERP
{
    internal static class SesionActual
    {
        internal static AccesoUsuario? Usuario { get; set; }
        internal static AccesoUsuario Exigir() => Usuario is { Sesion: not null, CambiarClave: false } acceso
            ? acceso : throw new InvalidOperationException("Inicia sesión para realizar esta operación.");

        internal static int Validar(SqlConnection conexion, SqlTransaction? transaccion = null)
        {
            var acceso = Exigir();
            using var comando = Procedimientos.Crear("dbo.usp_SesionActual_Validar", conexion, transaccion);
            comando.Parameters.Add("@sesion", SqlDbType.BigInt).Value = acceso.Sesion!.Value;
            comando.Parameters.Add("@usuario", SqlDbType.Int).Value = acceso.Id;
            if (Convert.ToInt32(comando.ExecuteScalar()) != 1)
                throw new InvalidOperationException("La sesión ya no está vigente. Inicia sesión nuevamente.");
            return acceso.Id;
        }
    }
}
