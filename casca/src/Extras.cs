using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// Funções extras do explorador, inspiradas no Files (github.com/files-community/Files, licença MIT) e escritas do zero para o KShell UI.
namespace Config {
  // Guarda mover, copiar, renomear e excluir para desfazer com Ctrl+Z e refazer com Ctrl+Y.
  static class Desfazer {
    class Passo { public int F; public List<string[]> P = new List<string[]>(); public bool Mesma; }
    static readonly List<Passo> feitos = new List<Passo>(), desfeitos = new List<Passo>(); static bool ocupado;
    static bool Ha(string c) { return File.Exists(c) || Directory.Exists(c); } static string Pai(string c) { return Path.GetDirectoryName(c.TrimEnd('\\')); } static string Nome(string c) { return Path.GetFileName(c.TrimEnd('\\')); } static bool Igual(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
    static void Guardar(Passo p) { lock (feitos) { feitos.Add(p); if (feitos.Count > 50) feitos.RemoveAt(0); desfeitos.Clear(); } }
    public static void Criou(string c) { var p = new Passo { F = 5 }; p.P.Add(new[] { c, c }); Guardar(p); }
    public static void Trocou(List<string[]> l) { Guardar(new Passo { F = 1, P = l }); }
    // Roda antes da operação e devolve o que rodar depois. Só entra na lista o que mudou de verdade.
    public static Action Antes(int f, IList<string> de, string para, bool lixeira, bool mesma, bool gravar) {
      try {
        var p = new Passo { F = f == 4 ? 1 : f, Mesma = mesma }; HashSet<string> havia = null; if (f == 2 && mesma) havia = new HashSet<string>(Directory.GetFileSystemEntries(para), StringComparer.OrdinalIgnoreCase); var l = new List<string[]>(); foreach (var x in de) { string d = f == 3 ? null : f == 4 ? para : Path.Combine(para, Nome(x)); if (f == 3 || f == 4 && Igual(x, para) || !Ha(d)) l.Add(new[] { x, d }); }
        return () => {
          if (havia != null) { int k = 0; foreach (var x in Directory.GetFileSystemEntries(para)) if (!havia.Contains(x)) p.P.Add(new[] { de[Math.Min(k++, de.Count - 1)], x }); } else foreach (var x in l) if (f == 3 ? !Ha(x[0]) : f == 2 ? Ha(x[1]) : Ha(x[1]) && (!Ha(x[0]) || Igual(x[0], x[1]))) p.P.Add(x);
          if (p.F == 1) Etiquetas.Mudou(p.P); if (gravar && p.P.Count > 0 && (f != 3 || lixeira)) Guardar(p);
        };
      } catch { return null; }
    }
    static void Grupos(int f, List<string[]> pares, int deCol, IntPtr h, Action<bool> fim, bool mesma) {
      var g = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase); foreach (var x in pares) { string d = Pai(x[1 - deCol]); List<string> l; if (!g.TryGetValue(d, out l)) g[d] = l = new List<string>(); l.Add(x[deCol]); }
      var ks = new List<string>(g.Keys); int i = 0; Action<bool> prox = null; prox = ok => { if (!ok || i == ks.Count) { fim(ok); return; } string k = ks[i++]; Sh.Operar(f, g[k], k, false, h, prox, mesma, false); }; prox(true);
    }
    // volta = true desfaz, false refaz.
    public static void Fazer(bool volta, IntPtr h, Action<bool> fim) {
      if (ocupado) return; Passo p; List<Passo> de = volta ? feitos : desfeitos, para = volta ? desfeitos : feitos; lock (feitos) { if (de.Count == 0) { Ui.Recado(volta ? "Não há nada para desfazer." : "Não há nada para refazer."); return; } p = de[de.Count - 1]; de.RemoveAt(de.Count - 1); }
      ocupado = true; Action<bool> pronto = ok => { ocupado = false; lock (feitos) { if (!ok) de.Add(p); else if (p.F != 5) para.Add(p); } if (ok) Ui.Recado(volta ? "Ação desfeita." : "Ação refeita."); fim(ok); }; Action<string> erro = m => { ocupado = false; Ui.Recado(m); fim(false); };
      if (p.F == 1) { bool nomes = p.P.TrueForAll(x => Igual(Pai(x[0]), Pai(x[1]))); if (nomes) { var t = p.P.ConvertAll(x => volta ? new[] { x[1], x[0] } : x); Ui.Fundo(() => { Lote.Trocar(t); return true; }, pronto, erro); } else Grupos(1, p.P, volta ? 1 : 0, h, pronto, false); }
      else if (p.F == 2) { if (volta) Sh.Operar(3, p.P.ConvertAll(x => x[1]), null, true, h, pronto, false, false); else Grupos(2, p.P, 0, h, pronto, p.Mesma); }
      else if (p.F == 3) { var t = p.P.ConvertAll(x => x[0]); if (volta) Ui.Fundo(() => { Lixo.Voltar(t); return true; }, pronto, erro); else Sh.Operar(3, t, null, true, h, pronto, false, false); }
      else if (Ha(p.P[0][0])) Sh.Operar(3, new[] { p.P[0][0] }, null, true, h, pronto, false, false); else pronto(true);
    }
  }

  // Devolve da Lixeira o que acabou de ser excluído. Cada item tem um arquivo $I com o caminho original e um $R com o conteúdo.
  static class Lixo {
    public static string Base;
    public static string Origem(byte[] b, out long quando) { quando = 0; if (b.Length < 28) return null; quando = BitConverter.ToInt64(b, 16); if (BitConverter.ToInt64(b, 0) == 2) { int n = BitConverter.ToInt32(b, 24); if (n < 1 || 28 + n * 2 > b.Length) return null; return Encoding.Unicode.GetString(b, 28, n * 2).TrimEnd('\0'); } var s = Encoding.Unicode.GetString(b, 24, Math.Min(520, b.Length - 24)); int z = s.IndexOf('\0'); return z < 0 ? s : s.Substring(0, z); }
    public static void Voltar(List<string> l) {
      int n = 0; string sid = System.Security.Principal.WindowsIdentity.GetCurrent().User.Value; var pastas = new Dictionary<string, Dictionary<string, KeyValuePair<long, string>>>(StringComparer.OrdinalIgnoreCase);
      foreach (var c in l) {
        string r = Base ?? Path.Combine(Path.GetPathRoot(c), "$Recycle.Bin", sid); Dictionary<string, KeyValuePair<long, string>> d; if (!pastas.TryGetValue(r, out d)) { pastas[r] = d = new Dictionary<string, KeyValuePair<long, string>>(StringComparer.OrdinalIgnoreCase); if (Directory.Exists(r)) foreach (var f in Directory.GetFiles(r, "$I*")) try { long q; var o = Origem(File.ReadAllBytes(f), out q); KeyValuePair<long, string> a; if (o != null && (!d.TryGetValue(o, out a) || a.Key < q)) d[o] = new KeyValuePair<long, string>(q, f); } catch { } }
        KeyValuePair<long, string> i; if (!d.TryGetValue(c.TrimEnd('\\'), out i)) continue; string rr = Path.Combine(r, "$R" + Path.GetFileName(i.Value).Substring(2)); if (File.Exists(c) || Directory.Exists(c)) throw new Falha("Já existe um item com este nome na pasta de origem."); Directory.CreateDirectory(Path.GetDirectoryName(c)); if (Directory.Exists(rr)) Directory.Move(rr, c); else if (File.Exists(rr)) File.Move(rr, c); else continue; try { File.Delete(i.Value); } catch { } n++;
      }
      if (n == 0) throw new Falha("Os itens não estão mais na Lixeira."); 
    }
  }

  // Renomeia vários de uma vez. Ou todos mudam, ou nenhum.
  static class Lote {
    static void Mover(string a, string b) { if (Directory.Exists(a)) Directory.Move(a, b); else File.Move(a, b); }
    public static void Trocar(List<string[]> p) {
      var de = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var para = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (var x in p) de.Add(x[0]); bool cruza = false; foreach (var x in p) { if (!para.Add(x[1])) throw new Falha("Dois itens ficariam com o mesmo nome."); if (de.Contains(x[1])) cruza = true; else if (File.Exists(x[1]) || Directory.Exists(x[1])) throw new Falha("Já existe um item com este nome:" + "\n" + Path.GetFileName(x[1])); }
      var feito = new List<string[]>(); try { if (!cruza) foreach (var x in p) { Mover(x[0], x[1]); feito.Add(x); } else { var t = p.ConvertAll(x => new[] { x[0], x[0] + ".ks" + Guid.NewGuid().ToString("N").Substring(0, 8), x[1] }); foreach (var x in t) { Mover(x[0], x[1]); feito.Add(x); } foreach (var x in t) { var y = new[] { x[1], x[2] }; Mover(y[0], y[1]); feito.Add(y); } } }
      catch (Exception e) { for (int i = feito.Count - 1; i >= 0; i--) try { Mover(feito[i][1], feito[i][0]); } catch { } throw e is UnauthorizedAccessException ? new Falha("Você não tem permissão para mudar itens nesta pasta.") : e; } Etiquetas.Mudou(p);
    }
    // modo 0: nome e número. modo 1: troca um texto por outro. A extensão nunca muda.
    public static List<string[]> Nomes(List<Item> l, int modo, string a, string b) {
      var r = new List<string[]>(); int n = 1, casas = l.Count.ToString().Length; foreach (var i in l) { string ext = i.Pasta ? "" : Path.GetExtension(i.Nome), nu = ext == "" ? i.Nome : i.Nome.Substring(0, i.Nome.Length - ext.Length), novo; if (modo == 0) novo = a + " " + (n++).ToString().PadLeft(casas, '0'); else if (a == "") novo = nu; else novo = System.Text.RegularExpressions.Regex.Replace(nu, System.Text.RegularExpressions.Regex.Escape(a), b.Replace("$", "$$"), System.Text.RegularExpressions.RegexOptions.IgnoreCase); novo = (novo + ext).Trim().TrimEnd('.'); if (novo != i.Nome) r.Add(new[] { i.Cam, Path.Combine(Path.GetDirectoryName(i.Cam), novo) }); } return r;
    }
  }

  // Etiquetas coloridas. Ficam num arquivo do KShell UI, sem mexer nos arquivos marcados.
  static class Etiquetas {
    public static readonly string[] Todas = { /*~*/"vermelho", /*~*/"laranja", /*~*/"amarelo", /*~*/"verde", /*~*/"azul", /*~*/"roxo", /*~*/"cinza" }; static readonly string[] cores = { "#E5484D", "#F5820B", "#E8B500", "#30A46C", "#3B82F6", "#9B5DE5", "#8B8D98" }; static readonly Brush[] pinc = Array.ConvertAll(cores, x => { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(x)); b.Freeze(); return (Brush)b; });
    static Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); static DateTime lido; static readonly object t = new object();
    static string Arq { get { return Path.Combine(Dados.Pasta, "etiquetas.txt"); } }
    public static void Ler() { lock (t) { DateTime q = File.Exists(Arq) ? File.GetLastWriteTimeUtc(Arq) : DateTime.MinValue; if (q == lido) return; var n = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var x in Dados.Ler("etiquetas") ?? new List<string>()) { int i = x.IndexOf('|'); if (i > 0) n[x.Substring(i + 1)] = x.Substring(0, i); } d = n; lido = q; } }
    static void Gravar(Dictionary<string, string> n) { d = n; var l = new List<string>(); foreach (var x in n) l.Add(x.Value + "|" + x.Key); Dados.Gravar("etiquetas", l); lido = File.Exists(Arq) ? File.GetLastWriteTimeUtc(Arq) : DateTime.MinValue; }
    public static string De(string c) { string r; return c != null && d.TryGetValue(c, out r) ? r : null; }
    public static Brush Pincel(string e) { int i = Array.IndexOf(Todas, e); return i < 0 ? null : pinc[i]; }
    public static string Nome(string e) { foreach (var x in Dados.Ler("etiquetasn") ?? new List<string>()) if (x.StartsWith(e + "|")) return x.Substring(e.Length + 1); switch (Array.IndexOf(Todas, e)) { case 0: return Tx.G("Vermelho"); case 1: return Tx.G("Laranja"); case 2: return Tx.G("Amarelo"); case 3: return Tx.G("Verde"); case 4: return Tx.G("Azul"); case 5: return Tx.G("Roxo"); default: return Tx.G("Cinza"); } }
    public static void Nomear(string e, string n) { var l = Dados.Ler("etiquetasn") ?? new List<string>(); l.RemoveAll(x => x.StartsWith(e + "|")); if (n != "") l.Add(e + "|" + n); Dados.Gravar("etiquetasn", l); }
    public static void Por(List<Item> l, string e) { Ler(); lock (t) { var n = new Dictionary<string, string>(d, StringComparer.OrdinalIgnoreCase); foreach (var i in l) { if (i.Cam == null || i.Especial) continue; if (e == null) n.Remove(i.Cam); else n[i.Cam] = e; i.Etiqueta = e; } Gravar(n); } }
    // Quem é renomeado ou movido leva a etiqueta junto, e as pastas levam as do que há dentro.
    public static void Mudou(List<string[]> p) { Ler(); lock (t) { if (d.Count == 0) return; var n = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); bool m = false; foreach (var x in d) { string c = x.Key; foreach (var y in p) if (y[1] != null && (c.Equals(y[0], StringComparison.OrdinalIgnoreCase) || c.StartsWith(y[0].TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))) { c = y[1].TrimEnd('\\') + c.Substring(y[0].TrimEnd('\\').Length); m = true; break; } n[c] = x.Value; } if (m) Gravar(n); } }
    public static List<Item> Itens(string e, bool ex) { Ler(); var l = new List<Item>(); foreach (var x in d) if (x.Value == e) try { FileSystemInfo f = Directory.Exists(x.Key) ? (FileSystemInfo)new DirectoryInfo(x.Key) : new FileInfo(x.Key); if (f.Exists) l.Add(Item.De(f, ex)); } catch { } return l; }
    public static List<string> Usadas() { Ler(); var s = new HashSet<string>(d.Values); return new List<string>(Array.FindAll(Todas, s.Contains)); }
    public static FrameworkElement Bola(string e, double t) { return new System.Windows.Shapes.Ellipse { Width = t, Height = t, Fill = Pincel(e), VerticalAlignment = VerticalAlignment.Center }; }
  }

  static class Mais {
#if TESTE
    public static void Provas(string p) {
      var r = new List<string>(); Action<string, Func<object>> x = (n, f) => { try { r.Add(n + ": " + f()); } catch (Exception e) { r.Add(n + " ERRO " + e); } }; Func<string, string> a = n => Path.Combine(p, n); Func<string, Item> it = n => Item.De(Directory.Exists(a(n)) ? (FileSystemInfo)new DirectoryInfo(a(n)) : new FileInfo(a(n)), true);
      x("codigos", () => string.Join(" ", Codigos(a("nota.txt"), () => false))); x("texto", () => Texto(a("nota.txt"), 100).Length + " cortado=" + Texto(a("acento.txt"), 21).Replace("\n", "/") + " binario=" + (Texto(a("fotos\\x.bin"), 9999) == null));
      x("girar", () => { Func<string, string> t = n => { using (var f = File.OpenRead(a(n))) { var d = BitmapDecoder.Create(f, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); return d.Frames[0].PixelWidth + "x" + d.Frames[0].PixelHeight; } }; Girar(a("arte.png"), false); r.Add("png " + t("arte.png")); Girar(a("foto.jpg"), true); return t("foto.jpg"); });
      x("peso", () => Peso(p, () => false)); x("atalho", () => { Atalho(a("nota.txt"), p); return Sh.Alvo(a("nota.lnk")) ?? "sem alvo"; });
      x("lote", () => { var l = new List<Item> { it("b.txt"), it("c.txt") }; Lote.Trocar(Lote.Nomes(l, 0, "Peça", "")); return File.Exists(a("Peça 1.txt")) && File.Exists(a("Peça 2.txt")); }); x("troca cruzada", () => { File.WriteAllText(a("Peça 1.txt"), "um"); File.WriteAllText(a("Peça 2.txt"), "dois"); Lote.Trocar(new List<string[]> { new[] { a("Peça 1.txt"), a("Peça 2.txt") }, new[] { a("Peça 2.txt"), a("Peça 1.txt") } }); return File.ReadAllText(a("Peça 1.txt")); });
      x("nome repetido", () => { try { Lote.Trocar(new List<string[]> { new[] { a("Peça 1.txt"), a("nota.txt") } }); return "deixou"; } catch (Falha e) { return "recusou, " + File.ReadAllText(a("Peça 1.txt")); } }); x("volta atrás", () => { try { Lote.Trocar(new List<string[]> { new[] { a("Peça 1.txt"), a("z.txt") }, new[] { a("naoexiste"), a("y.txt") } }); return "?"; } catch { return File.Exists(a("Peça 1.txt")) && !File.Exists(a("z.txt")); } });
      x("etiqueta", () => { Etiquetas.Por(new List<Item> { it("nota.txt"), it("fotos\\x.bin") }, "azul"); Etiquetas.Mudou(new List<string[]> { new[] { a("fotos"), a("imagens") } }); return Etiquetas.De(a("imagens\\x.bin")) + " " + (Etiquetas.De(a("fotos\\x.bin")) ?? "-") + " " + Etiquetas.Itens("azul", true).Count; });
      x("lixeira", () => { string b = a("lx"); Directory.CreateDirectory(b); string o = a("sub\\apagado.txt"); Action<string, long, string, bool> faz = (id, q, tx, v2) => { var m = new MemoryStream(); var w = new BinaryWriter(m); w.Write(v2 ? 2L : 1L); w.Write(5L); w.Write(q); if (v2) { w.Write(o.Length + 1); w.Write(Encoding.Unicode.GetBytes(o + "\0")); } else { var z = new byte[520]; Encoding.Unicode.GetBytes(o).CopyTo(z, 0); w.Write(z); } File.WriteAllBytes(Path.Combine(b, "$I" + id), m.ToArray()); File.WriteAllText(Path.Combine(b, "$R" + id), tx); }; faz("AAAA.txt", 10, "velho", true); faz("BBBB.txt", 20, "novo", true); Lixo.Base = b; Lixo.Voltar(new List<string> { o }); string t1 = File.ReadAllText(o); File.Delete(o); Lixo.Voltar(new List<string> { o }); string t2 = File.ReadAllText(o); File.Delete(o); faz("CCCC.txt", 30, "versao1", false); Lixo.Voltar(new List<string> { o }); return t1 + " " + t2 + " " + File.ReadAllText(o) + " sobra=" + Directory.GetFiles(b).Length; });
      x("zip", () => { var w = Stopwatch.StartNew(); var l = Zips.Itens(a("grande.zip"), true); long t1 = w.ElapsedMilliseconds; w.Restart(); var l2 = Zips.Itens(a("grande.zip\\pasta 7"), true); return l.Count + " na raiz em " + t1 + " ms, " + l2.Count + " na pasta em " + w.ElapsedMilliseconds + " ms, busca " + Zips.Buscar(a("grande.zip"), n => n.Contains("99"), true).Count; });
      x("tirar", () => { var l = Zips.Itens(a("misto.zip"), true); l.Sort((p1, p2) => string.CompareOrdinal(p1.Nome, p2.Nome)); var q = new List<string>(); foreach (var i in l) q.Add(i.Nome + (i.Pasta ? "/" : "=" + i.Tam)); var o = Zips.Tirar(l.FindAll(i => i.Pasta || i.Ext == ".txt"), false); foreach (var f in o) q.Add(Directory.Exists(f) ? "dir com " + Directory.GetFiles(f, "*", SearchOption.AllDirectories).Length : Texto(f, 50).Trim()); return string.Join(" | ", q.ToArray()); });
      x("senha", () => { try { Zips.Tirar(Zips.Itens(a("senha.zip"), true), false); return "abriu?"; } catch (Falha e) { return Zips.Itens(a("senha.zip"), true).Count + " item listado; " + e.Message; } }); x("quebrado", () => { try { return Zips.Itens(a("quebrado.zip"), true).Count; } catch (Exception e) { return e.GetType().Name; } });
      File.WriteAllLines(a("provas.log"), r);
    }
#endif
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IElo { void a(); void b(); void c(); void d(); void e(); void f(); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s); void g(); void h(); void i(); void j(); void k(); void l(); void m(); void n(); void o(); void p(); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s); }
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class Elo { }
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", CharSet = CharSet.Unicode)] static extern bool Spi(int a, int b, string c, int f);
    public static void Atalho(string alvo, string dir) { string n = Path.GetFileName(alvo.TrimEnd('\\')); if (!Directory.Exists(alvo)) n = Path.GetFileNameWithoutExtension(n); string l = Acoes.Livre(dir, n == "" ? alvo.Substring(0, 1) : n, ".lnk"); try { var o = (IElo)new Elo(); o.SetPath(alvo); if (File.Exists(alvo)) o.SetWorkingDirectory(Path.GetDirectoryName(alvo)); ((System.Runtime.InteropServices.ComTypes.IPersistFile)o).Save(l, true); } catch (UnauthorizedAccessException) { throw new Falha("Você não tem permissão para criar itens nesta pasta."); } Desfazer.Criou(l); }
    static bool Ext(Item i, string l) { return !i.Pasta && !i.Especial && i.Ext != "" && ("|" + l + "|").IndexOf("|" + i.Ext.ToLowerInvariant() + "|") >= 0; }
    public static bool EhImagem(Item i) { return Ext(i, ".jpg|.jpeg|.png|.bmp"); } public static bool EhMidia(Item i) { return Ext(i, ".mp4|.m4v|.mov|.avi|.wmv|.mkv|.webm|.mp3|.wav|.m4a|.wma|.flac|.aac"); } public static bool EhPacote(Item i) { return Ext(i, ".zip|.7z|.rar|.tar|.gz|.tgz|.bz2|.xz|.cab"); }
    public static void Fundo(string c) { if (!Spi(20, 0, c, 3)) throw new Falha("O Windows não trocou o plano de fundo."); Ui.Recado("Plano de fundo trocado."); }
    static BitmapFrame Quadro(BitmapFrame f) {
#if TESTE
      try { return BitmapFrame.Create(f); } catch (NotImplementedException) { return BitmapFrame.Create(f, null, null, null); }
#else
      return BitmapFrame.Create(f);
#endif
    }
    public static void Girar(string c, bool dir) {
      string t = c + ".ks" + Guid.NewGuid().ToString("N").Substring(0, 8); try {
        using (var e = new FileStream(c, FileMode.Open, FileAccess.Read, FileShare.Read)) { var d = BitmapDecoder.Create(e, BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None); BitmapFrame f = d.Frames[0]; BitmapEncoder s; string x = Path.GetExtension(c).ToLowerInvariant(); if (x == ".jpg" || x == ".jpeg") { s = new JpegBitmapEncoder { QualityLevel = 95, Rotation = dir ? Rotation.Rotate90 : Rotation.Rotate270 }; s.Frames.Add(Quadro(f)); } else { s = x == ".png" ? (BitmapEncoder)new PngBitmapEncoder() : new BmpBitmapEncoder(); s.Frames.Add(BitmapFrame.Create(new TransformedBitmap(f, new RotateTransform(dir ? 90 : 270)))); } using (var o = File.Create(t)) s.Save(o); }
        File.Replace(t, c, null);
      } catch (UnauthorizedAccessException) { throw new Falha("Você não tem permissão para mudar itens nesta pasta."); } finally { try { File.Delete(t); } catch { } }
    }

    // O tar que vem no Windows abre 7z, rar, tar e outros; o zip continua com o nosso.
    static string Tar(string args, string dir) {
      string p = Path.Combine(Environment.SystemDirectory, "tar.exe"); if (!File.Exists(p)) throw new Falha("Este Windows não abre este tipo de arquivo compactado."); using (var x = Process.Start(new ProcessStartInfo(p, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, WorkingDirectory = dir })) { string e = x.StandardError.ReadToEnd(); x.WaitForExit(); return x.ExitCode == 0 ? null : e == "" ? "tar " + x.ExitCode : e; }
    }
    public static void Extrair(string c, Action<string> fim) {
      if (c.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) { Acoes.Extrair(c, fim); return; } string nome = Path.GetFileNameWithoutExtension(c); if (nome.EndsWith(".tar", StringComparison.OrdinalIgnoreCase)) nome = nome.Substring(0, nome.Length - 4); string d = Acoes.Livre(Path.GetDirectoryName(c), nome, ""); Ui.Recado("Extraindo...");
      Ui.Fundo(() => { Directory.CreateDirectory(d); string e; try { e = Tar("-xf \"" + c + "\"", d); var zona = Zips.Zona(c); if (e == null && zona != null) foreach (var f in Directory.GetFiles(d, "*", SearchOption.AllDirectories)) Zips.Marcar(f, zona); } catch { try { Directory.Delete(d); } catch { } throw; } if (e != null) { Dados.Erro(new Exception("extrair " + c + " " + e)); try { Directory.Delete(d); } catch { } throw new Falha("Não foi possível extrair este arquivo. Ele pode ter senha, estar com defeito ou precisar de um Windows mais novo."); } return d; }, x => { Ui.Recado("Arquivos extraídos."); fim(x); });
    }
    // Extrai numa pasta à parte e depois leva tudo para a pasta atual; se já existir algo com o mesmo nome, o Windows pergunta.
    public static void ExtrairAqui(string c, IntPtr h, Action<bool> fim) { string dir = Path.GetDirectoryName(c); Extrair(c, d => { var l = Directory.GetFileSystemEntries(d); if (l.Length == 0) { fim(true); return; } Sh.Operar(1, l, dir, false, h, ok => { try { if (Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); } catch { } fim(ok); }, false, false); }); }
    public static void Sete(List<Item> l, string dir, Action<string> fim) {
      string z = Acoes.Livre(dir, l.Count == 1 ? (l[0].Pasta ? l[0].Nome : Path.GetFileNameWithoutExtension(l[0].Nome)) : new DirectoryInfo(dir).Name.TrimEnd('\\', ':'), ".7z"); var s = new StringBuilder("-a -cf \"" + z + "\""); foreach (var i in l) { if (!string.Equals(Path.GetDirectoryName(i.Cam), dir, StringComparison.OrdinalIgnoreCase)) throw new Falha("Escolha itens de uma pasta só."); s.Append(" \"./" + i.Nome + "\""); } if (s.Length > 30000) throw new Falha("São itens demais. Junte tudo numa pasta e compacte a pasta."); Ui.Recado("Compactando...");
      Ui.Fundo(() => { var e = Tar(s.ToString(), dir); if (e != null) { Dados.Erro(new Exception("7z " + e)); try { File.Delete(z); } catch { } throw new Falha("Este Windows não conseguiu criar o arquivo 7z. Use ZIP."); } return z; }, x => { Ui.Recado("Arquivo compactado criado."); fim(x); });
    }

    // Códigos para conferir se um arquivo é idêntico ao original.
    static uint[] tab;
    static uint[] Tabela() { if (tab == null) { var t = new uint[256]; for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; t[i] = c; } tab = t; } return tab; }
    public static string[] Codigos(string c, Func<bool> parar) {
      var t = Tabela(); uint crc = 0xFFFFFFFF; using (var m = MD5.Create()) using (var s1 = SHA1.Create()) using (var s2 = SHA256.Create()) using (var f = new FileStream(c, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 20)) { var b = new byte[1 << 20]; int n; while ((n = f.Read(b, 0, b.Length)) > 0) { if (parar()) return null; for (int i = 0; i < n; i++) crc = t[(crc ^ b[i]) & 255] ^ (crc >> 8); m.TransformBlock(b, 0, n, null, 0); s1.TransformBlock(b, 0, n, null, 0); s2.TransformBlock(b, 0, n, null, 0); } m.TransformFinalBlock(b, 0, 0); s1.TransformFinalBlock(b, 0, 0); s2.TransformFinalBlock(b, 0, 0); Func<byte[], string> x = y => BitConverter.ToString(y).Replace("-", ""); return new[] { (crc ^ 0xFFFFFFFF).ToString("X8"), x(m.Hash), x(s1.Hash), x(s2.Hash) }; }
    }
    public static void Conferir(Window dona, Item i) {
      var s = new StackPanel(); s.Children.Add(Fab.Em(Fab.Linha(i.Nome, 14, "Tinta2"), 0, 0, 0, 6)); var gir = Ui.Girando(Tx.G("Calculando...")); s.Children.Add(gir); var cp = Ui.Campo("", double.NaN); var res = Ui.Texto("", 13, "Tinta2"); string[] r = null; bool fechou = false; var linhas = new StackPanel(); s.Children.Add(linhas); s.Children.Add(Fab.Em(Ui.Texto("Comparar com um código recebido", 12, "Tinta2"), 0, 12, 0, 4)); s.Children.Add(cp); s.Children.Add(Fab.Em(res, 0, 8));
      Action ver = () => { string v = cp.Text.Trim().Replace(" ", "").Replace("-", ""); if (r == null || v == "") { res.Text = ""; return; } bool ok = Array.Exists(r, x => x.Equals(v, StringComparison.OrdinalIgnoreCase)); res.Text = ok ? "Confere: o arquivo é idêntico ao original." : "Não confere com nenhum dos códigos."; res.SetResourceReference(TextBlock.ForegroundProperty, ok ? "TintaAzul" : "Tinta"); }; cp.TextChanged += (o, e) => ver();
      Ui.Fundo(() => Codigos(i.Cam, () => fechou), x => { if (x == null) return; r = x; s.Children.Remove(gir); string[] n = { "CRC32", "MD5", "SHA-1", "SHA-256" }; for (int k = 0; k < 4; k++) { string v = x[k]; var d = new DockPanel { Margin = new Thickness(0, 4, 0, 4) }; d.Children.Add(Fab.Doca(Fab.Leve(Ui.Icone("E8C8", 14), () => Clipboard.SetText(v), 34, 30, "Copiar"), Dock.Right)); var t = new StackPanel(); t.Children.Add(Ui.Texto(n[k], 12, "Tinta2")); var w = Ui.Texto(System.Text.RegularExpressions.Regex.Replace(v, "(.{8})(?=.)", "$1 "), 12); w.FontFamily = new FontFamily("Consolas"); t.Children.Add(w); d.Children.Add(t); linhas.Children.Add(d); } ver(); }, m => { s.Children.Remove(gir); res.Text = m; });
      Caixa.Perguntar(dona, "Conferir arquivo", s, null, "Fechar"); fechou = true;
    }
    // Começo do arquivo como texto; null quando não é texto.
    public static string Texto(string c, int max) {
      using (var f = new FileStream(c, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { var b = new byte[(int)Math.Min(max, f.Length)]; int n = 0, k; while (n < b.Length && (k = f.Read(b, n, b.Length - n)) > 0) n += k; string fim = f.Length > n ? "\n..." : ""; if (n > 1 && (b[0] == 0xFF && b[1] == 0xFE || b[0] == 0xFE && b[1] == 0xFF)) return (b[0] == 0xFF ? Encoding.Unicode : Encoding.BigEndianUnicode).GetString(b, 2, (n - 2) & ~1) + fim; int ruins = 0; for (int i = 0; i < n; i++) { if (b[i] == 0) return null; if (b[i] < 9 || b[i] > 13 && b[i] < 32 && b[i] != 27) ruins++; } if (ruins > n / 50) return null; int o = n > 2 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF ? 3 : 0;
        int m = n; if (fim != "") while (m > o && m > n - 4 && (b[m - 1] & 0x80) != 0) m--; try { return new UTF8Encoding(false, true).GetString(b, o, m - o) + fim; } catch (ArgumentException) { return Encoding.Default.GetString(b, o, n - o) + fim; } }
    }
    public static long Peso(string d, Func<bool> parar) { long t = 0; var q = new Stack<string>(); q.Push(d); while (q.Count > 0) { if (parar()) return -1; try { foreach (var f in new DirectoryInfo(q.Pop()).EnumerateFileSystemInfos()) { if ((f.Attributes & FileAttributes.Directory) != 0) { if ((f.Attributes & FileAttributes.ReparsePoint) == 0) q.Push(f.FullName); } else t += ((FileInfo)f).Length; } } catch { } } return t; }
  }

  // Prévia rápida com a barra de espaço.
  class Olhada : Window {
    readonly Grid corpo = new Grid(); readonly TextBlock nome; readonly Janela j; MediaElement midia; DispatcherTimer tMidia; int vez; public Item Atual;
    public Olhada(Janela j, Window dona) {
      this.j = j; Owner = dona; Width = Math.Min(980, SystemParameters.WorkArea.Width * .8); Height = Math.Min(680, SystemParameters.WorkArea.Height * .8); WindowStyle = WindowStyle.None; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner; FlowDirection = Tx.Fluxo; FontFamily = new FontFamily(Tx.Fonte.Replace("Variable Text", "Variable Text")); FontSize = 14; UseLayoutRounding = true; MinWidth = 320; MinHeight = 240; SetResourceReference(BackgroundProperty, "Dialogo"); SetResourceReference(ForegroundProperty, "Tinta"); System.Windows.Shell.WindowChrome.SetWindowChrome(this, new System.Windows.Shell.WindowChrome { CaptionHeight = 44, GlassFrameThickness = new Thickness(1), ResizeBorderThickness = new Thickness(6), UseAeroCaptionButtons = false });
      var g = new Grid(); g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) }); g.RowDefinitions.Add(new RowDefinition()); var d = new DockPanel { Margin = new Thickness(16, 0, 6, 0) }; var fe = Fab.Leve(Ui.Icone("E711", 12), Close, 38, 32, "Fechar"); var ab = Fab.Leve(Fab.Em(Fab.Linha("Abrir", 13), 12, 0, 12), () => { var i = Atual; Close(); j.AbrirDaPrevia(i); }, double.NaN, 32, "Abrir"); foreach (var b in new[] { fe, ab }) { System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(b, true); d.Children.Add(Fab.Doca(b, Dock.Right)); } nome = Fab.Linha("", 14, "Tinta", true); d.Children.Add(nome); g.Children.Add(d); g.Children.Add(Fab.Lin(corpo, 1)); Content = g; corpo.Margin = new Thickness(16, 0, 16, 16);
      SourceInitialized += (o, e) => { var x = new WindowInteropHelper(this).Handle; int c = 2; try { Win.DwmSetWindowAttribute(x, 33, ref c, 4); } catch { } }; Closed += (o, e) => { vez++; Parar(); j.PreviaFechou(this); };
      PreviewKeyDown += (o, e) => { int p = e.Key == Key.Up || e.Key == Key.Left ? -1 : e.Key == Key.Down || e.Key == Key.Right ? 1 : 0; if (p != 0) j.PreviaAnda(p); else if (e.Key == Key.Space || e.Key == Key.Escape) Close(); else if (e.Key == Key.Enter) { var i = Atual; Close(); Ui.Tentar(() => j.AbrirDaPrevia(i)); } else return; e.Handled = true; };
    }
    void Parar() { if (tMidia != null) { tMidia.Stop(); tMidia = null; } if (midia != null) { try { midia.Stop(); midia.Close(); } catch { } midia = null; } corpo.Children.Clear(); }
    void Por(UIElement u) { corpo.Children.Clear(); corpo.Children.Add(u); }
    public void Mostrar(Item i) {
      Atual = i; int v = ++vez; Title = i.Nome; nome.Text = i.Nome; Parar(); if (i.NoZip != null && !i.Pasta && i.Tam < 300 << 20) { Ui.Fundo(() => Item.De(new FileInfo(Zips.Tirar(new List<Item> { i }, false)[0]), true), x => { if (v == vez) Exibir(x, v); }, m => { if (v == vez) Info(i, v); }); return; } Exibir(i, v);
    }
    void Exibir(Item i, int v) {
      if (i.Pasta || i.NoZip != null) { Info(i, v); return; } if (Mais.EhMidia(i)) { Midia(i, v); return; } bool img = Mais.EhImagem(i) || ".gif.webp.tif.tiff.heic.ico".Contains(i.Ext.ToLowerInvariant()) && i.Ext != "";
      Ui.Fundo<object>(() => { if (!img) { var t = Mais.Texto(i.Cam, 300000); if (t != null) return t; } var m = Sh.Miniatura(i.Cam, 1400); if (m == null && img) { var b = new BitmapImage(); using (var f = new FileStream(i.Cam, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = f; b.EndInit(); } b.Freeze(); m = b; } return m; }, r => {
        if (v != vez) return; var s = r as string; if (s != null) { var x = new TextBox { Style = Ui.E("Campo"), Text = s, IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, FontFamily = new FontFamily("Consolas"), FontSize = 13, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalContentAlignment = VerticalAlignment.Top, Padding = new Thickness(10), Background = Brushes.Transparent }; x.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(/*~*/"<ControlTemplate TargetType='TextBox' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><Border Background='{DynamicResource Cartao}' CornerRadius='4'><ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}' Focusable='False'/></Border></ControlTemplate>"); Por(x); return; }
        var q = r as ImageSource; if (q == null) { Info(i, v); return; } var im = new Image { Source = q, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); Por(im);
      }, m => { if (v == vez) Info(i, v); });
    }
    void Info(Item i, int v) {
      var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }; var im = Fab.Img(null, 128); if (i.NoZip != null) im.SetBinding(Image.SourceProperty, new System.Windows.Data.Binding(/*~*/"Grande") { Source = i }); else Fila.Imagem(i.Especial ? null : i.Cam, i.Pid, 256, true, x => im.Source = x); s.Children.Add(im); var n = Ui.Texto(i.Nome, 18, "Tinta", true); n.TextAlignment = TextAlignment.Center; s.Children.Add(Fab.Em(n, 0, 16, 0, 6)); var t = Ui.Texto(i.Tipo + (i.Pasta || i.Tam < 0 ? "" : "  |  " + Win.Tamanho(i.Tam)) + (i.DataT == "" ? "" : "  |  " + i.DataT), 13, "Tinta2"); t.TextAlignment = TextAlignment.Center; s.Children.Add(t); Por(s);
      if (i.Pasta && !i.Especial) { var tm = Ui.Texto(Tx.G("Calculando..."), 13, "Tinta2"); tm.TextAlignment = TextAlignment.Center; s.Children.Add(Fab.Em(tm, 0, 6)); Ui.Fundo(() => Mais.Peso(i.Cam, () => v != vez), x => { if (v == vez) tm.Text = Win.Tamanho(x); }); }
    }
    void Midia(Item i, int v) {
      var g = new Grid(); g.RowDefinitions.Add(new RowDefinition()); g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); midia = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, Stretch = Stretch.Uniform, ScrubbingEnabled = true }; var m = midia; bool toca = true, puxa = false; var ic = Ui.Icone("E769", 16); var sl = new Slider { Minimum = 0, Maximum = 1, VerticalAlignment = VerticalAlignment.Center, Width = double.NaN, HorizontalAlignment = HorizontalAlignment.Stretch }; Action alt = () => { toca = !toca; if (toca) m.Play(); else m.Pause(); ic.Text = toca ? "\uE769" : "\uE768"; };
      var bar = new DockPanel { Margin = new Thickness(0, 10, 0, 0) }; bar.Children.Add(Fab.Leve(ic, alt, 40, 36, "Tocar ou pausar")); var tp = Ui.Texto("", 12, "Tinta2"); bar.Children.Add(Fab.Doca(Fab.Em(tp, 10), Dock.Right)); bar.Children.Add(Fab.Em(sl, 10)); if (!".mp4.m4v.mov.avi.wmv.mkv.webm".Contains(i.Ext.ToLowerInvariant())) { var c = Fab.Img(null, 160); Fila.Imagem(i.Cam, IntPtr.Zero, 256, true, x => c.Source = x); g.Children.Add(c); } g.Children.Add(m); g.Children.Add(Fab.Lin(bar, 1)); Por(g);
      m.MediaFailed += (o, e) => { if (v == vez) { Parar(); Info(i, v); } }; m.MediaEnded += (o, e) => { m.Position = TimeSpan.Zero; if (toca) alt(); }; sl.ValueChanged += (o, e) => { if (!puxa && m.NaturalDuration.HasTimeSpan) m.Position = TimeSpan.FromSeconds(sl.Value * m.NaturalDuration.TimeSpan.TotalSeconds); };
      tMidia = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }; tMidia.Tick += (o, e) => { if (!m.NaturalDuration.HasTimeSpan) return; var d = m.NaturalDuration.TimeSpan; puxa = true; sl.Value = d.TotalSeconds > 0 ? m.Position.TotalSeconds / d.TotalSeconds : 0; puxa = false; tp.Text = m.Position.ToString(@"m\:ss") + " / " + d.ToString(@"m\:ss"); }; tMidia.Start(); m.Source = new Uri(i.Cam); m.Play();
    }
  }

  partial class Janela {
    // ---------- painel duplo ----------
    // O segundo painel é outro explorador completo, encaixado nesta janela sem a lista lateral e sem guias.
    readonly Janela dono; Janela dois; bool noDois; readonly Grid raiz; Olhada previa; readonly List<string> fechadas = new List<string>(); readonly List<TextBlock> rotulos = new List<TextBlock>(); string filtro = ""; DispatcherTimer tFiltro; static int primeiro = -1; bool semLado = Dados.Op("arqlado", "1") == "0";
    Window jan { get { return dono != null ? dono.w : w; } } double Larg { get { return F<Border>("Topo").ActualWidth; } } Janela Outro { get { return dono ?? dois; } } Janela Ativa { get { return dois != null && noDois ? dois : this; } }
    void Dois(string cam = null) {
      if (esc != null) return; if (dono != null) { dono.Dois(cam); return; } if (dois != null) { if (cam != null) dois.Ir(cam); else FecharDois(); return; }
      dois = new Janela(cam ?? (g.Cam.StartsWith("etiqueta:") ? "inicio" : g.Cam), null, false, null, this); var r = dois.raiz; dois.w.Content = null; r.RowDefinitions[0].Height = new GridLength(0); r.Margin = new Thickness(0); Grid.SetRow(r, 1); Grid.SetRowSpan(r, 4); Grid.SetColumn(r, 2); raiz.Children.Add(r); F<ColumnDefinition>("ColA").Width = new GridLength(1.25, GridUnitType.Star); F<ColumnDefinition>("ColB").Width = new GridLength(1, GridUnitType.Star); F<GridSplitter>("Meio").Visibility = Visibility.Visible;
      r.PreviewMouseDown += (o, e) => Foco(true); r.GotKeyboardFocus += (o, e) => { Foco(true); e.Handled = true; }; Foco(true); Tamanhos(); Colunas(); dois.L.Focus();
    }
    void FecharDois() { if (dois == null) return; var d = dois; dois = null; d.vez++; d.Vigiar(null); raiz.Children.Remove(d.raiz); F<ColumnDefinition>("ColA").Width = new GridLength(1, GridUnitType.Star); F<ColumnDefinition>("ColB").Width = new GridLength(0); F<GridSplitter>("Meio").Visibility = Visibility.Collapsed; noDois = false; raiz.Opacity = 1; F<DockPanel>("Pe").Opacity = 1; Tamanhos(); Colunas(); L.Focus(); }
    void Colunas() { if (L.Visibility == Visibility.Visible && lista == g.Cam) Ordenar(Nomes(), Rolagem()); }
    // A barra de baixo do painel sem uso fica apagada, para saber onde o teclado vai agir.
    void Foco(bool d) { noDois = d; if (dois == null) return; F<DockPanel>("Pe").Opacity = d ? .45 : 1; dois.F<DockPanel>("Pe").Opacity = d ? 1 : .45; }
    void Tamanhos() { double l = Larg; bool peq = l < 760, par = dono != null || dois != null; F<ColumnDefinition>("ColLado").Width = new GridLength(dono != null || semLado || (par ? l < 520 : peq) ? 0 : 210); F<Grid>("CaixaBusca").Width = l < 560 ? 110 : peq ? 140 : 220; foreach (var t in rotulos) { bool some = l < 640; t.Visibility = some ? Visibility.Collapsed : Visibility.Visible; ((Button)t.Tag).ToolTip = some ? t.Text : null; } Comandos_(); }
    void Lateral() { if (dono != null) { dono.Lateral(); return; } semLado = !semLado; Dados.Por("arqlado", semLado ? 0 : 1); Tamanhos(); }
    void ParaOutro(bool mover) { var o = Outro; if (o == null) return; o.Exige(); var l = Sel().FindAll(x => !x.Especial).ConvertAll(x => x.Cam); if (l.Count > 0) Acoes.Levar(l, o.g.Cam, mover, h, ok => { Abrir(true); o.Abrir(true); }); }

    // ---------- guias ----------
    void Lembrar(Guia n) { fechadas.Add(n.Cam); if (fechadas.Count > 20) fechadas.RemoveAt(0); }
    void Reabrir() { if (fechadas.Count == 0) { Ui.Recado("Nenhuma guia foi fechada."); return; } var c = fechadas[fechadas.Count - 1]; fechadas.RemoveAt(fechadas.Count - 1); Nova(c); }
    void FecharVarias(Predicate<int> quais, Guia fica) { for (int i = guias.Count - 1; i >= 0; i--) if (guias[i] != fica && quais(i)) { Lembrar(guias[i]); guias.RemoveAt(i); } if (!guias.Contains(g)) { g = null; Usar(fica); } else Guias(); }
    void MenuGuia(Guia n, UIElement a) { int i = guias.IndexOf(n); var m = Mn.Novo(); Mn.Item(m, "Nova guia", "E710", () => Nova("inicio"), true, "Ctrl+T"); Mn.Item(m, "Duplicar guia", "E8C8", () => Nova(n.Cam), true, "Ctrl+Shift+K"); Mn.Item(m, "Reabrir guia fechada", "E7A7", Reabrir, fechadas.Count > 0, "Ctrl+Shift+T"); Mn.Traco(m); Mn.Item(m, "Fechar guia", "E711", () => FecharGuia(n), true, "Ctrl+W"); Mn.Item(m, "Fechar as outras guias", null, () => FecharVarias(k => true, n), guias.Count > 1); Mn.Item(m, "Fechar as guias à esquerda", null, () => FecharVarias(k => k < i, n), i > 0); Mn.Item(m, "Fechar as guias à direita", null, () => FecharVarias(k => k > i, n), i < guias.Count - 1); Mn.Mostrar(m, a); }

    // ---------- filtro da pasta ----------
    void Filtro(bool abrir) { var c = F<TextBox>("Filtro"); if (abrir) { c.Visibility = Visibility.Visible; c.Focus(); c.SelectAll(); return; } bool tinha = filtro != ""; filtro = ""; c.Text = ""; if (tFiltro != null) tFiltro.Stop(); c.Visibility = Visibility.Collapsed; if (tinha && lista == g.Cam) Abrir(true); }
    void SemFiltro() { if (tFiltro != null) tFiltro.Stop(); filtro = ""; var c = F<TextBox>("Filtro"); c.Text = ""; c.Visibility = Visibility.Collapsed; }
    void PrepararFiltro() { var c = F<TextBox>("Filtro"); c.ToolTip = "Filtrar esta pasta"; Ui.AutomationNome(c, "Filtrar esta pasta"); tFiltro = T(180, () => { filtro = F<TextBox>("Filtro").Text.Trim(); if (lista == g.Cam) Abrir(true); }); c.TextChanged += (o, e) => { if (c.Text.Trim() != filtro) { tFiltro.Stop(); tFiltro.Start(); } }; c.PreviewKeyDown += (o, e) => { if (e.Key == Key.Escape) { e.Handled = true; Filtro(false); L.Focus(); } else if (e.Key == Key.Down || e.Key == Key.Enter) { e.Handled = true; if (itens.Count > 0 && L.SelectedIndex < 0) L.SelectedIndex = 0; L.Focus(); } }; }

    // ---------- prévia ----------
    void Espiar() { var l = Sel(); if (l.Count == 0 || l[0].Especial && l[0].NoZip == null) return; previa = new Olhada(this, jan); previa.Mostrar(l[0]); previa.Show(); previa.Activate(); }
    public void PreviaFechou(Olhada p) { if (previa == p) previa = null; jan.Activate(); L.Focus(); }
    public void PreviaAnda(int d) { int k = itens.IndexOf(previa == null ? null : previa.Atual); if (k < 0) return; k += d; if (k < 0 || k >= itens.Count || itens[k].Especial && itens[k].NoZip == null) return; Limpar(); Somar(itens[k]); L.ScrollIntoView(itens[k]); previa.Mostrar(itens[k]); }
    public void AbrirDaPrevia(Item i) { AbrirItem(i); }

    // ---------- tamanho das pastas ----------
    void Pesar(int v) { if (Dados.Op("arqtam", "0") != "1" || !Real(g.Cam)) return; var l = itens.FindAll(i => i.Pasta && i.Tam < 0); if (l.Count == 0) return; var t = new System.Threading.Thread(() => { foreach (var i in l) { long n = Mais.Peso(i.Cam, () => v != vez); if (n < 0) return; i.Tam = n; var x = i; w.Dispatcher.BeginInvoke((Action)(() => x.Mudou(/*~*/"TamT")), DispatcherPriority.Background); } w.Dispatcher.BeginInvoke((Action)(() => { if (v == vez && ordem == "Tamanho") Ordenar(Nomes(), Rolagem()); })); }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal }; t.Start(); }

    // ---------- ações ----------
    void Voltar(bool volta) { Desfazer.Fazer(volta, h, ok => { Abrir(true); if (Outro != null) Outro.Abrir(true); }); }
    void PastaCom() { Exige(); var l = Sel().FindAll(x => !x.Especial).ConvertAll(x => x.Cam); if (l.Count == 0) return; string n = Caixa.Texto(jan, "Nova pasta com a seleção", Tx.G("Nova pasta"), Tx.G("Criar")); if (string.IsNullOrEmpty(n)) return; if (n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) throw new Falha("Um nome de arquivo não pode ter: \\ / : * ? \" < > |"); string d = Acoes.Livre(g.Cam, n, ""); try { Directory.CreateDirectory(d); } catch (UnauthorizedAccessException) { throw new Falha("Você não tem permissão para criar itens nesta pasta."); } Desfazer.Criou(d); g.Sel = Path.GetFileName(d); Acoes.Levar(l, d, true, h, ok => { if (!ok) try { Directory.Delete(d); } catch { } Abrir(); }); }
    void AtalhoDe() { Exige(); foreach (var i in Sel()) if (!i.Especial) Mais.Atalho(i.Cam, g.Cam); Abrir(true); }
    void ColarAtalho() { Exige(); foreach (string f in Clipboard.GetFileDropList()) Mais.Atalho(f, g.Cam); Abrir(true); }
    void Inverter() { if (L.SelectionMode == SelectionMode.Single) return; var s = new HashSet<Item>(Sel()); mexendo = true; L.SelectedItems.Clear(); foreach (var i in itens) if (!s.Contains(i)) L.SelectedItems.Add(i); mexendo = false; Estado(); }
    void Girar(bool dir) { var l = Sel().FindAll(Mais.EhImagem); Ui.Fundo(() => { foreach (var i in l) Mais.Girar(i.Cam, dir); return 0; }, x => { foreach (var i in l) i.Refazer(); Abrir(true); Detalhes(); }); }
    void RenVarios() {
      var l = Sel().FindAll(x => !x.Especial); if (l.Count < 2) return; int modo = 0; var s = new StackPanel(); var a = Ui.Campo(Path.GetFileNameWithoutExtension(l[0].Nome), double.NaN); var b = Ui.Campo("", double.NaN); var ra = Ui.Texto("", 12, "Tinta2"); var rb = Ui.Texto("Trocar por", 12, "Tinta2"); var ver = Ui.Texto("", 12, "Tinta2");
      Action mostra = () => { ra.Text = modo == 0 ? "Nome" : "Procurar"; rb.Visibility = b.Visibility = modo == 1 ? Visibility.Visible : Visibility.Collapsed; var p = Lote.Nomes(l, modo, a.Text.Trim(), b.Text); var t = new List<string>(); foreach (var x in p) { if (t.Count == 4) { t.Add("..."); break; } t.Add(Path.GetFileName(x[0]) + "  \u2192  " + Path.GetFileName(x[1])); } ver.Text = t.Count == 0 ? "Nenhum nome muda." : string.Join("\n", t.ToArray()); };
      var cb = Ui.Lista(new[] { Tx.G("Mesmo nome com número"), Tx.G("Trocar um texto") }, 0, i => { modo = i; if (i == 1) a.Text = ""; mostra(); }); cb.HorizontalAlignment = HorizontalAlignment.Stretch; a.TextChanged += (o, e) => mostra(); b.TextChanged += (o, e) => mostra(); s.Children.Add(cb); s.Children.Add(Fab.Em(ra, 0, 12, 0, 4)); s.Children.Add(a); s.Children.Add(Fab.Em(rb, 0, 12, 0, 4)); s.Children.Add(b); s.Children.Add(Fab.Em(ver, 0, 14)); mostra(); a.Loaded += (o, e) => a.Dispatcher.BeginInvoke((Action)(() => { a.Focus(); a.SelectAll(); }), DispatcherPriority.Input);
      if (!Caixa.Perguntar(jan, "Renomear " + l.Count + " itens", s, "Renomear")) return; if (modo == 0 && a.Text.Trim() == "") throw new Falha("Digite um nome."); if ((a.Text + b.Text).IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) throw new Falha("Um nome de arquivo não pode ter: \\ / : * ? \" < > |"); var pares = Lote.Nomes(l, modo, a.Text.Trim(), b.Text); if (pares.Count > 0) Ui.Fundo(() => { Lote.Trocar(pares); return 0; }, x => { Desfazer.Trocou(pares); Ui.Recado("Itens renomeados."); Abrir(); });
    }
    void MenuEtiqueta(ItemsControl m, List<Item> l) { foreach (var x in Etiquetas.Todas) { var e = x; bool ja = l.TrueForAll(i => i.Etiqueta == e); var it = Mn.Item(m, Etiquetas.Nome(e), null, () => Etiquetar(l, ja ? null : e), true, null, ja); if (!ja) it.Icon = Etiquetas.Bola(e, 12); } Mn.Traco(m); Mn.Item(m, "Tirar etiqueta", null, () => Etiquetar(l, null), l.Exists(i => i.Etiqueta != null)); }
    void Etiquetar(List<Item> l, string e) { Etiquetas.Por(l, e); (dono ?? this).Lado(); if (g.Cam.StartsWith("etiqueta:")) Abrir(true); }
    void LadoEtiquetas(StackPanel s) { var u = Etiquetas.Usadas(); if (u.Count == 0) return; Tr(s); foreach (var x in u) { var e = x; Ld(s, Etiquetas.Nome(e), "etiqueta:" + e); } }
    void RenEtiqueta(string e) { var n = Caixa.Texto(jan, "Nome da etiqueta", Etiquetas.Nome(e), "Salvar"); if (n != null) { Etiquetas.Nomear(e, n); (dono ?? this).Lado(); if (g.Cam == "etiqueta:" + e) { Trilha(); Guias(); } } }

    // Itens novos do menu do botão direito.
    void MenuMais(ItemsControl m, List<Item> l) {
      var i = l[0]; bool um = l.Count == 1, img = l.TrueForAll(Mais.EhImagem); if (Real(g.Cam)) Mn.Item(m, "Nova pasta com a seleção", "E8F4", PastaCom); if (Real(g.Cam)) Mn.Item(m, "Criar atalho", "E71B", AtalhoDe); if (Outro != null && Real(Outro.g.Cam)) { Mn.Item(m, "Copiar para o outro painel", "E8C8", () => ParaOutro(false)); Mn.Item(m, "Mover para o outro painel", "E8DE", () => ParaOutro(true)); }
      MenuEtiqueta(Mn.Item(m, Tx.G("Etiqueta"), "E8EC", null), l); if (img) { var s = Mn.Item(m, "Imagem", "E91B", null); Mn.Item(s, "Girar para a direita", "E7AD", () => Girar(true)); Mn.Item(s, "Girar para a esquerda", "E7A7", () => Girar(false)); if (um) Mn.Item(s, "Definir como plano de fundo", "E771", () => Mais.Fundo(i.Cam)); }
      string x = i.Pasta ? "" : i.Ext.ToLowerInvariant(); if (um && (x == ".ttf" || x == ".otf" || x == ".ttc")) Mn.Item(m, "Instalar fonte", "E896", () => Sh.Abrir(i.Cam, null, /*~*/"install")); if (um && x == ".inf") Mn.Item(m, "Instalar driver", "E896", () => Sh.Abrir("pnputil.exe", "/add-driver \"" + i.Cam + "\" /install", "runas")); if (um && x == ".ps1") Mn.Item(m, "Executar com PowerShell", "E756", () => Sh.Abrir("powershell.exe", "-NoExit -ExecutionPolicy Bypass -File \"" + i.Cam + "\"", null, g.Cam)); if (um && !i.Pasta) Mn.Item(m, "Conferir arquivo", "E73E", () => Mais.Conferir(jan, i));
    }

    // ---------- lista de comandos ----------
    void Comando() {
      var l = new List<KeyValuePair<string[], Action>>(); Action<string, string, Action> p = (n, k, a) => l.Add(new KeyValuePair<string[], Action>(new[] { n, k }, a)); bool sel = L.SelectedItems.Count > 0;
      p("Nova guia", "Ctrl+T", () => Nova("inicio")); p("Duplicar guia", "Ctrl+Shift+K", () => Nova(g.Cam)); p("Reabrir guia fechada", "Ctrl+Shift+T", (dono ?? this).Reabrir); p("Painel duplo", "Ctrl+Shift+S", () => Dois()); p("Mostrar ou esconder o painel lateral", "Ctrl+B", Lateral); p("Filtrar esta pasta", "Ctrl+Shift+F", () => Filtro(true)); p("Pesquisar", "Ctrl+F", () => busca.Focus()); p("Digitar o caminho", "Ctrl+L", Digitar); p(Tx.G("Desfazer"), "Ctrl+Z", () => Voltar(true)); p(Tx.G("Refazer"), "Ctrl+Y", () => Voltar(false)); p("Atualizar", "F5", () => Abrir(true)); p("Início", "", () => Ir("inicio")); p("Este Computador", "", () => Ir("pc")); p("Lixeira", "", () => Ir("lixeira"));
      if (Real(g.Cam)) { p("Nova pasta", "Ctrl+Shift+N", NovaPasta); p("Abrir no Terminal", "", () => Acoes.Terminal(g.Cam)); p("Copiar caminho da pasta", "", () => Clipboard.SetText(g.Cam)); if (Acoes.TemColar) { p("Colar", "Ctrl+V", Colar); p("Colar como atalho", "", ColarAtalho); } } p("Selecionar tudo", "Ctrl+A", () => L.SelectAll()); p("Inverter seleção", "", Inverter);
      if (sel) { p("Prévia", Tx.G("Espaço"), Espiar); p("Copiar", "Ctrl+C", CopiarSel); p("Recortar", "Ctrl+X", () => Acoes.Copiar(Sel(), true)); p("Renomear", "F2", Renomear); p("Excluir", "Delete", () => Excluir(false)); p("Propriedades", "Alt+Enter", () => Acoes.Propriedades(Sel(), h)); if (Real(g.Cam)) { p("Nova pasta com a seleção", "", PastaCom); p("Criar atalho", "", AtalhoDe); } var u = Sel(); if (u.Count == 1 && !u[0].Pasta && !u[0].Especial) p("Conferir arquivo", "", () => Mais.Conferir(jan, u[0])); }
      foreach (var x in new[] { /*~*/"Detalhes", /*~*/"Blocos", /*~*/"Grandes", /*~*/"Enormes" }) { var k = x; p(k == "Detalhes" ? "Detalhes" : k == "Blocos" ? "Blocos" : k == "Grandes" ? "Ícones grandes" : "Ícones extra grandes", "", () => Modo(k)); }
      var c = Ui.Campo("", double.NaN); var s = new StackPanel(); var r = new StackPanel(); s.Children.Add(c); s.Children.Add(Fab.Em(new ScrollViewer { Height = 300, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = r, Focusable = false }, 0, 10)); Action faz = null; int at = 0; var bs = new List<Button>(); var ac = new List<Action>();
      Action pinta = () => { for (int i = 0; i < bs.Count; i++) if (i == at) { bs[i].SetResourceReference(Control.BackgroundProperty, "Selecao"); bs[i].BringIntoView(); } else bs[i].Background = Brushes.Transparent; }; Action<Action> vai = a => { faz = a; Window.GetWindow(c).Close(); };
      Action monta = () => { r.Children.Clear(); bs.Clear(); ac.Clear(); at = 0; foreach (var x in l) { if (System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(x.Key[0], c.Text.Trim(), System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) < 0) continue; var a = x.Value; var d = new DockPanel { Margin = new Thickness(10, 0, 10, 0) }; d.Children.Add(Fab.Doca(Fab.Linha(x.Key[1], 12, "Tinta2"), Dock.Right)); d.Children.Add(Fab.Linha(x.Key[0], 13)); var b = Fab.Leve(d, () => vai(a), double.NaN, 34, x.Key[0]); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Focusable = false; r.Children.Add(b); bs.Add(b); ac.Add(a); } pinta(); };
      c.TextChanged += (o, e) => monta(); c.PreviewKeyDown += (o, e) => { if (e.Key == Key.Down && at < bs.Count - 1) { at++; pinta(); } else if (e.Key == Key.Up && at > 0) { at--; pinta(); } else if (e.Key == Key.Enter && bs.Count > 0) vai(ac[at]); else return; e.Handled = true; }; monta(); Caixa.Perguntar(jan, "Lista de comandos", s, null, "Fechar"); if (faz != null) w.Dispatcher.BeginInvoke((Action)(() => Ui.Tentar(faz)), DispatcherPriority.Background);
    }

    // Atalhos novos. As teclas são as mesmas do Files sempre que não brigam com as que já existiam aqui.
    Action Novos(Key k, ModifierKeys m, bool txt) {
      bool c = m == ModifierKeys.Control, cs = m == (ModifierKeys.Control | ModifierKeys.Shift), tem = L.SelectedItems.Count > 0; if (esc != null) return null; if (dono != null) { if (c && (k == Key.T || k == Key.Tab) || cs && (k == Key.T || k == Key.Tab)) return dono.Atalho(k, m, txt); if (c && k == Key.W) return dono.FecharDois; }
      if (cs && k == Key.T) return Reabrir; if (cs && k == Key.K) return () => Nova(g.Cam); if (cs && k == Key.S) return () => Dois(); if (cs && k == Key.F) return () => Filtro(true); if (cs && k == Key.P) return Comando; if (c && k == Key.B && !txt) return Lateral; if (cs && k == Key.Right && Outro != null && !txt) return () => { var o = Outro; (dono ?? this).Foco(dono == null); o.L.Focus(); }; if (c && k == Key.R) return () => Abrir(true);
      if (txt) return null; if (c && k == Key.Z) return () => Voltar(true); if (c && k == Key.Y || cs && k == Key.Z) return () => Voltar(false); if (c && k == Key.H) return () => { Ocultos(); }; if (c && k == Key.Oem3) return () => { Exige(); Acoes.Terminal(g.Cam); }; if (L.Visibility != Visibility.Visible) return null;
      if (m == 0 && k == Key.Space && tem) return Espiar; if (cs && k == Key.V) return () => { var l = Sel(); if (l.Count == 1 && l[0].Pasta && !l[0].Especial) Acoes.Colar(l[0].Cam, h, ok => Abrir(true)); }; if ((c || cs) && k == Key.E) return () => { var l = Sel(); if (l.Count != 1 || !Mais.EhPacote(l[0])) return; if (cs) Mais.ExtrairAqui(l[0].Cam, h, ok => Abrir(true)); else Mais.Extrair(l[0].Cam, x => Ir(x)); }; return null;
    }
    void Ocultos() { Reg.Gravar(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", Item.Ocultos ? 2 : 1); Abrir(true); }
  }
}
