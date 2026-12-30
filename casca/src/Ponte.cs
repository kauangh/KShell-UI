using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Threading;

namespace Config {
  // "Mostrar na pasta" dos navegadores: o Windows abre a pasta pelo comando registrado e depois procura a janela dela
  // na lista de janelas de pasta, para dizer qual arquivo selecionar. Sem uma janela na lista, quem pediu espera à toa.
  [ComImport, Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
  interface IJanelasPasta {
    int Count { get; }
    [return: MarshalAs(UnmanagedType.IDispatch)] object Item([MarshalAs(UnmanagedType.Struct)] object i);
    [return: MarshalAs(UnmanagedType.IUnknown)] object Enum();
    int Register([MarshalAs(UnmanagedType.IDispatch)] object o, int h, int classe);
    int RegisterPending(int fio, [In, MarshalAs(UnmanagedType.Struct)] ref object loc, [In, MarshalAs(UnmanagedType.Struct)] ref object raiz, int classe);
    void Revoke(int c);
    void OnNavigate(int c, [In, MarshalAs(UnmanagedType.Struct)] ref object loc);
  }
  [ComImport, Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")] class JanelasPasta { }

  [ComVisible(true), Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  public interface IServicoP { [PreserveSig] int QueryService(ref Guid s, ref Guid i, out IntPtr o); }
  [ComVisible(true), Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  public interface INavegador {
    [PreserveSig] int GetWindow(out IntPtr h); [PreserveSig] int Ajuda(int m); [PreserveSig] int InserirMenus(IntPtr m, IntPtr g); [PreserveSig] int PorMenu(IntPtr m, IntPtr r, IntPtr h); [PreserveSig] int TirarMenus(IntPtr m); [PreserveSig] int Estado(IntPtr s); [PreserveSig] int Modal(int m); [PreserveSig] int Acelerador(IntPtr m, short id);
    [PreserveSig] int BrowseObject(IntPtr pidl, uint op); [PreserveSig] int Fluxo(int m, out IntPtr s); [PreserveSig] int Controle(uint id, out IntPtr h); [PreserveSig] int Mensagem(uint id, uint m, IntPtr w, IntPtr l, out IntPtr r); [PreserveSig] int QueryActiveShellView(out IntPtr v); [PreserveSig] int Ativa(IntPtr v); [PreserveSig] int Botoes(IntPtr b, uint n, uint op);
  }
  [ComVisible(true), Guid("000214E3-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  public interface IVista {
    [PreserveSig] int GetWindow(out IntPtr h); [PreserveSig] int Ajuda(int m); [PreserveSig] int Acelerador(IntPtr m); [PreserveSig] int Modal(int m); [PreserveSig] int Ativar(uint e); [PreserveSig] int Refresh(); [PreserveSig] int Criar(IntPtr a, IntPtr f, IntPtr b, IntPtr r, out IntPtr h); [PreserveSig] int Destruir(); [PreserveSig] int Info(IntPtr f); [PreserveSig] int Paginas(int r, IntPtr f, IntPtr l); [PreserveSig] int Salvar();
    [PreserveSig] int SelectItem(IntPtr pidl, uint op); [PreserveSig] int GetItemObject(uint n, ref Guid i, out IntPtr o);
  }

  [ComVisible(true), ClassInterface(ClassInterfaceType.AutoDispatch)]
  public class Ponte : IServicoP, INavegador, IVista {
    [DllImport("shell32.dll")] static extern int ILGetSize(IntPtr p);
    [DllImport("shell32.dll")] static extern IntPtr ILCombine(IntPtr a, IntPtr b);
    [DllImport("shell32.dll")] static extern void ILFree(IntPtr p);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHGetNameFromIDList(IntPtr p, uint t, out IntPtr s);
    [DllImport("kernel32.dll")] static extern int GetCurrentThreadId();
    const int Nao = unchecked((int)0x80004001), SemInterface = unchecked((int)0x80004002);
    IntPtr h; readonly Action<string> selecionar, ir; string pasta; IJanelasPasta js; int cookie; Dispatcher fio;

    internal Ponte(IntPtr h, string pasta, Action<string> selecionar, Action<string> ir) {
      this.h = h; this.pasta = pasta; this.selecionar = selecionar; this.ir = ir;
      // Fio próprio: se o Windows demorar para responder, a janela não trava.
      var t = new Thread(() => { try { fio = Dispatcher.CurrentDispatcher; try { Registrar(); } catch (Exception e) { js = null; Dados.Erro(e); } Dispatcher.Run(); } catch (Exception e) { Dados.Erro(e); } }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    static object Local(string p) { var i = Sh.Pidl(p); if (i == IntPtr.Zero) return null; try { var b = new byte[ILGetSize(i)]; Marshal.Copy(i, b, 0, b.Length); return b; } finally { ILFree(i); } }
    void Registrar() {
      object l = Local(pasta), nada = null; if (l == null) return; js = (IJanelasPasta)new JanelasPasta(); const int Classe = 1; string erro = ""; int c = 0; try { c = js.RegisterPending(GetCurrentThreadId(), ref l, ref nada, Classe); } catch (Exception e) { erro = " espera: 0x" + e.HResult.ToString("X8"); }
      foreach (int k in new[] { Classe, 0, 2 }) try { cookie = js.Register(this, h.ToInt32(), k); if (cookie != 0) break; } catch (Exception e) { erro += " classe " + k + ": " + e.GetType().Name + " 0x" + e.HResult.ToString("X8"); }
      if (cookie == 0) { if (c != 0) try { js.Revoke(c); } catch { } js = null; Dados.Erro(new Exception("mostrar na pasta 3.1.0: janela " + h + erro)); return; }
#if TESTE
      File.AppendAllText(@"C:\ponte-h.txt", "registrada: " + cookie + erro + "\r\n");
#endif
      js.OnNavigate(cookie, ref l);
    }
#if TESTE
    // Percorre a tabela de funções como um programa de fora faria.
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Qs(IntPtr o, ref Guid s, ref Guid i, out IntPtr r); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Qv(IntPtr o, out IntPtr r); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Si(IntPtr o, IntPtr p, uint f); [DllImport("shell32.dll")] static extern IntPtr ILFindLastID(IntPtr p);
    static T Fn<T>(IntPtr o, int n) { return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), n * IntPtr.Size), typeof(T)); }
    internal void Simular(string nome) { Guid sp = new Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), top = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"), sb = new Guid("000214E2-0000-0000-C000-000000000046"); IntPtr d = Marshal.GetIDispatchForObject(this), q, b, v; int x = Marshal.QueryInterface(d, ref sp, out q), y = Fn<Qs>(q, 3)(q, ref top, ref sb, out b), z = Fn<Qv>(b, 15)(b, out v), k = Fn<Si>(v, 14)(v, ILFindLastID(Sh.Pidl(Path.Combine(pasta, nome))), 0x1D); File.WriteAllText(@"C:\ponte-r.txt", x + " " + y + " " + z + " " + k); }
#endif
    void Fazer(Action a) { var f = fio; if (f != null) f.BeginInvoke((Action)(() => { try { if (js != null) a(); } catch (Exception e) { Dados.Erro(e); } })); }
    internal void Navegou(string p) { if (p.Length < 2 || p[1] != ':' && !p.StartsWith("\\\\")) p = "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}"; Fazer(() => { if (p == pasta) return; pasta = p; object l = Local(p); if (l != null) js.OnNavigate(cookie, ref l); }); }
    internal void Fechar() { var f = fio; if (f == null) return; try { f.Invoke((Action)(() => { if (js != null && cookie != 0) js.Revoke(cookie); js = null; }), TimeSpan.FromSeconds(1)); } catch { } }

    static string Nome(IntPtr p, uint t) { IntPtr s; if (SHGetNameFromIDList(p, t, out s) != 0) return null; try { return Marshal.PtrToStringUni(s); } finally { Marshal.FreeCoTaskMem(s); } }
    int Obter(ref Guid i, out IntPtr o) { var u = Marshal.GetIUnknownForObject(this); try { return Marshal.QueryInterface(u, ref i, out o); } finally { Marshal.Release(u); } }
    public int QueryService(ref Guid s, ref Guid i, out IntPtr o) { return Obter(ref i, out o); }
    public int QueryActiveShellView(out IntPtr v) { var g = typeof(IVista).GUID; return Obter(ref g, out v); }
    public int GetWindow(out IntPtr r) { r = h; return 0; }
    public int BrowseObject(IntPtr p, uint op) { if ((op & 0xF000) != 0 || p == IntPtr.Zero) return Nao; string c = Nome(p, 0x80028000); if (c == null) return Nao; ir(c); return 0; }
    public int SelectItem(IntPtr p, uint op) {
      try { if (p == IntPtr.Zero || (op & 1) == 0) return 0; var b = Sh.Pidl(pasta); if (b == IntPtr.Zero) return 0; var t = ILCombine(b, p); string n = Nome(t, 0x80018001); ILFree(t); ILFree(b); if (!string.IsNullOrEmpty(n)) selecionar(Path.GetFileName(n)); } catch (Exception e) { Dados.Erro(e); } return 0;
    }
    public int Refresh() { return 0; } public int Ativar(uint e) { return 0; } public int Salvar() { return 0; } public int Destruir() { return 0; } public int Info(IntPtr f) { return Nao; } public int Paginas(int r, IntPtr f, IntPtr l) { return Nao; } public int Criar(IntPtr a, IntPtr f, IntPtr b, IntPtr r, out IntPtr j) { j = IntPtr.Zero; return Nao; } public int GetItemObject(uint n, ref Guid i, out IntPtr o) { o = IntPtr.Zero; return SemInterface; }
    public int Ajuda(int m) { return Nao; } public int InserirMenus(IntPtr m, IntPtr g) { return Nao; } public int PorMenu(IntPtr m, IntPtr r, IntPtr j) { return Nao; } public int TirarMenus(IntPtr m) { return Nao; } public int Estado(IntPtr s) { return 0; } public int Modal(int m) { return 0; } public int Acelerador(IntPtr m, short id) { return 1; } public int Acelerador(IntPtr m) { return 1; } public int Fluxo(int m, out IntPtr s) { s = IntPtr.Zero; return Nao; } public int Controle(uint id, out IntPtr j) { j = IntPtr.Zero; return Nao; } public int Mensagem(uint id, uint m, IntPtr w, IntPtr l, out IntPtr r) { r = IntPtr.Zero; return Nao; } public int Ativa(IntPtr v) { return 0; } public int Botoes(IntPtr b, uint n, uint op) { return Nao; }
  }

  // Programas que chamam o explorer.exe direto não passam pelo comando registrado. No modo completo, a janela dele é
  // trocada pela da interface: mesma pasta, mesmo arquivo selecionado. O Painel de Controle e afins ficam como estão.
  static class Troca {
    delegate void Aviso(IntPtr g, uint ev, IntPtr h, int obj, int filho, uint fio, uint hora);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr m, Aviso f, uint p, uint t, uint op);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    static Aviso guarda; static readonly HashSet<IntPtr> vistas = new HashSet<IntPtr>();
    public static void Iniciar() { guarda = Apareceu; SetWinEventHook(0x8002, 0x8002, IntPtr.Zero, guarda, 0, 0, 2); }
    static void Apareceu(IntPtr g, uint ev, IntPtr h, int obj, int filho, uint fio, uint hora) {
      if (obj != 0 || filho != 0 || h == IntPtr.Zero) return; var s = new StringBuilder(64); GetClassName(h, s, 64); if (s.ToString() != "CabinetWClass" && s.ToString() != "ExploreWClass") return;
      lock (vistas) { vistas.RemoveWhere(x => !IsWindow(x)); if (!vistas.Add(h)) return; } if (!Casca.Pastas) return;
      Jans.ShowWindow(h, 0); var t = new Thread(() => { bool ok = false; try { ok = Trocar(h); } catch (Exception e) { Dados.Erro(e); } finally { if (!ok && IsWindow(h)) Jans.ShowWindow(h, 5); } }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    static bool Trocar(IntPtr h) {
      dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); for (int v = 0; v < 40 && IsWindow(h); v++, Thread.Sleep(100)) {
        if (v == 12) Jans.ShowWindow(h, 5); // demorou: melhor mostrar o Explorer do que uma tela sem nada
        dynamic j = null; string p = null; try { dynamic ws = sh.Windows(); int n = ws.Count; for (int i = 0; i < n; i++) { dynamic x = ws.Item(i); if (x != null && (long)x.HWND == h.ToInt64()) { j = x; break; } } if (j != null) p = j.Document.Folder.Self.Path as string; } catch (Exception) { }
        if (string.IsNullOrEmpty(p)) continue; if (!Directory.Exists(p) && !(p.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && File.Exists(p))) return false;
        string s = null; for (int k = 0; k < 6 && s == null; k++, Thread.Sleep(100)) try { dynamic it = j.Document.SelectedItems(); if ((int)it.Count > 0) s = Path.GetFileName((string)it.Item(0).Path); } catch (Exception) { }
        Prog.Arquivos(p, s); try { j.Quit(); } catch (Exception) { Jans.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); } return true;
      }
      return false;
    }
  }
}
