using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Config {
  // Abre um programa pelo Explorer que já está na área de trabalho, para ele nascer sem a permissão de administrador da barra.
  static class Comum {
    [ComImport, Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")] class ShellWindows { }
    [ComImport, Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    interface IShellWindows { void a(); void b(); void c(); void d(); void e(); void f(); void g(); void h(); [return: MarshalAs(UnmanagedType.IDispatch)] object FindWindowSW([In] ref object loc, [In] ref object raiz, int classe, out int hw, int op); }
    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IServico { [PreserveSig] int QueryService(ref Guid s, ref Guid i, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellBrowser { void a(); void b(); void c(); void d(); void e(); void f(); void g(); void h(); void i(); void j(); void k(); void l(); [PreserveSig] int QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object v); }
    [ComImport, Guid("000214E3-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellView { void a(); void b(); void c(); void d(); void e(); void f(); void g(); void h(); void i(); void j(); void k(); void l(); [PreserveSig] int GetItemObject(uint n, ref Guid i, [MarshalAs(UnmanagedType.IDispatch)] out object o); }
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int p);

    static object Shell() {
      object loc = 0, vazio = null; int h; var w = (IShellWindows)new ShellWindows(); object d = w.FindWindowSW(ref loc, ref vazio, 8, out h, 1); if (d == null) return null;
      Guid sid = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"), ib = typeof(IShellBrowser).GUID, idisp = new Guid("00020400-0000-0000-C000-000000000046"); object b, v, f; if (((IServico)d).QueryService(ref sid, ref ib, out b) != 0 || ((IShellBrowser)b).QueryActiveShellView(out v) != 0 || ((IShellView)v).GetItemObject(0, ref idisp, out f) != 0) return null;
      return f.GetType().InvokeMember("Application", BindingFlags.GetProperty, null, f, null);
    }
    // ---- modo completo: sem o Explorer, quem abre é o ajudante, que entrou no Windows como usuário comum.
    static readonly string Cano = "InterfaceKauanAbrir" + Process.GetCurrentProcess().SessionId;
    static string Pedir(string cmd, string a, string b, string c, int ms) {
      using (var p = new NamedPipeClientStream(".", Cano, PipeDirection.InOut)) { p.Connect(ms); AllowSetForegroundWindow(-1); var w = new BinaryWriter(p); w.Write(cmd); w.Write(a ?? ""); w.Write(b ?? ""); w.Write(c ?? ""); w.Flush(); return new BinaryReader(p).ReadString(); }
    }
    static bool PeloAjudante(string cmd, string a, string b, string c) {
      string r = null; for (int v = 0; v < 2 && r == null; v++) try { r = Pedir(cmd, a, b, c, v == 0 ? 700 : 5000); } catch (Exception e) { if (v == 0) Casca.ChamarAjudante(); else Dados.Erro(e); }
      if (r == null) return false; if (r != "ok") throw new Falha(r); return true;
    }
    public static bool Explorer() { try { return PeloAjudante("explorer", "", "", ""); } catch { return false; } }
    public static bool Pacote(string aumid) { return PeloAjudante("pacote", aumid, "", ""); }
    [ComImport, Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")] class Ativador { }
    [ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAtivador { [PreserveSig] int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string id, [MarshalAs(UnmanagedType.LPWStr)] string args, int op, out int pid); }
    static string Atender(string cmd, string a, string b, string c) {
      string r = "O programa demorou demais para responder."; var t = new Thread(() => {
        try {
          if (cmd == "explorer") Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"));
          else if (cmd == "pacote") { int pid, hr = ((IAtivador)new Ativador()).ActivateApplication(a, null, 0, out pid); if (hr != 0) { Dados.Erro(new Exception("pacote " + a + " 0x" + hr.ToString("X8"))); Sh.Abrir("shell:AppsFolder\\" + a); } }
          else Sh.Abrir(a, b == "" ? null : b, null, c == "" ? null : c);
          r = "ok";
        } catch (Exception e) { r = Ui.Msg(e); }
      }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(15000); return r;
    }
    // Fica esperando pedidos até o fim da sessão.
    public static void Servir() {
      while (true) try {
        using (var p = new NamedPipeServerStream(Cano, PipeDirection.InOut, 1)) { p.WaitForConnection(); var l = new BinaryReader(p); string cmd = l.ReadString(), a = l.ReadString(), b = l.ReadString(), c = l.ReadString(); var w = new BinaryWriter(p); w.Write(Atender(cmd, a, b, c)); w.Flush(); p.WaitForPipeDrain(); }
      } catch (IOException) { Thread.Sleep(300); } catch (Exception e) { Dados.Erro(e); Thread.Sleep(1000); }
    }

    public static bool Abrir(string arq, string args, string dir) {
      if (Prog.Completo) return PeloAjudante("abrir", arq, args, dir);
      try { var s = Shell(); if (s == null) return false; AllowSetForegroundWindow(-1); s.GetType().InvokeMember("ShellExecute", BindingFlags.InvokeMethod, null, s, new object[] { arq, args ?? "", dir ?? "", "", 1 }); return true; }
      catch (Exception e) { Dados.Erro(e); return false; }
    }
  }
}
