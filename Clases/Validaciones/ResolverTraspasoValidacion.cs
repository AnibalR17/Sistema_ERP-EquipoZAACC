namespace Sistema_ERP;

internal static class ResolverTraspasoValidacion
{
    internal static void Validar(int id, byte[]? version, string estado, string motivo)
    {
        GuardarTraspasoValidacion.Edicion(id, version);
        if (estado is not ("CANCELADO" or "APROBADO" or "RECHAZADO" or "EN_TRANSITO" or "RECIBIDO")) throw new ArgumentException("Estado inválido.");
        RegistrarMotivoValidacion.Validar(motivo, obligatorio: estado is "CANCELADO" or "RECHAZADO");
    }

    internal static void Transicion(string anterior, string siguiente)
    {
        bool permitido = siguiente switch
        {
            "EN_TRANSITO" => anterior == "APROBADO",
            "RECIBIDO" => anterior == "EN_TRANSITO",
            "CANCELADO" => anterior is "PENDIENTE" or "APROBADO",
            _ => anterior == "PENDIENTE"
        };
        if (!permitido) throw new InvalidOperationException("El estado actual no permite esta operación.");
    }

    internal static void Pendiente(string estado)
    {
        ValidacionDatos.Estado(estado, "PENDIENTE", "Solo se pueden modificar solicitudes pendientes.");
    }
}
