namespace Sistema_ERP;

internal static class EntregarApartadoValidacion
{
    internal static void Captura(int metodo, decimal monto, decimal saldo, bool efectivo, string referencia, decimal recibido)
    {
        if (saldo > 0)
        {
            RegistrarAbonoApartadoValidacion.Validar(metodo, monto, saldo, efectivo, referencia);
            Importe(efectivo, recibido, saldo);
        }
    }

    internal static void Importe(bool efectivo, decimal recibido, decimal saldo)
    {
        if (efectivo)
        {
            EmitirVentaValidacion.Total(saldo, true, recibido);
        }
    }
}
