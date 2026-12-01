namespace Sistema_ERP;

internal static class AnularCompraValidacion
{
    internal static void Estado(string estado)
    {
        if (estado is not ("BORRADOR" or "CONFIRMADA")) throw new InvalidOperationException("La compra ya está anulada.");
    }
    internal static void Motivo(string motivo)
    {
        RegistrarMotivoValidacion.Validar(motivo);
    }
}
