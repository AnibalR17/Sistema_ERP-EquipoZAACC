namespace Sistema_ERP
{
    internal static class ProductoEstilo
    {
        internal static bool Oscuro { get; set; }
        // Albor: blanco y azul cobalto, con naranja amanecer como acento.
        internal static Color Fondo => Oscuro ? Color.FromArgb(14, 23, 38) : Color.FromArgb(244, 247, 252);
        internal static Color Superficie => Oscuro ? Color.FromArgb(23, 35, 56) : Color.White;
        internal static Color Lateral => Oscuro ? Color.FromArgb(17, 29, 48) : Color.White;
        internal static Color Campo => Oscuro ? Color.FromArgb(28, 43, 67) : Color.White;
        internal static Color Suave => Oscuro ? Color.FromArgb(33, 50, 77) : Color.FromArgb(234, 240, 250);
        internal static Color Acento => Oscuro ? Color.FromArgb(56, 105, 223) : Color.FromArgb(36, 87, 214);
        internal static Color TextoAcento => Oscuro ? Color.FromArgb(141, 181, 255) : Acento;
        internal static Color AcentoHover => Oscuro ? Color.FromArgb(45, 89, 194) : Color.FromArgb(29, 70, 174);
        internal static Color Naranja => Oscuro ? Color.FromArgb(255, 171, 102) : Color.FromArgb(242, 138, 46);
        internal static Color TextoNaranja => Oscuro ? Color.FromArgb(255, 184, 117) : Color.FromArgb(166, 73, 11);
        internal static Color NaranjaSuave => Oscuro ? Color.FromArgb(59, 43, 36) : Color.FromArgb(255, 240, 223);
        internal static Color Seleccion => Oscuro ? Color.FromArgb(38, 63, 102) : Color.FromArgb(225, 235, 255);
        internal static Color TextoSeleccion => Oscuro ? Color.FromArgb(234, 242, 255) : Color.FromArgb(24, 60, 138);
        internal static Color Borde => Oscuro ? Color.FromArgb(73, 96, 127) : Color.FromArgb(189, 203, 223);
        internal static Color FondoDeshabilitado => Oscuro ? Color.FromArgb(36, 50, 74) : Color.FromArgb(229, 235, 245);
        internal static Color TextoDeshabilitado => Oscuro ? Color.FromArgb(169, 184, 204) : Color.FromArgb(82, 98, 122);
        internal static Color Exito => Oscuro ? Color.FromArgb(137, 209, 133) : Color.FromArgb(0, 100, 0);
        internal static Color Error => Oscuro ? Color.FromArgb(248, 81, 73) : Color.FromArgb(178, 34, 34);
        internal static Color FondoError => Oscuro ? Color.FromArgb(64, 37, 45) : Color.FromArgb(253, 232, 231);
        internal static Color TextoError => Oscuro ? Color.FromArgb(255, 180, 173) : Color.FromArgb(143, 29, 35);
        internal static Color SeleccionError => Oscuro ? Color.FromArgb(101, 51, 60) : Color.FromArgb(248, 204, 204);
        internal static Color TextoSecundario => Oscuro ? Color.FromArgb(169, 184, 204) : Color.FromArgb(82, 98, 122);
        internal static Color Texto => Oscuro ? Color.FromArgb(243, 246, 252) : Color.FromArgb(24, 38, 61);

        // Solo cambia los colores; conserva las medidas y la distribución del diseñador.
        internal static void ColoresBoton(Button boton, bool principal = false) =>
            EstiloBotones.Aplicar(boton, principal ? EstiloBotones.Tipo.Principal : EstiloBotones.Tipo.Secundario);

        internal static void Navegacion(Button boton, bool seleccionado) =>
            EstiloBotones.Aplicar(boton, seleccionado ? EstiloBotones.Tipo.NavegacionSeleccionada : EstiloBotones.Tipo.Navegacion);

        internal static void Boton(Button boton, bool principal = false)
        {
            ColoresBoton(boton, principal);
            boton.Font = new Font("Segoe UI", 11F);
            DisposicionControles.Boton(boton);
        }
    }
}
