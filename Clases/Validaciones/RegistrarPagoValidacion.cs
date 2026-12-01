namespace Sistema_ERP;

internal static class RegistrarPagoValidacion
{
    internal static void LongitudReferencia(string referencia)
    {
        ValidacionDatos.Longitud(referencia, 100, "La referencia");
    }

    internal static void ReferenciaObligatoria(bool efectivo, string referencia)
    {
        if (!efectivo) ValidacionDatos.Obligatorio(referencia, "La referencia del pago");
    }

    internal static void MetodoActivo(bool activo)
    {
        if (!activo) throw new ArgumentException("Selecciona un método de pago activo.");
    }

    internal static void ReferenciaManual(string referencia)
    {
        LongitudReferencia(referencia);
        ReferenciaObligatoria(false, referencia);
        ValidacionDatos.NoSoloCeros(referencia, "Referencia del pago");
    }

    internal static void Validar(bool efectivo, string referencia)
    {
        if (efectivo) LongitudReferencia(referencia);
        else ReferenciaManual(referencia);
    }
}
