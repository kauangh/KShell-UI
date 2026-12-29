using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;

namespace Config {
  // Lê só o índice que fica no fim do zip, sem descompactar nada; por isso a lista sai na hora, mesmo em arquivos enormes.
  static class Zips {
    class Indice { public string Chave; public readonly Dictionary<string, Dictionary<string, Item>> Pastas = new Dictionary<string, Dictionary<string, Item>>(StringComparer.OrdinalIgnoreCase); }
    static readonly List<Indice> cache = new List<Indice>();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string n, uint a, int s, IntPtr x, int c, int f, IntPtr t);

    // Nomes antigos, sem marca de UTF-8, usam a página de código do DOS, como no Windows.
    public static ZipArchive Abrir(string z) { System.Text.Encoding e = null; try { e = System.Text.Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage); } catch { } var f = new FileStream(z, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16); try { return new ZipArchive(f, ZipArchiveMode.Read, false, e); } catch { f.Dispose(); throw; } }
    static void Partir(string c, out string z, out string dentro) { int i = c.IndexOf(".zip", StringComparison.OrdinalIgnoreCase); while (i > 0 && !File.Exists(c.Substring(0, i + 4))) i = c.IndexOf(".zip", i + 4, StringComparison.OrdinalIgnoreCase); if (i < 0) throw new Falha("O Windows não abriu este local."); z = c.Substring(0, i + 4); dentro = c.Substring(i + 4).Trim('\\'); }
    static Dictionary<string, Item> Pasta(Indice x, string z, string d) {
      Dictionary<string, Item> r; if (x.Pastas.TryGetValue(d, out r)) return r; x.Pastas[d] = r = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase); if (d == "") return r; int k = d.LastIndexOf('\\'); string n = d.Substring(k + 1); var pai = Pasta(x, z, k < 0 ? "" : d.Substring(0, k)); if (!pai.ContainsKey(n)) pai[n] = new Item { Nome = n, Mostra = n, Cam = z + "\\" + d, Pasta = true, Especial = true, NoZip = d.Replace('\\', '/') + "/" }; return r;
    }
    static Indice Ler(string z) {
      var fi = new FileInfo(z); string ch = z.ToLowerInvariant() + "|" + fi.Length + "|" + fi.LastWriteTimeUtc.Ticks; lock (cache) foreach (var c in cache) if (c.Chave == ch) return c;
      var x = new Indice { Chave = ch }; Pasta(x, z, ""); using (var a = Abrir(z)) foreach (var e in a.Entries) {
        var p = new List<string>(); foreach (var s in e.FullName.Split('/', '\\')) if (s != "" && s != "." && s != "..") p.Add(s); if (p.Count == 0) continue; bool pasta = e.FullName.EndsWith("/") || e.FullName.EndsWith("\\"); string todo = string.Join("\\", p.ToArray()); DateTime q; try { q = e.LastWriteTime.DateTime; } catch { q = new DateTime(); }
        if (pasta) { Pasta(x, z, todo); int k = todo.LastIndexOf('\\'); x.Pastas[k < 0 ? "" : todo.Substring(0, k)][p[p.Count - 1]].Data = q; continue; } string n = p[p.Count - 1]; Pasta(x, z, todo.Length == n.Length ? "" : todo.Substring(0, todo.Length - n.Length - 1))[n] = new Item { Nome = n, Mostra = n, Cam = z + "\\" + todo, Ext = Extensao(n), Tam = e.Length, Data = q, Especial = true, NoZip = e.FullName };
      }
      lock (cache) { cache.Add(x); if (cache.Count > 4) cache.RemoveAt(0); } return x;
    }
    static string Extensao(string n) { int i = n.LastIndexOf('.'); return i < 0 || i == n.Length - 1 ? "" : n.Substring(i); }
    static Item Copia(Item i, bool ex) { return new Item { Nome = i.Nome, Mostra = !ex && !i.Pasta && i.Ext != "" && i.Ext.Length < i.Nome.Length ? i.Nome.Substring(0, i.Nome.Length - i.Ext.Length) : i.Nome, Cam = i.Cam, Pasta = i.Pasta, Ext = i.Ext, Tam = i.Tam, Data = i.Data, Especial = true, NoZip = i.NoZip }; }
    public static List<Item> Itens(string c, bool ex) { string z, d; Partir(c, out z, out d); Dictionary<string, Item> p; if (!Ler(z).Pastas.TryGetValue(d, out p)) throw new Falha("O Windows não abriu este local."); var l = new List<Item>(p.Count); foreach (var i in p.Values) l.Add(Copia(i, ex)); return l; }
    public static List<Item> Buscar(string c, Predicate<string> passa, bool ex) { string z, d; Partir(c, out z, out d); var l = new List<Item>(); foreach (var p in Ler(z).Pastas) if (d == "" || p.Key.Equals(d, StringComparison.OrdinalIgnoreCase) || p.Key.StartsWith(d + "\\", StringComparison.OrdinalIgnoreCase)) foreach (var i in p.Value.Values) if (passa(i.Nome) && l.Count < 5000) l.Add(Copia(i, ex)); return l; }

    // ---------- tirar do zip ----------
    static string Raiz { get { return Path.Combine(Path.GetTempPath(), "KShell"); } }
    public static void Limpar() { try { if (!Directory.Exists(Raiz)) return; foreach (var d in Directory.GetDirectories(Raiz)) try { if (Directory.GetLastWriteTimeUtc(d) > DateTime.UtcNow.AddDays(-1)) continue; foreach (var f in Directory.GetFiles(d, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal); Directory.Delete(d, true); } catch { } } catch { } }
    // Tira só os itens pedidos para uma pasta temporária e devolve os caminhos.
    public static List<string> Tirar(List<Item> l, bool leitura) {
      string z, d0; Partir(l[0].Cam, out z, out d0); string dir = Path.Combine(Raiz, Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); var r = new List<string>(); var zona = Zona(z);
      try {
        using (var a = Abrir(z)) foreach (var i in l) {
          string alvo = Path.Combine(dir, Limpo(i.Nome)); r.Add(alvo); if (!i.Pasta) { var e = a.GetEntry(i.NoZip); if (e == null) throw new Falha("O arquivo ou o atalho não foi encontrado."); Um(e, alvo, zona); if (leitura) File.SetAttributes(alvo, FileAttributes.ReadOnly); continue; }
          Directory.CreateDirectory(alvo); string raiz = Path.GetFullPath(alvo) + "\\"; foreach (var e in a.Entries) { string n = e.FullName.Replace('\\', '/'); if (!n.StartsWith(i.NoZip, StringComparison.OrdinalIgnoreCase) || n.Length == i.NoZip.Length) continue; string t = Path.GetFullPath(Path.Combine(alvo, n.Substring(i.NoZip.Length).Replace('/', '\\'))); if (!(t + "\\").StartsWith(raiz, StringComparison.OrdinalIgnoreCase)) throw new Falha("Este arquivo compactado tem caminhos inseguros e não foi extraído por completo."); if (n.EndsWith("/")) Directory.CreateDirectory(t); else { Directory.CreateDirectory(Path.GetDirectoryName(t)); Um(e, t, zona); } }
        }
      } catch (Exception e) { try { Directory.Delete(dir, true); } catch { } if (e is InvalidDataException || e is NotSupportedException) throw new Falha("Não foi possível abrir este arquivo. Ele pode ter senha ou estar com defeito."); throw; } return r;
    }
    static string Limpo(string n) { foreach (var c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_'); return n; }
    static void Um(ZipArchiveEntry e, string t, byte[] zona) { long n; using (var a = e.Open()) using (var b = File.Create(t)) { a.CopyTo(b); n = b.Length; } if (n != e.Length) throw new InvalidDataException(); try { File.SetLastWriteTime(t, e.LastWriteTime.DateTime); } catch { } Marcar(t, zona); }
    // Arquivo baixado da internet continua marcado depois de sair do zip, para o Windows avisar antes de executar.
    public static byte[] Zona(string c) { try { using (var h = CreateFileW(c + ":Zone.Identifier", 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero)) { if (h.IsInvalid) return null; using (var f = new FileStream(h, FileAccess.Read)) { var b = new byte[4096]; int n = f.Read(b, 0, b.Length); Array.Resize(ref b, n); return n == 0 ? null : b; } } } catch { return null; } }
    public static void Marcar(string c, byte[] zona) { if (zona == null) return; try { using (var h = CreateFileW(c + ":Zone.Identifier", 0x40000000, 0, IntPtr.Zero, 2, 0, IntPtr.Zero)) if (!h.IsInvalid) using (var f = new FileStream(h, FileAccess.Write)) f.Write(zona, 0, zona.Length); } catch { } }
  }

  partial class Janela {
    void AbrirDoZip(Item i) { Ui.Recado("Carregando..."); Ui.Fundo(() => Zips.Tirar(new List<Item> { i }, true)[0], x => { F<System.Windows.Controls.Border>("Recado").Visibility = System.Windows.Visibility.Collapsed; Sh.Abrir(x, null, null, Path.GetDirectoryName(x)); }); }
    // Copiar de dentro do zip: tira os itens para a pasta temporária e põe esses na área de transferência.
    void CopiarSel() { var l = Sel(); if (l.Count == 0) return; if (l[0].NoZip == null) { Acoes.Copiar(l, false); Estado(); return; } Ui.Recado("Extraindo..."); Ui.Fundo(() => Zips.Tirar(l, false), x => { Acoes.Copiar(x.ConvertAll(c => new Item { Cam = c }), false); Ui.Recado("Copiado. Agora cole na pasta que quiser."); Estado(); }); }
  }
}
