using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Config {
  // Tamanho da tela lido na hora. Os valores do WPF ficam guardados e podem estar velhos logo depois de uma troca.
  static class Telas {
    static readonly double fator = SystemParameters.PrimaryScreenWidth / Math.Max(1, Win.GetSystemMetrics(0));
    public static double L { get { return Win.GetSystemMetrics(0) * fator; } } public static double A { get { return Win.GetSystemMetrics(1) * fator; } }
    // Escala escolhida no Windows. -1 quando não dá para saber.
    static int Escala() {
#if TESTE
      try { var f = System.IO.Path.Combine(Dados.Pasta, "escala.txt"); if (System.IO.File.Exists(f)) return int.Parse(System.IO.File.ReadAllText(f).Trim()); } catch { }
#endif
      try { List<int> o; int a, r; return Tela.Escala(out o, out a, out r) && a >= 0 && a < o.Count ? o[a] : -1; } catch { return -1; }
    }
    static readonly int escala0 = Escala(); static int vezes; static string antes = Medida();
    public static void Iniciar() { if (escala0 < -1 || fator <= 0 || antes == "") throw new InvalidOperationException(); } static string Medida() { return Win.GetSystemMetrics(0) + "x" + Win.GetSystemMetrics(1); }
    // Verdadeiro uma vez a cada mudança de resolução.
    public static bool Mudou() { var m = Medida(); if (m == antes) return false; antes = m; return true; }
    // Durante um jogo com resolução própria nada é refeito. Avisa uma vez quando a tela volta e fica parada.
    static bool agitou; static string vista = antes; static int paradas; public static void Agitar() { agitou = true; paradas = 0; }
    public static bool Voltou() { var m = Medida(); if (m != vista) { vista = m; Agitar(); } if (!agitou) return false; if (Tela.Temporaria) { paradas = 0; return false; } if (++paradas < 2) return false; agitou = false; return true; }
    // A escala vale para o processo inteiro desde que ele abre, por isso pede reabertura. O Windows muda a escala sozinho em resoluções baixas, então só conta com a tela parada e fora de jogo.
    static int ultima = -1; public static bool EscalaMudou() { int e = Escala(); if (e < 0 || escala0 < 0 || e == escala0 || agitou || Tela.Temporaria) { vezes = 0; return false; } if (e != ultima) { ultima = e; vezes = 0; return false; } return ++vezes >= 3; }
    // Depois de um jogo em tela cheia a placa de vídeo pode perder o que já estava desenhado; isto refaz tudo.
    public static void Redesenhar(Window w) { var s = PresentationSource.FromVisual(w) as System.Windows.Interop.HwndSource; if (s == null || s.CompositionTarget == null) return; if (RenderOptions.ProcessRenderMode == System.Windows.Interop.RenderMode.SoftwareOnly) { w.InvalidateVisual(); RedrawWindow(s.Handle, IntPtr.Zero, IntPtr.Zero, 0x185); return; } var t = s.CompositionTarget; var a = t.RenderMode; t.RenderMode = System.Windows.Interop.RenderMode.SoftwareOnly; w.InvalidateVisual(); w.UpdateLayout(); w.Dispatcher.BeginInvoke((Action)(() => { try { t.RenderMode = a; w.InvalidateVisual(); RedrawWindow(s.Handle, IntPtr.Zero, IntPtr.Zero, 0x185); } catch { } }), System.Windows.Threading.DispatcherPriority.ApplicationIdle); }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool RedrawWindow(IntPtr h, IntPtr r, IntPtr g, int f);
  }
}
