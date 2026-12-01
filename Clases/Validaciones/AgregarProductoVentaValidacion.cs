namespace Sistema_ERP;

internal static class AgregarProductoVentaValidacion
{
    internal static int Cantidad(int unidades, int existentes, int disponible)
    {
        if (unidades <= 0 || existentes < 0) throw new ArgumentException("La cantidad debe ser positiva y las unidades existentes no pueden ser negativas.");
        long total = (long)unidades + existentes;
        if (total > disponible) throw new ArgumentException("La cantidad supera la existencia disponible.");
        return (int)total;
    }
}
