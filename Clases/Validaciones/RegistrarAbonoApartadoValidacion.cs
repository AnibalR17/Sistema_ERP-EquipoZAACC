namespace Sistema_ERP;

internal static class RegistrarAbonoApartadoValidacion
{
    internal static void Validar(int metodo, decimal monto, decimal saldo, bool efectivo, string referencia)
    {
        if (!ValidacionDatos.IdValido(metodo)) throw new ErrorCampoValidacion("Monto", "Selecciona método de pago y un monto positivo.");
        ErrorCampoValidacion.Comprobar("Monto", () => RegistrarImporteValidacion.Validar(monto));
        if (saldo > 0) ErrorCampoValidacion.Comprobar("Referencia", () => RegistrarPagoValidacion.Validar(efectivo, referencia));
    }
}
