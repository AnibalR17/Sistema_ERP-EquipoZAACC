using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Sistema_ERP.Vistas
{
    public partial class PantallaProductos : FormularioTematico
    {
        public PantallaProductos()
        {
            InitializeComponent();
            if (Sistema_ERP.ModoDiseno.Activo(this)) return;
            ConfigurarPresentacion();
            txtBuscar.PlaceholderText = "Buscar por cualquier dato del producto…";
            txtBuscar.TextChanged += (_, _) => FiltrarProductos();
            RecargaManual.Agregar(pnlAcciones, CargarDatos);
            PermisosInterfaz.Configurar(this, Modulos.productos, btnDesactivar);
            btnDesactivar.Click += BtnDesactivar_Click;
        }

        private void PantallaProductos_Load(object sender, EventArgs e)
        {
            if (Sistema_ERP.ModoDiseno.Activo(this)) return;
            ConfigurarEstiloGrid();
            CargarDatos();
        }

        private void ConfigurarEstiloGrid()
        {
            dgvProductos.RowHeadersVisible = false;
            dgvProductos.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgvProductos.GridColor = Color.FromArgb(235, 235, 235);
            dgvProductos.EnableHeadersVisualStyles = false;
            dgvProductos.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgvProductos.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(250, 250, 250);
            dgvProductos.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(100, 100, 100);
            dgvProductos.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgvProductos.ColumnHeadersHeight = 40;

            dgvProductos.DefaultCellStyle.BackColor = Color.White;
            dgvProductos.DefaultCellStyle.ForeColor = Color.Black;
            dgvProductos.DefaultCellStyle.SelectionBackColor = Color.FromArgb(240, 240, 240);
            dgvProductos.DefaultCellStyle.SelectionForeColor = Color.Black;
            dgvProductos.RowTemplate.Height = 45;
            dgvProductos.AllowUserToAddRows = false;
            dgvProductos.AllowUserToDeleteRows = false;
            dgvProductos.ReadOnly = true;
            dgvProductos.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        private void CargarDatos()
        {
            try
            {
                dgvProductos.DataSource = ProductoDatos.Listar();
                foreach (DataGridViewColumn columna in dgvProductos.Columns)
                    columna.HeaderText = columna.DataPropertyName switch
                    {
                        "id_producto" => "ID de producto", "codigo_barras" => "Código de barras",
                        "nombre" => "Nombre", "categoria" => "Categoría", "stock_actual" => "Stock actual",
                        "precio_unitario" => "Precio unitario", "id_categoria" => "ID de categoría",
                        "id_proveedor" => "ID de proveedor", "activo" => "Activo",
                        "motivo_desactivacion" => "Motivo de desactivación", _ => columna.HeaderText
                    };
                FiltrarProductos();
            }
            catch (Exception ex)
            {
                MensajesInterfaz.Mostrar("Error al cargar productos: " + ex.Message);
            }
        }

        private void FiltrarProductos()
        {
            if (dgvProductos.DataSource is DataTable datos) BusquedaDatos.Filtrar(datos.DefaultView, txtBuscar.Text, dgvProductos);
        }

        private void BtnDesactivar_Click(object? sender, EventArgs e)
        {
            if (dgvProductos.CurrentRow?.DataBoundItem is not DataRowView fila)
            {
                MensajesInterfaz.Mostrar(this, "Seleccione un registro de la tabla.", "Desactivar");
                return;
            }
            using var dialogo = new MotivoDesactivacion(Convert.ToString(fila["nombre"]) ?? "", "producto");
            if (dialogo.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                if (!ProductoDatos.Desactivar(Convert.ToInt32(fila["id_producto"]), dialogo.Motivo))
                    MensajesInterfaz.Mostrar(this, "El registro ya está inactivo o no está disponible.", "Desactivar");
                CargarDatos();
            }
            catch (Exception)
            {
                MensajesInterfaz.Mostrar(this, "No se pudo desactivar el registro.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void pnlInfo_Paint(object sender, PaintEventArgs e)
        {
            DibujarPanelRedondeado(e.Graphics, pnlInfo.ClientRectangle, 12, pnlInfo.BackColor, Color.Transparent);
        }

        private void pnlContenedorGrid_Paint(object sender, PaintEventArgs e)
        {
            DibujarPanelRedondeado(e.Graphics, pnlContenedorGrid.ClientRectangle, 18, pnlContenedorGrid.BackColor, ProductoEstilo.Borde);
        }

        private void DibujarPanelRedondeado(Graphics g, Rectangle bounds, int radius, Color backColor, Color borderColor)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d - 1, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d - 1, bounds.Bottom - d - 1, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d - 1, d, d, 90, 90);
            path.CloseFigure();

            using (SolidBrush brush = new SolidBrush(backColor))
            {
                g.FillPath(brush, path);
            }

            if (borderColor != Color.Transparent)
            {
                using (Pen pen = new Pen(borderColor, 1))
                {
                    g.DrawPath(pen, path);
                }
            }
        }

        private void Btn_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Button btn) EstiloBotones.Actualizar(btn);
        }

        private void Btn_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Button btn) EstiloBotones.Actualizar(btn);
        }
    }
}
