using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Sistema_ERP;

internal static class BusquedaCombos
{
    private static readonly ConditionalWeakTable<Control, object> preparados = new();

    internal static void Preparar(ComboBox combo)
    {
        if (combo.IsDisposed || ModoDiseno.Activo(combo)) return;
        if (preparados.TryGetValue(combo, out var existente)) { ((Busqueda)existente).Configurar(); return; }
        var busqueda = new Busqueda(combo);
        preparados.Add(combo, busqueda);
    }

    internal static void Preparar(DataGridView tabla)
    {
        if (tabla.IsDisposed || ModoDiseno.Activo(tabla) || preparados.TryGetValue(tabla, out _)) return;
        preparados.Add(tabla, new object());
        tabla.EditingControlShowing += (_, e) =>
        {
            if (e.Control is ComboBox combo) Preparar(combo);
        };
        tabla.CellValidating += (_, e) =>
        {
            if (tabla.EditingControl is not ComboBox combo || tabla.CurrentCell is not DataGridViewComboBoxCell celda) return;
            try
            {
                SeleccionarOpcionValidacion.Validar(combo.Text, combo.Items.Cast<object>().Select(o => combo.GetItemText(o) ?? "").ToArray(), combo.SelectedIndex);
                celda.ErrorText = "";
                if (preparados.TryGetValue(combo, out var estado) && estado is Busqueda busqueda) busqueda.LimpiarError();
            }
            catch (ArgumentException ex)
            {
                e.Cancel = true; celda.ErrorText = ex.Message;
                if (preparados.TryGetValue(combo, out var estado) && estado is Busqueda busqueda) busqueda.MostrarError(ex.Message);
                else MensajesInterfaz.ErrorCampo(combo, ex.Message);
            }
        };
    }

    private sealed class Busqueda
    {
        private readonly ComboBox combo;
        private bool soloOpciones, configurando;
        private ErrorProvider? errores;
        private ToolTip? ayudaError;
        private readonly string descripcion;

        internal Busqueda(ComboBox combo)
        {
            this.combo = combo;
            combo.DropDownStyleChanged += (_, _) => Configurar();
            combo.Validating += Validar;
            combo.TextUpdate += (_, _) =>
            {
                LimpiarError();
                if (combo is DataGridViewComboBoxEditingControl editor && editor.EditingControlDataGridView is { } tabla)
                {
                    editor.EditingControlValueChanged = true;
                    tabla.NotifyCurrentCellDirty(true);
                }
            };
            combo.SelectionChangeCommitted += (_, _) => LimpiarError();
            combo.Disposed += (_, _) => { errores?.Dispose(); ayudaError?.Dispose(); };
            descripcion = (combo.AccessibleDescription + " Escribe para buscar o abre la lista para elegir una opción.").Trim();
            combo.AccessibleDescription = descripcion;
            Configurar();
        }

        internal void Configurar()
        {
            if (configurando || combo.IsDisposed) return;
            configurando = true;
            try
            {
                soloOpciones |= combo.DropDownStyle == ComboBoxStyle.DropDownList || combo is DataGridViewComboBoxEditingControl;
                combo.FormattingEnabled = true;
                combo.DropDownStyle = ComboBoxStyle.DropDown;
                combo.AutoCompleteSource = AutoCompleteSource.ListItems;
                combo.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            }
            finally { configurando = false; }
        }

        private void Validar(object? sender, CancelEventArgs e)
        {
            // La tabla valida su editor desde CellValidating para no notificar dos veces.
            if (!soloOpciones || !combo.Enabled || combo is DataGridViewComboBoxEditingControl) return;
            try
            {
                int indice = SeleccionarOpcionValidacion.Validar(combo.Text, combo.Items.Cast<object>().Select(o => combo.GetItemText(o) ?? "").ToArray(), combo.SelectedIndex);
                if (combo.SelectedIndex != indice) combo.SelectedIndex = indice;
                LimpiarError();
            }
            catch (ArgumentException ex)
            {
                e.Cancel = true;
                MostrarError(ex.Message);
            }
        }

        internal void LimpiarError()
        {
            errores?.SetError(combo, "");
            ayudaError?.Hide(combo);
            ayudaError?.SetToolTip(combo, "");
            combo.ForeColor = ProductoEstilo.Texto;
            combo.AccessibleDescription = descripcion;
        }

        internal void MostrarError(string mensaje)
        {
            if (combo.FindForm() is { } formulario)
            {
                errores ??= new ErrorProvider(formulario) { BlinkStyle = ErrorBlinkStyle.NeverBlink };
                errores.SetError(combo, mensaje);
            }
            if (ayudaError is null)
            {
                ayudaError = new ToolTip { OwnerDraw = true };
                ayudaError.Popup += (_, e) =>
                {
                    string texto = ayudaError.GetToolTip(e.AssociatedControl) ?? "";
                    var medida = TextRenderer.MeasureText(texto, combo.Font, new Size(360, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    e.ToolTipSize = new Size(medida.Width + 16, medida.Height + 16);
                };
                ayudaError.Draw += (_, e) =>
                {
                    using var fondo = new SolidBrush(ProductoEstilo.FondoError);
                    e.Graphics.FillRectangle(fondo, e.Bounds);
                    using var borde = new Pen(ProductoEstilo.Error);
                    e.Graphics.DrawRectangle(borde, 0, 0, e.Bounds.Width - 1, e.Bounds.Height - 1);
                    TextRenderer.DrawText(e.Graphics, e.ToolTipText, combo.Font, Rectangle.Inflate(e.Bounds, -8, -8),
                        ProductoEstilo.Error, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                };
            }
            ayudaError.SetToolTip(combo, mensaje);
            if (combo.IsHandleCreated && combo.Visible) ayudaError.Show(mensaje, combo, 0, combo.Height, 5000);
            MensajesInterfaz.ErrorCampo(combo, mensaje);
        }
    }
}
