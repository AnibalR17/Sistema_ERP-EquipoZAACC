namespace Sistema_ERP;

internal static class CambiarEstadoDirectorioValidacion
{
    internal static void Validar(int id, bool activar, string motivo)
    {
        if (activar) ReactivarRegistroValidacion.Validar(id);
        else DesactivarRegistroValidacion.Validar(id, motivo);
    }
}
