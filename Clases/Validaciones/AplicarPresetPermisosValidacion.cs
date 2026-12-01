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
