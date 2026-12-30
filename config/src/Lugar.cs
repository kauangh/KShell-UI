using System;
using System.Runtime.InteropServices;

// Usado por todos os programas do KShell UI.
static class Lugar {
    // ---- janelas sempre ao alcance: o que passar do espaço livre encolhe e a barra de título nunca fica fora da tela.
    [StructLayout(LayoutKind.Sequential)] struct QUADRO { public int l, t, r, b; }
    [StructLayout(LayoutKind.Sequential)] struct MONITOR { public int n; public QUADRO tela, livre; public int f; }
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, int f); [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] static extern bool GetMonitorInfo(IntPtr m, ref MONITOR i); [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out QUADRO r); [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int t, int f); [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h); [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    public static void Caber(IntPtr h, bool inteira = false) {
      if (h == IntPtr.Zero || IsIconic(h) || IsZoomed(h)) return; var m = new MONITOR(); m.n = Marshal.SizeOf(m); QUADRO r; if (!GetMonitorInfo(MonitorFromWindow(h, 2), ref m) || !GetWindowRect(h, out r)) return; var a = m.livre;
      // Um jogo que troca a resolução pode deixar o espaço livre com o tamanho errado; nesse caso vale a tela toda.
      if (a.b - a.t < (m.tela.b - m.tela.t) * 6 / 10 || a.r - a.l < (m.tela.r - m.tela.l) * 6 / 10) a = m.tela; int w = r.r - r.l, t = r.b - r.t; if (w > a.r - a.l + 24) w = a.r - a.l; if (t > a.b - a.t + 24) t = a.b - a.t; int x = r.l, y = r.t; bool enc = w != r.r - r.l || t != r.b - r.t;
      if (enc || y < a.t) y = Math.Max(a.t, Math.Min(y, a.b - t)); else if (y > a.b - 40) y = a.b - t; if (inteira && !enc && r.b > a.b + 16) y = Math.Max(a.t, a.b - t); if (enc || inteira && (x < a.l - 12 || r.r > a.r + 12)) x = Math.Max(a.l, Math.Min(x, a.r - w)); else if (r.r < a.l + 120) x = a.l; else if (r.l > a.r - 120) x = a.r - w; if (enc || x != r.l || y != r.t) SetWindowPos(h, IntPtr.Zero, x, y, w, t, 0x14);
    }
    // Confere ao abrir, ao voltar para a janela e depois que a resolução ou o espaço livre mudam.
    public static void SempreCaber(System.Windows.Window w) {
      IntPtr h = IntPtr.Zero; var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) }; t.Tick += (o, e) => { t.Stop(); try { Caber(h, true); w.InvalidateVisual(); } catch { } };
      Action ligar = () => { if (h != IntPtr.Zero) return; h = new System.Windows.Interop.WindowInteropHelper(w).Handle; if (h != IntPtr.Zero) System.Windows.Interop.HwndSource.FromHwnd(h).AddHook((IntPtr a, int m, IntPtr x, IntPtr l, ref bool ok) => { if (m == 0x7E || m == 0x1A && (int)x == 0x2F) { t.Stop(); t.Start(); } return IntPtr.Zero; }); }; w.SourceInitialized += (o, e) => ligar(); ligar(); w.Loaded += (o, e) => { ligar(); Caber(h, true); t.Start(); }; w.Activated += (o, e) => { if (w.IsLoaded) Caber(h); };
    }
}
