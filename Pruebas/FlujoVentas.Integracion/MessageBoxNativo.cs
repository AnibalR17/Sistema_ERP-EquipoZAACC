using System.Runtime.InteropServices;
using System.Text;

internal static partial class Program
{
    private sealed record MensajeNativoObservado(string Titulo, string Texto, nint Propietario, bool BotonAceptar);

    private static (List<MensajeNativoObservado> Mensajes, bool Personalizado) ObservarMessageBoxNativo(Action accion)
    {
        var mensajes = new List<MensajeNativoObservado>();
        var vistos = new HashSet<nint>();
        bool personalizado = false;
        nint observador = 0;
        VentanasPrueba.ObservarActivacion observar = (codigo, ventana, argumento) =>
        {
            if (codigo == 5) // HCBT_ACTIVATE: controles creados antes de activar el diálogo.
            {
                // Cierra el diálogo anterior para que una regresión falle sin bloquear la suite.
                if (Control.FromHandle(ventana) is Form { Name: "dialogoError" })
                {
                    personalizado = true;
                    VentanasPrueba.PostMessage(ventana, 0x0010, 0, 0); // WM_CLOSE.
                }
                else if (VentanasPrueba.Clase(ventana) == "#32770")
                {
                    if (vistos.Add(ventana))
                    {
                        var textos = new List<string>();
                        VentanasPrueba.EnumChildWindows(ventana, (control, _) =>
                        {
                            if (VentanasPrueba.Clase(control) == "Static" && VentanasPrueba.Texto(control) is { Length: > 0 } texto)
                                textos.Add(texto);
                            return true;
                        }, 0);
                        mensajes.Add(new(VentanasPrueba.Texto(ventana), string.Join(Environment.NewLine, textos),
                            VentanasPrueba.GetWindow(ventana, 4), VentanasPrueba.GetDlgItem(ventana, 1) != 0));
                    }
                    VentanasPrueba.PostMessage(ventana, 0x0010, 0, 0); // WM_CLOSE, compatible con ambos temas de Windows.
                }
            }
            return VentanasPrueba.CallNextHookEx(observador, codigo, ventana, argumento);
        };
        observador = VentanasPrueba.SetWindowsHookEx(5, observar, 0, VentanasPrueba.GetCurrentThreadId()); // WH_CBT, solo este hilo de pruebas.
        if (observador == 0) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        try { accion(); }
        finally
        {
            VentanasPrueba.UnhookWindowsHookEx(observador);
            GC.KeepAlive(observar);
        }
        return (mensajes, personalizado);
    }

    private static class VentanasPrueba
    {
        internal delegate bool EnumerarVentana(nint ventana, nint argumento);
        internal delegate nint ObservarActivacion(int codigo, nint ventana, nint argumento);

        [DllImport("kernel32.dll")]
        internal static extern uint GetCurrentThreadId();
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        internal static extern nint SetWindowsHookEx(int tipo, ObservarActivacion observar, nint modulo, uint hilo);
        [DllImport("user32.dll")]
        internal static extern bool UnhookWindowsHookEx(nint observador);
        [DllImport("user32.dll")]
        internal static extern nint CallNextHookEx(nint observador, int codigo, nint ventana, nint argumento);
        [DllImport("user32.dll")]
        internal static extern bool EnumChildWindows(nint padre, EnumerarVentana enumerar, nint argumento);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(nint ventana, StringBuilder texto, int capacidad);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(nint ventana, StringBuilder texto, int capacidad);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextLength(nint ventana);
        [DllImport("user32.dll")]
        internal static extern nint GetWindow(nint ventana, uint relacion);
        [DllImport("user32.dll")]
        internal static extern nint GetDlgItem(nint ventana, int identificador);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern bool PostMessage(nint ventana, uint mensaje, nint parametro, nint datos);

        internal static string Clase(nint ventana)
        {
            var texto = new StringBuilder(256);
            GetClassName(ventana, texto, texto.Capacity);
            return texto.ToString();
        }

        internal static string Texto(nint ventana)
        {
            var texto = new StringBuilder(GetWindowTextLength(ventana) + 1);
            GetWindowText(ventana, texto, texto.Capacity);
            return texto.ToString();
        }
    }
}
