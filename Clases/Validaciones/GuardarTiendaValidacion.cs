
namespace Sistema_ERP;

internal static class GuardarTiendaValidacion
{
    internal static void Edicion(int id) => ValidacionDatos.IdPositivo(id, "idTienda");

    internal static void Validar(string codigo, string nombre, string direccion, string telefono)
    {
        ValidacionDatos.Texto(codigo.Trim(), 20, "Código de la tienda", true);
        ValidacionDatos.Ascii(codigo, "El código");
        ValidacionDatos.Nombre(nombre.Trim(), "Nombre de la tienda", maximo: 100);
        ValidacionDatos.Texto(direccion.Trim(), 300, "Dirección", false);
        ValidacionDatos.Texto(telefono.Trim(), 30, "Teléfono", false);
    }
}
