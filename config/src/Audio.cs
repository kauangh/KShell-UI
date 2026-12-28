using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Config {
  class Som { public string Id, Nome; public bool Padrao; }
  class SomApp { public string Nome; public Audio.IVol V; }

  static class Audio {
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerador { }
    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] class Politica { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnum { [PreserveSig] int EnumAudioEndpoints(int f, int s, out IColecao c); [PreserveSig] int GetDefaultAudioEndpoint(int f, int r, out IDisp d); [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string i, out IDisp d); }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IColecao { [PreserveSig] int GetCount(out int n); [PreserveSig] int Item(int i, out IDisp d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDisp { [PreserveSig] int Activate(ref Guid i, int c, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int OpenPropertyStore(int a, out IProps p); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string i); }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IProps { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetAt(int i, out CHAVE k); [PreserveSig] int GetValue(ref CHAVE k, out VAR v); }
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct CHAVE { public Guid g; public int n; }
    [StructLayout(LayoutKind.Sequential)] struct VAR { public short t, a, b, c; public IntPtr p, q; }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume { [PreserveSig] int a(IntPtr p); [PreserveSig] int b(IntPtr p); [PreserveSig] int c(out int n); [PreserveSig] int d(float v, IntPtr g); [PreserveSig] int SetScalar(float v, IntPtr g); [PreserveSig] int e(out float v); [PreserveSig] int GetScalar(out float v); [PreserveSig] int f(int c, float v, IntPtr g); [PreserveSig] int g(int c, float v, IntPtr x); [PreserveSig] int h(int c, out float v); [PreserveSig] int i(int c, out float v); [PreserveSig] int SetMute(int m, IntPtr g); [PreserveSig] int GetMute(out int m); }
    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPolitica { void a(); void b(); void c(); void d(); void e(); void f(); void g(); void h(); void i(); void j(); [PreserveSig] int SetDefault([MarshalAs(UnmanagedType.LPWStr)] string id, int papel); }
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IGer { void a(); void b(); [PreserveSig] int GetSessionEnumerator(out ISessoes s); }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISessoes { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }
    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISessao { [PreserveSig] int GetState(out int s); [PreserveSig] int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string n); void c(); void d(); void e(); void f(); void g(); void h(); void i(); void j(); void k(); [PreserveSig] int GetProcessId(out int p); [PreserveSig] int IsSystemSounds(); }
    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IVol { [PreserveSig] int Set(float v, IntPtr g); [PreserveSig] int Get(out float v); [PreserveSig] int SetMute(int m, IntPtr g); [PreserveSig] int GetMute(out int m); }

    static IEnum E() { return (IEnum)new Enumerador(); }
    static T Ativar<T>(IDisp d) { var g = typeof(T).GUID; object o; Marshal.ThrowExceptionForHR(d.Activate(ref g, 23, IntPtr.Zero, out o)); return (T)o; }
    static IDisp Pad(int f) { IDisp d; return E().GetDefaultAudioEndpoint(f, 1, out d) == 0 ? d : null; }

    public static List<Som> Listar(int fluxo) {
#if TESTE
      return fluxo == 0 ? new List<Som> { new Som { Id = "a", Nome = "Alto-falantes (Realtek)", Padrao = true }, new Som { Id = "b", Nome = "Fone JBL" } } : new List<Som> { new Som { Id = "c", Nome = "Microfone interno", Padrao = true } };
#else
      var l = new List<Som>(); IColecao c; if (E().EnumAudioEndpoints(fluxo, 1, out c) != 0) return l; string pid = null; var pd = Pad(fluxo); if (pd != null) pd.GetId(out pid); int n; c.GetCount(out n);
      for (int i = 0; i < n; i++) { IDisp d; if (c.Item(i, out d) != 0) continue; var s = new Som { Nome = "Dispositivo de áudio" }; d.GetId(out s.Id); s.Padrao = s.Id == pid; IProps p; if (d.OpenPropertyStore(0, out p) == 0) { var k = new CHAVE { g = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), n = 14 }; VAR v; if (p.GetValue(ref k, out v) == 0 && v.t == 31) { s.Nome = Marshal.PtrToStringUni(v.p); Marshal.FreeCoTaskMem(v.p); } } l.Add(s); }
      return l;
#endif
    }
    public static void Padrao(string id) { var p = (IPolitica)new Politica(); for (int i = 0; i < 3; i++) if (p.SetDefault(id, i) != 0) throw new Falha("O Windows recusou a troca do dispositivo."); }
    public static int Volume(int fluxo, out bool mudo) {
#if TESTE
      mudo = false; return 64;
#else
      mudo = false; var d = Pad(fluxo); if (d == null) return -1; var v = Ativar<IVolume>(d); float f; int m; v.GetScalar(out f); v.GetMute(out m); mudo = m != 0; return (int)Math.Round(f * 100);
#endif
    }
    public static void Volume(int fluxo, int valor) { var d = Pad(fluxo); if (d != null) Ativar<IVolume>(d).SetScalar(valor / 100f, IntPtr.Zero); }
    public static void Mudo(int fluxo, bool m) { var d = Pad(fluxo); if (d != null) Ativar<IVolume>(d).SetMute(m ? 1 : 0, IntPtr.Zero); }
    public static List<SomApp> Apps() {
      var l = new List<SomApp>(); var d = Pad(0); if (d == null) return l; ISessoes s; if (Ativar<IGer>(d).GetSessionEnumerator(out s) != 0) return l; int n; s.GetCount(out n);
      for (int i = 0; i < n; i++) { object o; if (s.GetSession(i, out o) != 0) continue; var c = (ISessao)o; int st; c.GetState(out st); if (st == 2) continue; int pid; c.GetProcessId(out pid); string nome = null;
        if (c.IsSystemSounds() == 0) nome = "Sons do sistema"; else try { using (var p = Process.GetProcessById(pid)) { try { nome = p.MainModule.FileVersionInfo.FileDescription; } catch { } if (string.IsNullOrEmpty(nome)) nome = p.ProcessName; } } catch { continue; }
        l.Add(new SomApp { Nome = nome, V = (IVol)o }); }
      return l;
    }
  }
}
