namespace Sistema_ERP;

internal static class AgregarProductoVentaValidacion
{
    internal static int Edicion(string? texto, int disponible)
    {
        if (!int.TryParse(texto, out int cantidad)) throw new ArgumentException("Escribe una cantidad entera mayor que cero.");
        return Cantidad(cantidad, 0, disponible);
    }

    internal static int Cantidad(int unidades, int existentes, int disponible)
    {
        if (unidades <= 0 || existentes < 0) throw new ArgumentException("La cantidad debe ser positiva y las unidades existentes no pueden ser negativas.");
        long total = (long)unidades + existentes;
        if (total > disponible) throw new ArgumentException("La cantidad supera la existencia disponible.");
        return (int)total;
    }
}
