using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Sistema_ERP;

internal static class TemaAplicacion
{
    private enum FondoControl { Heredado, Transparente, Fondo, Superficie, Lateral, Suave, Campo, Borde, NaranjaSuave, Original }
    private sealed class Preparacion(FondoControl fondo) { internal FondoControl fondoControl = fondo; }
    private static readonly ConditionalWeakTable<Control, Preparacion> preparados = new();
    internal static TemaVisual Actual => ProductoEstilo.Oscuro ? TemaVisual.Oscuro : TemaVisual.Claro;

    internal static void Inicializar(string? ruta = null)
    {
        ProductoEstilo.Oscuro = PreferenciasApariencia.Cargar(ruta ?? PreferenciasApariencia.Ruta) == TemaVisual.Oscuro;
        AplicarModoWindows();
    }

    internal static void Cambiar(TemaVisual tema, bool guardar = true)
    {
        CambiarTemaValidacion.Validar(tema);
        // Mantiene la selección anterior si no se puede guardar la preferencia.
        if (guardar) PreferenciasApariencia.Guardar(PreferenciasApariencia.Ruta, tema);
        ProductoEstilo.Oscuro = tema == TemaVisual.Oscuro;
        AplicarModoWindows();
        var raices = preparados.Select(p => p.Key).Where(c => !c.IsDisposed && c.Parent is null)
            .Concat(Application.OpenForms.OfType<FormularioTematico>()).Distinct().ToArray();
        foreach (var raiz in raices)
        {
            raiz.SuspendLayout();
            try { Aplicar(raiz); }
            finally { raiz.ResumeLayout(false); raiz.Invalidate(true); }
        }
    }

    private static void AplicarModoWindows() =>
        Application.SetColorMode(ProductoEstilo.Oscuro ? SystemColorMode.Dark : SystemColorMode.Classic);

    internal static void Aplicar(Control control)
    {
        if (control.IsDisposed) return;
        if (!preparados.TryGetValue(control, out var preparacion))
        {
            preparacion = new Preparacion(ClasificarFondo(control));
            preparados.Add(control, preparacion);
            control.ControlAdded += (_, e) => { if (e.Control is not null) Aplicar(e.Control); };
            if (control is TextBoxBase entrada) entrada.ReadOnlyChanged += (_, _) => AplicarColores(entrada, preparacion);
            if (control is ComboBox combo)
            {
                BusquedaCombos.Preparar(combo);
                combo.DrawMode = DrawMode.OwnerDrawFixed;
                combo.DrawItem += PintarOpcion;
            }
            if (control is DataGridView tabla) BusquedaCombos.Preparar(tabla);
        }

        if (control is Button boton)
        {
            if (boton.DialogResult == DialogResult.Cancel || boton.FindForm()?.CancelButton == boton
                || boton.Text is "Cancelar" or "Cerrar") boton.CausesValidation = false;
            if (!EstiloBotones.EstaAplicado(boton))
            {
                var fondo = boton.BackColor;
                ProductoEstilo.ColoresBoton(boton, fondo.R < 70 && fondo.G < 70 && fondo.B < 70);
            }
            else EstiloBotones.Actualizar(boton);
        }
        else AplicarColores(control, preparacion);
        foreach (Control hijo in control.Controls) Aplicar(hijo);
        control.Invalidate();
    }

    private static FondoControl ClasificarFondo(Control control)
    {
        if (control is TextBoxBase or ComboBox or UpDownBase or DateTimePicker or ListBox) return FondoControl.Campo;
        if (control is Form or UserControl or MdiClient or TabControl or TabPage) return FondoControl.Fondo;
        if (control.Name is "header" or "panelContenedor" or "pnlIzquierdo") return FondoControl.Lateral;
        Color color = control.BackColor;
        if (color.A == 0) return FondoControl.Transparente;
        if (TypeDescriptor.GetProperties(control)[nameof(Control.BackColor)]?.ShouldSerializeValue(control) == false)
            return FondoControl.Heredado;
        int rgb = color.ToArgb() & 0xFFFFFF;
        if (rgb is 0xFFFFFF or 0x252526 or 0x172338) return FondoControl.Superficie;
        if (rgb is 0x181818 or 0x111D30) return FondoControl.Lateral;
        if (rgb is 0xF4F7FB or 0x1F1F1F or 0xF4F7FC or 0x0E1726 || color.R == color.G && color.G == color.B && color.R >= 250)
            return FondoControl.Fondo;
        if (rgb is 0xE8EEF5 or 0x2B2B2B or 0xEAF0FA or 0x21324D || color.R == color.G && color.G == color.B && color.R >= 240)
            return FondoControl.Suave;
        if (rgb is 0xFFF0DF or 0x3B2B24) return FondoControl.NaranjaSuave;
        if (rgb is 0xBDCBDF or 0x49607F) return FondoControl.Borde;
        if (color.R == color.G && color.G == color.B && color.R >= 180) return FondoControl.Borde;
        return FondoControl.Original;
    }

    private static void AplicarColores(Control control, Preparacion preparacion)
    {
        control.ForeColor = TextoNeutral(control.ForeColor);
        control.BackColor = preparacion.fondoControl switch
        {
            FondoControl.Heredado => Color.Empty,
            FondoControl.Transparente => Color.Transparent,
            FondoControl.Fondo => ProductoEstilo.Fondo,
            FondoControl.Superficie => ProductoEstilo.Superficie,
            FondoControl.Lateral => ProductoEstilo.Lateral,
            FondoControl.Suave => ProductoEstilo.Suave,
            FondoControl.NaranjaSuave => ProductoEstilo.NaranjaSuave,
            FondoControl.Borde => ProductoEstilo.Borde,
            FondoControl.Campo => control is TextBoxBase { ReadOnly: true } ? ProductoEstilo.Suave : ProductoEstilo.Campo,
            _ => control.BackColor
        };
        if (control is PanelDisenoInventario tarjeta) tarjeta.ColorBorde = ProductoEstilo.Borde;
        if (control is DataGridView tabla) EstiloTablas.Aplicar(tabla);
        if (control is ComboBox combo) combo.FlatStyle = FlatStyle.Flat;
        if (control is TabPage pagina) pagina.UseVisualStyleBackColor = false;
        if (control is DateTimePicker fecha)
        {
            fecha.CalendarMonthBackground = ProductoEstilo.Campo;
            fecha.CalendarForeColor = ProductoEstilo.Texto;
            fecha.CalendarTitleBackColor = ProductoEstilo.Suave;
            fecha.CalendarTitleForeColor = ProductoEstilo.Texto;
        }
    }

    private static Color TextoNeutral(Color color)
    {
        int rgb = color.ToArgb() & 0xFFFFFF;
        if (rgb is 0x006400 or 0x89D185) return ProductoEstilo.Exito;
        if (rgb is 0xB22222 or 0xF85149) return ProductoEstilo.Error;
        if (rgb is 0x1D4ED8 or 0x0078D4 or 0x4DAAFC or 0x2457D6 or 0x3869DF or 0x8DB5FF) return ProductoEstilo.TextoAcento;
        if (rgb is 0xA6490B or 0xFFB875) return ProductoEstilo.TextoNaranja;
        if (rgb is 0x475569 or 0x9D9D9D or 0x52627A or 0xA9B8CC || color.R == color.G && color.G == color.B && color.R is >= 90 and <= 180)
            return ProductoEstilo.TextoSecundario;
        if (rgb is 0x1F2937 or 0x18263D or 0xF3F6FC || color.R == color.G && color.G == color.B) return ProductoEstilo.Texto;
        return color;
    }

    private static void PintarOpcion(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ComboBox combo) return;
        bool seleccionada = (e.State & DrawItemState.Selected) != 0;
        Color fondo = seleccionada ? ProductoEstilo.Seleccion : ProductoEstilo.Campo;
        Color texto = !combo.Enabled ? ProductoEstilo.TextoDeshabilitado
            : seleccionada ? ProductoEstilo.TextoSeleccion : ProductoEstilo.Texto;
        using var pincel = new SolidBrush(fondo);
        e.Graphics.FillRectangle(pincel, e.Bounds);
        string valor = (e.Index >= 0 && e.Index < combo.Items.Count ? combo.GetItemText(combo.Items[e.Index]) : combo.Text) ?? "";
        var formato = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        if (combo.RightToLeft == RightToLeft.Yes) formato |= TextFormatFlags.RightToLeft | TextFormatFlags.Right;
        TextRenderer.DrawText(e.Graphics, valor, e.Font ?? combo.Font, e.Bounds, texto, formato);
        if ((e.State & DrawItemState.Focus) != 0) ControlPaint.DrawFocusRectangle(e.Graphics, e.Bounds, texto, fondo);
    }

}
