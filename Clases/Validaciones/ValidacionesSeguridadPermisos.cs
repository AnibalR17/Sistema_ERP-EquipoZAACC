using System.Data;

namespace Sistema_ERP;
internal static class AplicarPresetPermisosValidacion
{
    internal static (PermisoAsignable[] Elegidos, int Faltantes) Seleccionar(PlantillaPermisos plantilla, IEnumerable<PermisoAsignable> permisos)
    {
        var activos = permisos.Where(p => p.Activo).ToArray();
        var elegidos = activos.Where(p => plantilla.Incluye(p.Modulo, p.Accion) && AsignarPermisoRolValidacion.PuedeAsignar(p, activos)).ToArray();
        int faltantes = plantilla.Permisos.Count(p => !elegidos.Any(e => string.Equals(e.Modulo, p.Modulo, StringComparison.OrdinalIgnoreCase)
            && AsignarPermisoRolValidacion.Accion(e, p.Accion)));
        return (elegidos, faltantes);
    }
}

internal record PermisoAsignable(int Id, string Modulo, string Accion, string Descripcion, bool Activo);

internal static class AsignarPermisoRolValidacion
{
    internal static HashSet<int> IncluirCreados(DataTable catalogo, IEnumerable<int> seleccion, IEnumerable<int> creados)
    {
        var elegidos = seleccion.ToHashSet();
        var nuevos = creados.ToHashSet();
        var iniciales = new HashSet<int>();
        var permisos = catalogo.AsEnumerable().Select(f => new PermisoAsignable(f.Field<int>("Id"),
            f.Field<string>("Modulo")!, f.Field<string>("Accion")!, "", f.Field<bool>("activo"))).ToArray();
        foreach (var permiso in permisos.Where(p => nuevos.Contains(p.Id) && PuedeAsignar(p, permisos)))
            Cambiar(permiso, true, permisos, elegidos, iniciales);
        return elegidos;
    }
    internal static bool Accion(PermisoAsignable permiso, string accion) => string.Equals(permiso.Accion, accion, StringComparison.OrdinalIgnoreCase);

    private static PermisoAsignable? Consulta(PermisoAsignable permiso, IEnumerable<PermisoAsignable> permisos) =>
        permisos.FirstOrDefault(p => p.Activo && string.Equals(p.Modulo, permiso.Modulo, StringComparison.OrdinalIgnoreCase) && Accion(p, "CONSULTAR"));

    internal static bool PuedeAsignar(PermisoAsignable permiso, IEnumerable<PermisoAsignable> permisos) =>
        permiso.Activo && (!Accion(permiso, "GESTIONAR") || Consulta(permiso, permisos) is not null);

    internal static void Cambiar(PermisoAsignable permiso, bool marcar, IReadOnlyCollection<PermisoAsignable> modulo,
        HashSet<int> seleccionados, IReadOnlySet<int> iniciales)
    {
        if (marcar)
        {
            if (!permiso.Activo && !iniciales.Contains(permiso.Id)) throw new InvalidOperationException("No se pueden asignar permisos inactivos.");
            if (permiso.Activo && Accion(permiso, "GESTIONAR"))
            {
                var consulta = Consulta(permiso, modulo);
                if (consulta is null) throw new InvalidOperationException("Este módulo necesita un permiso CONSULTAR activo para asignar GESTIONAR.");
                seleccionados.Add(consulta.Id);
            }
            seleccionados.Add(permiso.Id);
        }
        else
        {
            seleccionados.Remove(permiso.Id);
            if (Accion(permiso, "CONSULTAR")) seleccionados.ExceptWith(modulo.Where(p =>
                string.Equals(p.Modulo, permiso.Modulo, StringComparison.OrdinalIgnoreCase) && Accion(p, "GESTIONAR")).Select(p => p.Id));
        }
    }

    internal static string? SeleccionarModulo(IEnumerable<PermisoAsignable> permisos, HashSet<int> seleccionados)
    {
        var activos = permisos.Where(p => p.Activo).ToArray();
        var asignables = activos.Where(p => PuedeAsignar(p, activos)).ToArray();
        seleccionados.UnionWith(asignables.Select(p => p.Id));
        return asignables.Length != activos.Length
            ? "No se asignó GESTIONAR porque este módulo no tiene un permiso CONSULTAR activo." : null;
    }
}

internal static class CambiarClaveValidacion
{
    internal static void CuentaActualizada(int filas)
    {
        if (filas != 1) throw new InvalidOperationException("La cuenta cambió. Cierra esta ventana e inicia sesión de nuevo.");
    }
    internal static void Confirmacion(string clave, string confirmacion)
    {
        CrearClaveValidacion.Validar(clave);
        GuardarUsuarioValidacion.Confirmacion(clave, confirmacion);
    }

    internal static void Validar(bool pendiente, string anterior, string nueva)
    {
        if (!pendiente) throw new InvalidOperationException("No hay un cambio de contraseña pendiente.");
        if (anterior == nueva) throw new ArgumentException("La contraseña nueva debe ser diferente de la anterior.");
    }
}

internal static class CambiarEstadoSeguridadValidacion
{
    internal static void Motivo(bool activar, string motivo)
    {
        if (!activar) RegistrarMotivoValidacion.Validar(motivo, maximo: 300);
    }

    internal static void Resultado(int filas)
    {
        if (filas != 1) throw new InvalidOperationException("El registro cambió. Recarga la pestaña antes de continuar.");
    }
}

internal static class CrearClaveValidacion
{
    internal static void Validar(string clave)
    {
        if (clave.Length is < 12 or > IniciarSesionValidacion.MaximoClave) throw new ArgumentException($"La contraseña debe tener entre 12 y {IniciarSesionValidacion.MaximoClave} caracteres.");
        ValidacionDatos.NoSoloCeros(clave, "Contraseña");
    }
}

internal static class GuardarPermisoValidacion
{
    internal static void Validar(string modulo, string accion, string descripcion)
    {
        ValidacionDatos.Texto(modulo, 50, "El primer campo", true, true);
        ValidacionDatos.Texto(accion, 30, "El segundo campo", true, true);
        ValidacionDatos.Texto(descripcion, 300, "La descripción", true);
    }
}

internal static class GuardarRegistroSeguridadValidacion
{
    internal static void Resultado(int? id, int resultado)
    {
        if (id.HasValue && resultado != 1) throw new InvalidOperationException("El registro cambió o fue desactivado. Recarga la pestaña antes de continuar.");
    }
}

internal static class GuardarRolValidacion
{
    internal static void Validar(string codigo, string nombre, string descripcion)
    {
        ValidacionDatos.Texto(codigo, 30, "El primer campo", true, true);
        ValidacionDatos.Nombre(nombre, "Nombre del rol", maximo: 80);
        ValidacionDatos.Texto(descripcion, 300, "La descripción", false);
    }
}

internal static class GuardarUsuarioValidacion
{
    internal static void EmpleadoActivo(bool activo)
    {
        if (!activo) throw new ArgumentException("Selecciona un empleado activo para una nueva asignación.");
    }
    internal static bool Validar(int? id, string usuario, int? empleado, string clave)
    {
        ValidacionDatos.Nombre(usuario, "Usuario", maximo: 50);
        if (!ValidacionDatos.IdValido(empleado)) throw new ArgumentException("Selecciona un empleado.");
        bool requiereClave = !id.HasValue || clave.Length > 0;
        if (requiereClave) CrearClaveValidacion.Validar(clave);
        return requiereClave;
    }

    internal static void Confirmacion(string clave, string confirmacion)
    {
        if (clave != confirmacion) throw new ArgumentException("Las contraseñas no coinciden.");
    }
}

internal static class IniciarSesionValidacion
{
    internal const int MaximoClave = 128;
    private const int minimoUsuario = 3, maximoUsuario = 50;

    internal static bool Credenciales(string usuario, string clave) =>
        usuario.Length is >= minimoUsuario and <= maximoUsuario && ClaveValida(clave);

    internal static bool ClaveValida(string clave) => clave.Length is >= 1 and <= MaximoClave;

    internal static void Usuario(string usuario)
    {
        if (usuario.Length == 0) throw new ArgumentException("Escribe tu usuario.");
        if (usuario.Length < minimoUsuario) throw new ArgumentException($"El usuario debe tener al menos {minimoUsuario} caracteres.");
        ValidacionDatos.Longitud(usuario, maximoUsuario, "El usuario");
    }

    internal static void Clave(string clave, bool obligatoria = true)
    {
        if (obligatoria && clave.Length == 0) throw new ArgumentException("Escribe tu contraseña.");
        ValidacionDatos.Longitud(clave, MaximoClave, "La contraseña");
    }
}
