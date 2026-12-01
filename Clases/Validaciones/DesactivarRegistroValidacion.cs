namespace Sistema_ERP;

internal static class DesactivarRegistroValidacion
{
    internal static string MotivoCapturado(string texto)
    {
        return RegistrarMotivoValidacion.Validar(texto, maximo: 300);
    }

    internal static void Validar(int id, string motivo)
    {
        ValidacionDatos.IdPositivo(id);
        RegistrarMotivoValidacion.Validar(motivo, maximo: 300);
    }

    internal static void Cliente(string motivo)
    {
        RegistrarMotivoValidacion.Validar(motivo, maximo: 250);
    }
}
