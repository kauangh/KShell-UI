using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Config {
  [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
  [StructLayout(LayoutKind.Sequential)] struct PONTO { public int X, Y; }

  // Itens do Shell do Windows: ícones, miniaturas, aplicativos, menus de contexto e operações de arquivo.
  static class Sh {
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string n, IntPtr c, ref Guid i, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    [DllImport("shell32.dll")] static extern int SHCreateItemFromIDList(IntPtr p, ref Guid i, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    [DllImport("shell32.dll")] static extern int SHGetIDListFromObject([MarshalAs(UnmanagedType.IUnknown)] object o, out IntPtr p);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SHParseDisplayName(string n, IntPtr b, out IntPtr p, int a, out int s);
    [DllImport("shell32.dll")] static extern int SHCreateShellItemArrayFromIDLists(int n, IntPtr[] p, out IShellItemArray a);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string p, int a, ref INFO i, int t, int f);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref OPER o);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool ShellExecuteEx(ref EXEC e);
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] public static extern int StrCmpLogicalW(string a, string b);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("gdi32.dll")] static extern int GetObject(IntPtr h, int t, out BITMAP b);
    [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr h, int i, int n, byte[] b, ref BMI m, int u);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr h);
    [DllImport("user32.dll")] static extern int TrackPopupMenuEx(IntPtr m, int f, int x, int y, IntPtr h, IntPtr p);
    [StructLayout(LayoutKind.Sequential)] struct BITMAP { public int tipo, larg, alt, passo; public short planos, bits; public IntPtr dados; }
    [StructLayout(LayoutKind.Sequential)] struct BMI { public int t, w, h; public short p, b; public int c, s, x, y, u, i, cor; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct INFO { public IntPtr h; public int i, a; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string nome; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string tipo; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct OPER { public IntPtr h; public int f; public string de, para; public short flags; public bool cancel; public IntPtr mapa; public string tit; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct EXEC { public int t, mask; public IntPtr h; public string verbo, arq, args, dir; public int show; public IntPtr inst, idl; public string cls; public IntPtr key; public int hot; public IntPtr mon, proc; }

    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IShellItem { [PreserveSig] int BindToHandler(IntPtr b, ref Guid h, ref Guid i, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int GetParent(out IShellItem p); [PreserveSig] int GetDisplayName(uint s, [MarshalAs(UnmanagedType.LPWStr)] out string n); [PreserveSig] int GetAttributes(uint m, out uint a); [PreserveSig] int Compare(IShellItem i, uint h, out int o); }
    [ComImport, Guid("7e9fb0d3-919f-4307-ab2e-9b1860310c93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem2 { void a(); void b(); void c(); void d(); void e(); void f(); void g(); void h(); void i(); void j(); [PreserveSig] int GetCLSID(ref CHAVE k, out Guid v); [PreserveSig] int GetFileTime(ref CHAVE k, out long v); [PreserveSig] int GetInt32(ref CHAVE k, out int v); [PreserveSig] int GetString(ref CHAVE k, [MarshalAs(UnmanagedType.LPWStr)] out string v); [PreserveSig] int GetUInt32(ref CHAVE k, out uint v); [PreserveSig] int GetUInt64(ref CHAVE k, out ulong v); }
    [StructLayout(LayoutKind.Sequential, Pack = 4)] public struct CHAVE { public Guid g; public int n; public CHAVE(string a, int b) { g = new Guid(a); n = b; } }
    [ComImport, Guid("70629033-e363-4a28-a567-0db78006e6d7"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnumShellItems { [PreserveSig] int Next(int n, out IShellItem i, out int q); }
    [ComImport, Guid("b63ea76d-1f85-456f-a19c-48159efa858b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemArray { [PreserveSig] int BindToHandler(IntPtr b, ref Guid h, ref Guid i, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [StructLayout(LayoutKind.Sequential)] struct TAM { public int w, h; }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IImagem { [PreserveSig] int GetImage(TAM t, int f, out IntPtr h); }
    [ComImport, Guid("000214e4-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IContextMenu { [PreserveSig] int Query(IntPtr m, int i, int a, int b, int f); [PreserveSig] int Invoke(ref CMD c); [PreserveSig] int Texto(IntPtr id, int f, IntPtr r, IntPtr n, int t); }
    [ComImport, Guid("bcfce0a0-ec17-11d0-8d10-00a0c90f2719"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IContextMenu3 { void a(); void b(); void c(); [PreserveSig] int Msg(int m, IntPtr w, IntPtr l); [PreserveSig] int Msg2(int m, IntPtr w, IntPtr l, out IntPtr r); }
    [StructLayout(LayoutKind.Sequential)] struct CMD { public int t, mask; public IntPtr h, verbo, param, dir; public int show, hot; public IntPtr ic, tit, verboW, paramW, dirW, titW; public PONTO pt; }

    static readonly Guid SF = new Guid("3981e225-f559-11d3-8e3a-00c04f6837d5"), EN = new Guid("94f60519-2850-4924-aa5a-d15e84868039");
    static readonly CHAVE KAlvo = new CHAVE("B9B4B3FC-2B51-4A42-B5D8-324146AFCF25", 2), KTam = new CHAVE("b725f130-47ef-101a-a5f1-02608c9eebac", 12), KData = new CHAVE("b725f130-47ef-101a-a5f1-02608c9eebac", 14), KTipo = new CHAVE("b725f130-47ef-101a-a5f1-02608c9eebac", 4);

    static object Item(string n) { object o; var g = typeof(IShellItem).GUID; return SHCreateItemFromParsingName(n, IntPtr.Zero, ref g, out o) == 0 ? o : null; }
    static object Item(IntPtr p) { object o; var g = typeof(IShellItem).GUID; return SHCreateItemFromIDList(p, ref g, out o) == 0 ? o : null; }
    static string Str(object o, CHAVE k) { try { string s; return ((IShellItem2)o).GetString(ref k, out s) == 0 ? s : null; } catch { return null; } }
    public static string Nome(string parse) { try { var i = Item(parse) as IShellItem; string n; if (i != null && i.GetDisplayName(0, out n) == 0) return n; } catch { } return null; }
    public static string Alvo(string lnk) { try { var i = Item(lnk); return i == null ? null : Str(i, KAlvo); } catch { return null; } }
    public static IntPtr Pidl(string n) { IntPtr p; int a; return SHParseDisplayName(n, IntPtr.Zero, out p, 0, out a) == 0 ? p : IntPtr.Zero; }

    public class Filho { public string Nome, Rel, Cam, Alvo, Tipo; public IntPtr Pidl; public bool Pasta; public long Tam = -1; public DateTime Data; }
    public static List<Filho> Filhos(string parse, bool detalhes) {
      var l = new List<Filho>(); var i = Item(parse) as IShellItem; if (i == null) throw new Falha("Não foi possível abrir este local."); object o; Guid h = EN, g = typeof(IEnumShellItems).GUID; int r = i.BindToHandler(IntPtr.Zero, ref h, ref g, out o); if (r < 0) throw new Falha("O Windows não abriu este local."); var e = o as IEnumShellItems; if (e == null) return l; IShellItem f; int q;
      while (e.Next(1, out f, out q) == 0 && q == 1) {
        var x = new Filho(); uint a; f.GetDisplayName(0, out x.Nome); f.GetDisplayName(0x80018001, out x.Rel); f.GetDisplayName(0x80028000, out x.Cam); f.GetAttributes(0x20000000 | 0x400000, out a); x.Pasta = (a & 0x20000000) != 0; SHGetIDListFromObject(f, out x.Pidl);
        if (detalhes) { try { var d = (IShellItem2)f; ulong t; long dt; var k = KTam; if (d.GetUInt64(ref k, out t) == 0) x.Tam = (long)t; k = KData; if (d.GetFileTime(ref k, out dt) == 0 && dt > 0) x.Data = DateTime.FromFileTime(dt); x.Tipo = Str(f, KTipo); } catch { } } else x.Alvo = Str(f, KAlvo); l.Add(x); Marshal.ReleaseComObject(f);
      } return l;
    }

    public static BitmapSource DeHBitmap(IntPtr h) {
      BITMAP b; if (GetObject(h, Marshal.SizeOf(typeof(BITMAP)), out b) == 0 || b.larg <= 0) return null; int al = Math.Abs(b.alt); var m = new BMI { t = 40, w = b.larg, h = -al, p = 1, b = 32 }; var px = new byte[b.larg * al * 4]; var dc = GetDC(IntPtr.Zero); int n = GetDIBits(dc, h, 0, al, px, ref m, 0); ReleaseDC(IntPtr.Zero, dc); if (n == 0) return null;
      bool alfa = false, cor = false; for (int i = 0; i < px.Length; i++) if (px[i] != 0) { cor = true; if ((i & 3) == 3) { alfa = true; break; } } if (!cor) return null; var s = BitmapSource.Create(b.larg, al, 96, 96, alfa ? PixelFormats.Pbgra32 : PixelFormats.Bgr32, null, px, b.larg * 4); s.Freeze(); return s;
    }
    public static ImageSource DeIcone(IntPtr h, bool destruir) { if (h == IntPtr.Zero) return null; try { var s = Imaging.CreateBitmapSourceFromHIcon(h, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); s.Freeze(); return s; } catch { return null; } finally { if (destruir) DestroyIcon(h); } }
    // Quando o programa só tem ícone pequeno, o Windows devolve esse ícone dentro de uma moldura: linha nas quatro bordas e vazio logo depois dela.
    static bool Moldura(BitmapSource s) {
      if (s.Format != PixelFormats.Pbgra32) return false; int w = s.PixelWidth, h = s.PixelHeight; if (w < 24 || h < 24) return false; var px = new byte[w * h * 4]; s.CopyPixels(px, w * 4, 0); Func<int, int, bool> cheio = (x, y) => px[(y * w + x) * 4 + 3] > 20;
      Func<int, bool, double> menor = (d, linha) => { double r = linha ? 1 : 0; for (int l = 0; l < 4; l++) { int n = 0, tot = 0, lado = l < 2 ? w : h; for (int i = d; i < lado - d; i++, tot++) if (l == 0 && cheio(i, d) || l == 1 && cheio(i, h - 1 - d) || l == 2 && cheio(d, i) || l == 3 && cheio(w - 1 - d, i)) n++; r = linha ? Math.Min(r, n / (double)tot) : Math.Max(r, n / (double)tot); } return r; };
      int k = Math.Max(4, w / 18); for (int d = 0; d < 3; d++) if (menor(d, true) > .85 && menor(d + k, false) < .3) return true; return false;
    }
    static ImageSource Pequeno(IImagem i, bool folga) {
      IntPtr h; if (i.GetImage(new TAM { w = 48, h = 48 }, 4, out h) != 0 || h == IntPtr.Zero) return null; BitmapSource s; try { s = DeHBitmap(h); } finally { DeleteObject(h); } if (s == null || !folga) return s;
      // Nas visões grandes sobra espaço em volta, para o ícone pequeno não ficar borrado.
      int w = s.PixelWidth, a = s.PixelHeight, m = 16, w2 = w + 2 * m, a2 = a + 2 * m; if (s.Format != PixelFormats.Pbgra32) return s; var px = new byte[w * a * 4]; s.CopyPixels(px, w * 4, 0); var q = new byte[w2 * a2 * 4]; for (int y = 0; y < a; y++) Buffer.BlockCopy(px, y * w * 4, q, ((y + m) * w2 + m) * 4, w * 4); var r = BitmapSource.Create(w2, a2, 96, 96, PixelFormats.Pbgra32, null, q, w2 * 4); r.Freeze(); return r;
    }
#if TESTE
    public static string ProvaMoldura() { Func<bool, bool, bool> f = (linha, meio) => { int n = 72; var b = new byte[n * n * 4]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (linha && (x == 0 || y == 0 || x == n - 1 || y == n - 1) || meio && x > 11 && x < 60 && y > 11 && y < 60) b[(y * n + x) * 4 + 3] = 255; return Moldura(BitmapSource.Create(n, n, 96, 96, PixelFormats.Pbgra32, null, b, n * 4)); }; var c = new byte[72 * 72 * 4]; for (int i = 3; i < c.Length; i += 4) c[i] = 255; return "moldura=" + f(true, true) + " limpo=" + f(false, true) + " quadrado cheio=" + Moldura(BitmapSource.Create(72, 72, 96, 96, PixelFormats.Pbgra32, null, c, 288)); }
#endif
    // miniatura = true tenta a prévia do conteúdo (fotos, vídeos); senão só o ícone.
    public static ImageSource Imagem(string parse, IntPtr pidl, int px, bool miniatura) {
      try { var i = (pidl != IntPtr.Zero ? Item(pidl) : Item(parse)) as IImagem; if (i != null) { IntPtr h; if (i.GetImage(new TAM { w = px, h = px }, miniatura ? 0 : 4, out h) == 0 && h != IntPtr.Zero) try { var s = DeHBitmap(h); if (s != null && px > 48 && Moldura(s)) s = Pequeno(i, miniatura) as BitmapSource ?? s; if (s != null) return s; } finally { DeleteObject(h); } } } catch { }
      if (parse == null) return null; var n = new INFO(); SHGetFileInfo(parse, 0, ref n, Marshal.SizeOf(n), 0x100); return DeIcone(n.h, true);
    }
    // Só a prévia do conteúdo; null quando o arquivo não tem.
    public static ImageSource Miniatura(string c, int px) { try { var i = Item(c) as IImagem; IntPtr h; if (i == null || i.GetImage(new TAM { w = px, h = px }, 8, out h) != 0 || h == IntPtr.Zero) return null; try { return DeHBitmap(h); } finally { DeleteObject(h); } } catch { return null; } }
    [DllImport("shell32.dll", EntryPoint = "#727")] static extern int SHGetImageList(int t, ref Guid g, out IntPtr l);
    [DllImport("comctl32.dll")] static extern IntPtr ImageList_GetIcon(IntPtr l, int i, int f);
    // grande = true usa o ícone de 48 pontos do sistema.
    public static ImageSource PorExtensao(string ext, bool pasta, bool grande = false) { var n = new INFO(); if (grande) try { SHGetFileInfo(pasta ? "pasta" : "x" + ext, pasta ? 0x10 : 0x80, ref n, Marshal.SizeOf(n), 0x4010); var g = new Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"); IntPtr l; if (SHGetImageList(2, ref g, out l) == 0) { var r = DeIcone(ImageList_GetIcon(l, n.i, 1), true); if (r != null) return r; } } catch { } n = new INFO(); SHGetFileInfo(pasta ? "pasta" : "x" + ext, pasta ? 0x10 : 0x80, ref n, Marshal.SizeOf(n), 0x110); return DeIcone(n.h, true); }
    static readonly Dictionary<string, string> tipos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public static string Tipo(string ext, bool pasta) { lock (tipos) { string t; string k = pasta ? "*" : ext; if (tipos.TryGetValue(k, out t)) return t; var n = new INFO(); SHGetFileInfo(pasta ? "pasta" : "x" + ext, pasta ? 0x10 : 0x80, ref n, Marshal.SizeOf(n), 0x410); t = string.IsNullOrEmpty(n.tipo) ? (pasta ? "Pasta de arquivos" : ext == "" ? "Arquivo" : "Arquivo " + ext.TrimStart('.').ToUpper()) : n.tipo; tipos[k] = t; return t; } }

    public static void Abrir(string arq, string args = null, string verbo = null, string dir = null, IntPtr pidl = default(IntPtr)) {
      // A barra roda como administrador, mas o que ela abre não: passa pelo Explorer, que é um usuário comum. Os programas da própria interface já pedem administrador e vão direto, sem pergunta.
      if (verbo == null && pidl == IntPtr.Zero && Casca.Admin) { string alvo = arq.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? Alvo(arq) ?? arq : arq; bool minha = alvo.StartsWith(Casca.Dir + "\\", StringComparison.OrdinalIgnoreCase) && !alvo.EndsWith("Interface.exe", StringComparison.OrdinalIgnoreCase); if (!minha && Comum.Abrir(arq, args, dir)) return; }
      var e = new EXEC { mask = 0x500 | (pidl != IntPtr.Zero ? 4 : 0) | (verbo == "properties" ? 0xC : 0), verbo = verbo, arq = pidl != IntPtr.Zero ? null : arq, args = args, dir = dir, show = 1, idl = pidl }; if (verbo == "properties" && pidl == IntPtr.Zero) e.mask = 0x50C; e.t = Marshal.SizeOf(e);
      if (!ShellExecuteEx(ref e)) { int c = Marshal.GetLastWin32Error(); if (c == 1223) return; int i = (int)e.inst; Dados.Erro(new Exception("abrir " + arq + " " + args + " | erro " + c + " codigo " + i + (Casca.Admin ? " admin" : " comum"))); if (i == 31 || i == 27) { Abrir("rundll32.exe", "shell32.dll,OpenAs_RunDLL " + arq); return; } throw new Falha(i == 5 ? "Acesso negado." : i == 2 || i == 3 ? "O arquivo ou o atalho não foi encontrado." : "O Windows não abriu este item."); }
    }
    // f: 1 mover, 2 copiar, 3 excluir, 4 renomear. Roda em outra thread com a janela de progresso do Windows.
    public static void Operar(int f, IList<string> de, string para, bool lixeira, IntPtr dona, Action<bool> fim, bool novoNome = false, bool gravar = true) {
      var t = new Thread(() => {
        var depois = Desfazer.Antes(f, de, para, lixeira, novoNome, gravar);
        var o = new OPER { h = dona, f = f, de = string.Join("\0", de) + "\0", para = para == null ? null : para + "\0", flags = (short)(0x200 | (lixeira ? 0x40 : 0) | (f != 3 ? 0x40 : 0) | (novoNome ? 8 : 0)) }; bool ok = false; try { ok = SHFileOperation(ref o) == 0 && !o.cancel; } catch { }
        if (depois != null) try { depois(); } catch (Exception e) { Dados.Erro(e); }
        if (fim != null) Application.Current.Dispatcher.BeginInvoke((Action)(() => fim(ok)));
      }) { IsBackground = false }; t.SetApartmentState(ApartmentState.STA); t.Start();
    }

    static object Menu(IntPtr[] p) { IShellItemArray a; if (SHCreateShellItemArrayFromIDLists(p.Length, p, out a) != 0) return null; object o; Guid h = SF, g = typeof(IContextMenu).GUID; return a.BindToHandler(IntPtr.Zero, ref h, ref g, out o) == 0 ? o : null; }
    static CMD Cmd(IntPtr h, IntPtr v) { var c = new CMD { h = h, verbo = v, show = 1 }; c.t = Marshal.SizeOf(c); return c; }
    public static void Verbo(IntPtr[] p, string v, IntPtr h) { var m = Menu(p) as IContextMenu; if (m == null) throw new Falha("O Windows não permitiu essa ação."); var pm = CreatePopupMenu(); var s = Marshal.StringToHGlobalAnsi(v); try { m.Query(pm, 0, 1, 0x7fff, 0); var c = Cmd(h, s); if (m.Invoke(ref c) < 0) throw new Falha("O Windows não concluiu essa ação."); } finally { Marshal.FreeHGlobal(s); DestroyMenu(pm); } }
    // Menu clássico do Windows, com os itens de 7-Zip, antivírus e outros programas.
    public static void MenuClassico(IntPtr[] p, IntPtr h, int x, int y) {
      var m = Menu(p) as IContextMenu; if (m == null) return; var m3 = m as IContextMenu3; var pm = CreatePopupMenu(); var src = HwndSource.FromHwnd(h);
      HwndSourceHook k = delegate (IntPtr a, int msg, IntPtr w, IntPtr l, ref bool ok) { if (m3 != null && (msg == 0x117 || msg == 0x2B || msg == 0x2C || msg == 0x120)) { IntPtr r; if (m3.Msg2(msg, w, l, out r) == 0) { ok = true; return msg == 0x120 ? r : (IntPtr)(msg == 0x117 ? 0 : 1); } } return IntPtr.Zero; };
      src.AddHook(k); try { m.Query(pm, 0, 1, 0x7fff, 0x4 | 0x10); int r = TrackPopupMenuEx(pm, 0x100, x, y, h, IntPtr.Zero); if (r > 0) { var c = Cmd(h, (IntPtr)(r - 1)); m.Invoke(ref c); } } finally { src.RemoveHook(k); DestroyMenu(pm); }
    }
  }

  // Carrega ícones e miniaturas fora da thread da janela, um pedido por vez.
  static class Fila {
    class Braco { public DateTime Desde; public bool Ocupado, Solto; }
    static readonly LinkedList<Action> l = new LinkedList<Action>(); static readonly object t = new object(); static readonly List<Braco> bracos = new List<Braco>(); static Timer ronda; static int soltos;
    static void Novo() { var b = new Braco(); bracos.Add(b); var th = new Thread(() => Rodar(b)) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; th.SetApartmentState(ApartmentState.STA); th.Start(); }
    public static void Por(Action a, bool urgente = true) { lock (t) { if (urgente) l.AddFirst(a); else l.AddLast(a); if (bracos.Count == 0) { ronda = new Timer(_ => Rever()); for (int i = 0; i < 2; i++) Novo(); } Monitor.Pulse(t); ronda.Change(5000, Timeout.Infinite); } }
    // Um ícone que trava dentro do Windows não pode segurar os outros: outra linha de trabalho assume o lugar dela.
    static void Rever() { lock (t) { bool falta = false; foreach (var b in bracos.ToArray()) if (b.Ocupado) { if ((DateTime.UtcNow - b.Desde).TotalSeconds < 5) falta = true; else if (soltos < 8) { soltos++; b.Solto = true; bracos.Remove(b); Novo(); } } if (falta || l.Count > 0) ronda.Change(3000, Timeout.Infinite); } }
    static void Rodar(Braco b) { while (true) { Action a; lock (t) { b.Ocupado = false; if (b.Solto) { soltos--; return; } while (l.Count == 0) Monitor.Wait(t); a = l.First.Value; l.RemoveFirst(); b.Ocupado = true; b.Desde = DateTime.UtcNow; } try { a(); } catch { } } }
    // Se o Windows não entregar o ícone agora (comum logo depois de um jogo), tenta de novo algumas vezes.
    public static void Imagem(string parse, IntPtr pidl, int px, bool mini, Action<ImageSource> ok, int vez = 0) { Por(() => {
#if TESTE
      if (Falhar(parse)) { if (vez < 4) Depois(parse, pidl, px, mini, ok, vez); return; }
#endif
      var i = Sh.Imagem(parse, pidl, px, mini); if (i != null) Application.Current.Dispatcher.BeginInvoke((Action)(() => ok(i)), System.Windows.Threading.DispatcherPriority.Background); else if (vez < 4) Depois(parse, pidl, px, mini, ok, vez); }); }
    static void Depois(string parse, IntPtr pidl, int px, bool mini, Action<ImageSource> ok, int vez) { Application.Current.Dispatcher.BeginInvoke((Action)(() => { var r = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1 << vez) }; r.Tick += (o, e) => { r.Stop(); Imagem(parse, pidl, px, mini, ok, vez + 1); }; r.Start(); })); }
#if TESTE
    static bool Falhar(string p) { try { if (p == null || !File.Exists(@"C:\icones.txt")) return false; var m = File.ReadAllText(@"C:\icones.txt").Trim(); if (m == "trava" && (p.EndsWith("b2.txt") || p.EndsWith("c3.txt"))) Thread.Sleep(600000); return m == "falha"; } catch { return false; } }
#endif
  }

  class Jan { public IntPtr H; public string Titulo, Exe, Aumid; public int Pid; }
  static class Jans {
    delegate bool EnumP(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumP p, IntPtr l);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool SpiM(int a, int b, int[] v, int f);
    // Sem o Explorer, uma janela minimizada vira um retângulo pequeno acima da barra. Aqui elas ficam escondidas, e o ajuste é refeito se algum programa o desfizer.
    public static void Esconder() {
      var v = new[] { 20, 0, 0, 0, 0 }; if (!SpiM(0x2B, 20, v, 0) || (v[4] & 8) == 0) SpiM(0x2C, 20, new[] { 20, 0, 0, 0, 8 }, 0);
      EnumWindows((h, l) => { RECT r; if (IsIconic(h) && IsWindowVisible(h) && GetWindowRect(h, out r) && r.L > -20000 && r.T > -20000) SetWindowPos(h, IntPtr.Zero, -32000, -32000, 0, 0, 0x4015); return true; }, IntPtr.Zero);
    }
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, int c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(IntPtr h, out int p);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern void SwitchToThisWindow(IntPtr h, bool a);
    [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, IntPtr l, int f, int t, out IntPtr r);
    [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")] static extern IntPtr GetClassLongPtr(IntPtr h, int i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int t, int f);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out PONTO p);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int t);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int a, bool i, int p);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder s, ref int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr h, ref int n, StringBuilder s);
    [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid i, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SetCurrentProcessExplicitAppUserModelID(string s);
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IProps { [PreserveSig] int c(out int n); [PreserveSig] int a(int i, out Sh.CHAVE k); [PreserveSig] int Get(ref Sh.CHAVE k, out VAR v); }
    [StructLayout(LayoutKind.Sequential)] struct VAR { public short t, a, b, c; public IntPtr p, q; }

    static readonly Dictionary<int, string[]> procs = new Dictionary<int, string[]>();
    static string[] Proc(int pid) { string[] r; if (procs.TryGetValue(pid, out r)) return r; r = new string[2]; var h = OpenProcess(0x1000, false, pid); if (h != IntPtr.Zero) try { var s = new StringBuilder(1024); int n = 1024; if (QueryFullProcessImageName(h, 0, s, ref n)) r[0] = s.ToString(); try { s = new StringBuilder(256); n = 256; if (GetApplicationUserModelId(h, ref n, s) == 0) r[1] = s.ToString(); } catch { } } finally { CloseHandle(h); } if (procs.Count > 400) procs.Clear(); procs[pid] = r; return r; }
    static string AumidJ(IntPtr h) { try { object o; var g = typeof(IProps).GUID; if (SHGetPropertyStoreForWindow(h, ref g, out o) != 0) return null; var k = new Sh.CHAVE("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3", 5); VAR v; string s = null; if (((IProps)o).Get(ref k, out v) == 0 && v.t == 31) { s = Marshal.PtrToStringUni(v.p); Marshal.FreeCoTaskMem(v.p); } Marshal.ReleaseComObject(o); return s; } catch { return null; } }
    public static string Classe(IntPtr h) { var s = new StringBuilder(128); GetClassName(h, s, 128); return s.ToString(); }
    public static string Texto(IntPtr h) { var s = new StringBuilder(300); GetWindowText(h, s, 300); return s.ToString(); }
    static readonly Dictionary<IntPtr, Jan> cache = new Dictionary<IntPtr, Jan>();
    // Mesmas regras da barra original: visível, sem dona, que não seja janela de ferramenta nem escondida pelo sistema.
    public static List<Jan> Listar() {
      var l = new List<Jan>(); EnumWindows((h, z) => {
        if (!IsWindowVisible(h)) return true; int ex = Win.GetWindowLong(h, -20); bool app = (ex & 0x40000) != 0; if (!app && ((ex & 0x80) != 0 || (ex & 0x8000000) != 0 || GetWindow(h, 4) != IntPtr.Zero)) return true; int c; if (DwmGetWindowAttribute(h, 14, out c, 4) == 0 && c != 0) return true;
        string t = Texto(h); if (t.Length == 0) return true; Jan j; if (!cache.TryGetValue(h, out j)) { string cl = Classe(h); if (cl == "Progman" || cl == "WorkerW" || cl == "Shell_TrayWnd" || cl == "Windows.UI.Core.CoreWindow") return true; j = new Jan { H = h }; GetWindowThreadProcessId(h, out j.Pid); var p = Proc(j.Pid); j.Exe = p[0] ?? ""; j.Aumid = AumidJ(h) ?? p[1]; if (string.IsNullOrEmpty(j.Aumid) && j.Exe != "" && string.Equals(System.IO.Path.GetFileName(j.Exe), System.IO.Path.GetFileName(Prog.Exe), StringComparison.OrdinalIgnoreCase)) j.Aumid = Prog.IdArq; cache[h] = j; }
        j.Titulo = t; l.Add(j); return true; }, IntPtr.Zero); if (cache.Count > l.Count + 40) { var v = new List<IntPtr>(); foreach (var k in cache.Keys) if (!IsWindow(k)) v.Add(k); foreach (var k in v) cache.Remove(k); } return l;
    }
    public static ImageSource Icone(IntPtr h) { IntPtr r = IntPtr.Zero; foreach (int k in new[] { 1, 2, 0 }) { SendMessageTimeout(h, 0x7F, (IntPtr)k, IntPtr.Zero, 2, 120, out r); if (r != IntPtr.Zero) break; } if (r == IntPtr.Zero) try { r = GetClassLongPtr(h, -14); if (r == IntPtr.Zero) r = GetClassLongPtr(h, -34); } catch { } return Sh.DeIcone(r, false); }
    [DllImport("user32.dll")] static extern bool AttachThreadInput(int a, int b, bool l);
    [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
    [DllImport("kernel32.dll")] static extern int GetCurrentThreadId();
    // O Windows pode recusar o foco a quem não recebeu o último clique; aqui se pede de novo ligado à janela da frente.
    public static bool Focar(IntPtr h) {
      SetForegroundWindow(h); var f = GetForegroundWindow(); if (f == h) return true; int p, t = f == IntPtr.Zero || IsHungAppWindow(f) ? 0 : GetWindowThreadProcessId(f, out p), eu = GetCurrentThreadId();
      if (t != 0 && t != eu) { bool l = AttachThreadInput(eu, t, true); try { BringWindowToTop(h); SetForegroundWindow(h); } finally { if (l) AttachThreadInput(eu, t, false); } } return GetForegroundWindow() == h;
    }
    public static void Ativar(IntPtr h) {
      // Um pedido só. Restaurar duas vezes fazia o segundo chegar com o jogo já em tela cheia e devolvê-lo ao tamanho pequeno.
      bool m = IsIconic(h); SwitchToThisWindow(h, true); if (!m) { SetForegroundWindow(h); return; }
      var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) }; t.Tick += (o, e) => { t.Stop(); if (IsIconic(h)) ShowWindowAsync(h, 9); else { int a, b; GetWindowThreadProcessId(h, out a); GetWindowThreadProcessId(GetForegroundWindow(), out b); if (a != b) SetForegroundWindow(h); } }; t.Start();
    }
    public static void Minimizar(IntPtr h) { ShowWindowAsync(h, 6); }
    public static void Fechar(IntPtr h) { PostMessage(h, 0x112, (IntPtr)0xF060, IntPtr.Zero); }
    public static bool Meu(IntPtr h) { int p; GetWindowThreadProcessId(h, out p); return p == System.Diagnostics.Process.GetCurrentProcess().Id; }
    public static IntPtr BarraOriginal() { IntPtr h = IntPtr.Zero; while ((h = FindWindowEx(IntPtr.Zero, h, "Shell_TrayWnd", null)) != IntPtr.Zero) if (!Meu(h)) return h; return IntPtr.Zero; }
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    public static bool TelaCheia() { var h = GetForegroundWindow(); if (h == IntPtr.Zero || Meu(h) || Texto(h) == Mesa.Nome) return false; var c = Classe(h); if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "XamlExplorerHostIslandWindow" || c == "MultitaskingViewFrame" || c == "ForegroundStaging" || c == "#32769" || h == GetShellWindow()) return false; RECT r; GetWindowRect(h, out r); return r.L <= 0 && r.T <= 0 && r.R >= Win.GetSystemMetrics(0) && r.B >= Win.GetSystemMetrics(1) && (Win.GetWindowLong(h, -16) & 0xC00000) != 0xC00000; }
  }

  // Pastas e arquivos de dados deste programa.
  static class Dados {
    public static string Pasta { get { var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Interface"); Directory.CreateDirectory(d); return d; } }
    public static List<string> Ler(string n) { try { return new List<string>(File.ReadAllLines(Path.Combine(Pasta, n + ".txt"))); } catch { return null; } }
    public static void Gravar(string n, IEnumerable<string> l) { try { File.WriteAllLines(Path.Combine(Pasta, n + ".txt"), l); } catch { } }
    public static string Op(string k, string p) { foreach (var x in Ler("opcoes") ?? new List<string>()) if (x.StartsWith(k + "=")) return x.Substring(k.Length + 1); return p; }
    public static void Por(string k, object v) { var l = Ler("opcoes") ?? new List<string>(); l.RemoveAll(x => x.StartsWith(k + "=")); l.Add(k + "=" + v); Gravar("opcoes", l); }
    public static void Erro(Exception e) { try { File.AppendAllText(Path.Combine(Pasta, "erros.log"), DateTime.Now + "\r\n" + e + "\r\n\r\n"); } catch { } }
    static string Instalado(string n) { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Interface\" + n); }
    public static string ProgCasca { get { return Casca.Exe("Interface.exe"); } }
    // O app Configurações vai junto deste exe e é extraído quando for preciso.
    public static string ProgConfig() {
      var pf = Path.Combine(Casca.Dir, "Configuracoes.exe"); if (File.Exists(pf)) return pf;
      var d = Instalado("Configuracoes.exe"); try { using (var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("Configuracoes.exe")) { if (s != null && (!File.Exists(d) || new FileInfo(d).Length != s.Length)) { Directory.CreateDirectory(Path.GetDirectoryName(d)); using (var f = File.Create(d)) s.CopyTo(f); } } } catch { } return d;
    }
    public static void Config(string pagina) { Sh.Abrir(ProgConfig(), "/pagina " + pagina); }
    public static void Instalar() { var eu = System.Reflection.Assembly.GetExecutingAssembly().Location; if (string.Equals(eu, ProgCasca, StringComparison.OrdinalIgnoreCase)) return; Directory.CreateDirectory(Path.GetDirectoryName(ProgCasca)); File.Copy(eu, ProgCasca, true); ProgConfig(); }
  }
}
