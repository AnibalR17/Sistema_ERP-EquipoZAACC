using Sistema_ERP.Clases;

namespace Sistema_ERP;

internal static class GuardarClienteValidacion
{

    internal static void Validar(Cliente cliente)
    {
        ValidacionDatos.Obligatorio(cliente.Nombre, "El nombre del cliente");
        cliente.Nombre = cliente.Nombre.Trim();
        cliente.Telefono = string.IsNullOrWhiteSpace(cliente.Telefono) ? null : cliente.Telefono.Trim();
        cliente.Correo = string.IsNullOrWhiteSpace(cliente.Correo) ? null : cliente.Correo.Trim();
        ValidacionDatos.Nombre(cliente.Nombre, "Nombre del cliente", maximo: 150);
        ValidacionDatos.Texto(cliente.Telefono, 30, "Teléfono", false);
        ValidacionDatos.Correo(cliente.Correo, maximo: 150);
    }
}
