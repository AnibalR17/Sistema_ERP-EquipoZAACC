
namespace Sistema_ERP;

internal static class RegistrarMotivoValidacion
{
    internal static bool CapturaValida(string motivo)
    {
        try { Validar(motivo); return true; }
        catch (ArgumentException) { return false; }
    }

    internal static string Validar(string motivo, int maximo = 500, bool obligatorio = true)
    {
        motivo = motivo.Trim();
        ValidacionDatos.Texto(motivo, maximo, "El motivo", obligatorio);
        return motivo;
    }
}
