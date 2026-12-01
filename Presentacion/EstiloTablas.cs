using System.Runtime.CompilerServices;

namespace Sistema_ERP;

internal static class EstiloTablas
{
    private static readonly ConditionalWeakTable<DataGridView, Preparacion> preparadas = new();

    internal static void Aplicar(DataGridView tabla)
    {
        if (tabla.IsDisposed || tabla.Disposing) return;
        preparadas.GetValue(tabla, control => new Preparacion(control)).Aplicar();
    }

    private sealed class Preparacion
    {
        private readonly DataGridView tabla;
        private bool aplicando;

        internal Preparacion(DataGridView tabla)
        {
            this.tabla = tabla;
            // Algunas pantallas configuran sus estilos después de Load o al recargar datos.
            // Mantiene la paleta sin reemplazar formatos, fuentes, alineación ni selección.
            tabla.BackgroundColorChanged += Actualizar;
            tabla.GridColorChanged += Actualizar;
            tabla.DefaultCellStyleChanged += Actualizar;
            tabla.RowsDefaultCellStyleChanged += Actualizar;
            tabla.AlternatingRowsDefaultCellStyleChanged += Actualizar;
            tabla.ColumnHeadersDefaultCellStyleChanged += Actualizar;
            tabla.RowHeadersDefaultCellStyleChanged += Actualizar;
            tabla.CellStyleContentChanged += Actualizar;
            tabla.ColumnAdded += Actualizar;
            tabla.DataBindingComplete += Actualizar;
            tabla.EditingControlShowing += (_, e) => TemaAplicacion.Aplicar(e.Control);
        }

        private void Actualizar(object? sender, EventArgs e) => Aplicar();

        internal void Aplicar()
        {
            if (aplicando || tabla.IsDisposed || tabla.Disposing) return;
            aplicando = true;
            try
            {
                tabla.EnableHeadersVisualStyles = false;
                tabla.BackgroundColor = ProductoEstilo.Superficie;
                tabla.GridColor = ProductoEstilo.Borde;
                // El getter puede devolver una copia si hay propiedades heredadas sin completar.
                // Reasignarla hace persistir los colores también en esas tablas.
                var filas = tabla.DefaultCellStyle;
                Colores(filas, ProductoEstilo.Superficie, ProductoEstilo.Texto,
                    ProductoEstilo.Seleccion, ProductoEstilo.TextoSeleccion);
                tabla.DefaultCellStyle = filas;
                Colores(tabla.RowsDefaultCellStyle, ProductoEstilo.Superficie, ProductoEstilo.Texto,
                    ProductoEstilo.Seleccion, ProductoEstilo.TextoSeleccion);
                Colores(tabla.AlternatingRowsDefaultCellStyle, ProductoEstilo.Fondo, ProductoEstilo.Texto,
                    ProductoEstilo.Seleccion, ProductoEstilo.TextoSeleccion);
                Colores(tabla.ColumnHeadersDefaultCellStyle, ProductoEstilo.Suave, ProductoEstilo.Texto,
                    ProductoEstilo.Suave, ProductoEstilo.Texto);
                Colores(tabla.RowHeadersDefaultCellStyle, ProductoEstilo.Suave, ProductoEstilo.Texto,
                    ProductoEstilo.Suave, ProductoEstilo.Texto);
            }
            finally { aplicando = false; }
            tabla.Invalidate();
        }
    }

    private static void Colores(DataGridViewCellStyle estilo, Color fondo, Color texto, Color seleccion, Color textoSeleccion)
    {
        estilo.BackColor = fondo;
        estilo.ForeColor = texto;
        estilo.SelectionBackColor = seleccion;
        estilo.SelectionForeColor = textoSeleccion;
    }
}
