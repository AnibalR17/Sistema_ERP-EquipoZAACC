using Sistema_ERP.Clases;

namespace Sistema_ERP;

internal static class GuardarDirectorioValidacion
{
    internal static void Edicion(int id) => ValidacionDatos.IdPositivo(id);
    internal static void Validar(TipoDirectorio tipo, string nombre, string telefono, string correo, string identificador, string direccion, string contacto, int? tienda)
    {
        if (tipo == TipoDirectorio.Proveedores)
        {
            var proveedor = new Proveedor
            {
                NombreEmpresa = nombre,
                Telefono = telefono,
                Correo = correo,
                Rtn = identificador,
                Direccion = direccion,
                Contacto = contacto
            };
            GuardarProveedorValidacion.Validar(proveedor);
            return;
        }

        ValidacionDatos.Nombre(nombre.Trim(), "Nombre", maximo: 150);
        ValidacionDatos.Texto(telefono.Trim(), 30, "Teléfono", false);
        ValidacionDatos.Correo(correo);
        ValidacionDatos.Texto(identificador.Trim(), 30, "Identificador", tipo == TipoDirectorio.Empleados);
        ValidacionDatos.Texto(direccion.Trim(), 300, "Dirección", false);
        ValidacionDatos.Texto(contacto.Trim(), 150, "Contacto", false);
        if (tipo == TipoDirectorio.Empleados && !ValidacionDatos.IdValido(tienda))
            throw new ArgumentException("Introduce el codigo y selecciona la tienda del empleado.");
        if (tipo == TipoDirectorio.Clientes) ValidacionDatos.Ascii(identificador, "El documento fiscal");
    }
}
