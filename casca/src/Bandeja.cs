using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Media;

namespace Config {
  class IconeBandeja { public IntPtr H; public uint Id; public Guid G; public int Msg, Versao; public string Dica = ""; public ImageSource Img; public bool Oculto; public IntPtr HIcone; }

  // Recebe os ícones que os programas mandam para perto do relógio, como a barra original faz.
  static class Bandeja {
    delegate IntPtr Proc(IntPtr h, int m, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct CLASSE { public int t, estilo; public Proc proc; public int a, b; public IntPtr inst, ic, cur, fundo; public string menu, nome; public IntPtr ic2; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern short RegisterClassEx(ref CLASSE c);
    // Sem isto, programas comuns não conseguem mandar o ícone deles para uma barra que roda como administrador.
    [DllImport("user32.dll")] static extern bool ChangeWindowMessageFilterEx(IntPtr h, int m, int a, IntPtr i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateWindowEx(int ex, string c, string t, int s, int x, int y, int w, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr l);
    [DllImport("user32.dll", EntryPoint = "DefWindowProcW")] static extern IntPtr DefWindowProc(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string s);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, IntPtr l, int f, int t, out IntPtr r);
    [DllImport("user32.dll")] static extern bool SendNotifyMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int p);
    [DllImport("user32.dll")] static extern IntPtr CopyIcon(IntPtr h);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string s);
    static Proc guarda; static IntPtr jan; public static readonly List<IconeBandeja> Icones = new List<IconeBandeja>(); public static event Action Mudou; public static Action<string, string, ImageSource, Action> Aviso;

    public static void Iniciar() {
      guarda = Receber; var inst = GetModuleHandle(null); foreach (var n in new[] { "Shell_TrayWnd", "TrayNotifyWnd" }) { var c = new CLASSE { proc = guarda, inst = inst, nome = n }; c.t = Marshal.SizeOf(c); RegisterClassEx(ref c); }
      int w = Win.GetSystemMetrics(0), h = Win.GetSystemMetrics(1); jan = CreateWindowEx(0x88 | 0x8000000, "Shell_TrayWnd", "", unchecked((int)0x86000000), 0, h - 1, w, 1, IntPtr.Zero, IntPtr.Zero, inst, IntPtr.Zero); if (jan == IntPtr.Zero) return; foreach (var x in new[] { 0x4A, 0x400, 0x401 }) ChangeWindowMessageFilterEx(jan, x, 1, IntPtr.Zero); CreateWindowEx(0, "TrayNotifyWnd", null, 0x46000000, 0, 0, w, 1, jan, IntPtr.Zero, inst, IntPtr.Zero); Topo(); SendNotifyMessage((IntPtr)0xffff, RegisterWindowMessage("TaskbarCreated"), IntPtr.Zero, IntPtr.Zero);
    }
    public static void Topo() { if (jan != IntPtr.Zero) Jans.SetWindowPos(jan, (IntPtr)(-1), 0, 0, 0, 0, 0x13); }
    public static void Parar() { if (jan != IntPtr.Zero) DestroyWindow(jan); jan = IntPtr.Zero; }

    static IntPtr Receber(IntPtr h, int m, IntPtr w, IntPtr l) {
      if (m != 0x4A) return DefWindowProc(h, m, w, l);
      try {
        IntPtr tipo = Marshal.ReadIntPtr(l); int tam = Marshal.ReadInt32(l, 8); IntPtr p = Marshal.ReadIntPtr(l, 16); bool ok = false; if (tipo == (IntPtr)1 && tam >= 288) ok = Tratar(p, tam);
        var o = Jans.BarraOriginal(); if (o != IntPtr.Zero) { IntPtr r; SendMessageTimeout(o, m, w, l, 2, 1500, out r); return ok ? (IntPtr)1 : r; } return (IntPtr)(ok ? 1 : 0);
      } catch (Exception e) { Dados.Erro(e); return IntPtr.Zero; }
    }
    static bool Tratar(IntPtr p, int tam) {
      int msg = Marshal.ReadInt32(p, 4); IntPtr hw = (IntPtr)(uint)Marshal.ReadInt32(p, 12); uint id = (uint)Marshal.ReadInt32(p, 16); int f = Marshal.ReadInt32(p, 20); var g = Guid.Empty; if ((f & 0x20) != 0 && tam >= 960) g = (Guid)Marshal.PtrToStructure(p + 944, typeof(Guid));
      var i = Icones.Find(x => g != Guid.Empty ? x.G == g : x.H == hw && x.Id == id); if (msg == 2) { if (i != null) { Icones.Remove(i); Avisar(); } return i != null; } if (msg == 4) { if (i != null && tam >= 812) i.Versao = Marshal.ReadInt32(p, 808); return i != null; } if (msg != 0 && msg != 1) return true;
      if (i == null) { if (msg == 1) return false; i = new IconeBandeja { H = hw, Id = id, G = g }; Icones.Add(i); } i.H = hw; i.Id = id;
      if ((f & 1) != 0) i.Msg = Marshal.ReadInt32(p, 24); if ((f & 2) != 0) { i.HIcone = (IntPtr)(uint)Marshal.ReadInt32(p, 28); i.Img = Sh.DeIcone(i.HIcone, false); } if ((f & 4) != 0) i.Dica = Marshal.PtrToStringUni(p + 32, 128).Split('\0')[0]; if ((f & 8) != 0 && tam >= 296 && (Marshal.ReadInt32(p, 292) & 1) != 0) i.Oculto = (Marshal.ReadInt32(p, 288) & 1) != 0;
      if ((f & 0x10) != 0 && tam >= 940 && Aviso != null) { string t = Marshal.PtrToStringUni(p + 296, 256).Split('\0')[0], a = Marshal.PtrToStringUni(p + 812, 64).Split('\0')[0]; var q = i; if (t != "" || a != "") Aviso(a, t, i.Img, () => Enviar(q, 0x405)); } Avisar(); return true;
    }
    static void Avisar() { if (Mudou != null) Mudou(); }
    public static void Limpar() { if (Icones.RemoveAll(x => !Jans.IsWindow(x.H)) > 0) Avisar(); }
    static void Enviar(IconeBandeja i, int ev) { PONTO c; Jans.GetCursorPos(out c); int w = (c.X & 0xffff) | c.Y << 16; if (i.Versao >= 4) Jans.PostMessage(i.H, i.Msg, (IntPtr)w, (IntPtr)(ev | (int)(i.Id & 0xffff) << 16)); else Jans.PostMessage(i.H, i.Msg, (IntPtr)i.Id, (IntPtr)ev); }
    public static void Clique(IconeBandeja i, bool direito, bool duplo) { int p; Jans.GetWindowThreadProcessId(i.H, out p); AllowSetForegroundWindow(p); if (direito) { Enviar(i, 0x204); Enviar(i, 0x205); if (i.Versao >= 3) Enviar(i, 0x7B); } else { Enviar(i, duplo ? 0x203 : 0x201); Enviar(i, 0x202); if (i.Versao >= 3 && !duplo) Enviar(i, 0x400); } }
    public static void Mover(IconeBandeja i) { Enviar(i, 0x200); }
  }
}
