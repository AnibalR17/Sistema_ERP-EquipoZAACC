using Sistema_ERP.Clases;

namespace Sistema_ERP;

internal static class GuardarProveedorValidacion
{
    internal static void Edicion(int id) => ValidacionDatos.IdPositivo(id, "IdProveedor");
    internal static void RtnDisponible(bool existe)
    {
        if (existe) throw new ErrorCampoValidacion("RTN", "Ya existe un proveedor con ese RTN.");
    }

    internal static void Validar(Proveedor proveedor)
    {
        ValidacionDatos.Nombre(proveedor.NombreEmpresa.Trim(), "Nombre de empresa", maximo: 150);
        ValidacionDatos.Texto(proveedor.Rtn.Trim(), 30, "RTN", false);
        ValidacionDatos.Ascii(proveedor.Rtn, "El RTN");
        ValidacionDatos.Nombre(proveedor.Contacto.Trim(), "Contacto", opcional: true, maximo: 150);
        ValidacionDatos.Texto(proveedor.Telefono.Trim(), 30, "Teléfono", false);
        ValidacionDatos.Correo(proveedor.Correo);
        ValidacionDatos.Texto(proveedor.Direccion.Trim(), 300, "Dirección", false);
    }
}
