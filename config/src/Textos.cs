using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;

namespace Config {
  // Textos em 14 idiomas. A chave é o próprio texto em português; o que faltar aparece em inglês e, por último, em português.
  static class Tx {
    public static readonly string[][] Idiomas = {
      new[] { "en", "English", "en-US" }, new[] { "pt", "Português", "pt-BR" }, new[] { "es", "Español", "es-ES" }, new[] { "fr", "Français", "fr-FR" }, new[] { "it", "Italiano", "it-IT" }, new[] { "de", "Deutsch", "de-DE" }, new[] { "ru", "Русский", "ru-RU" },
      new[] { "zh", "简体中文", "zh-CN" }, new[] { "hi", "हिन्दी", "hi-IN" }, new[] { "ar", "العربية", "ar-EG" }, new[] { "bn", "বাংলা", "bn-BD" }, new[] { "id", "Bahasa Indonesia", "id-ID" }, new[] { "ja", "日本語", "ja-JP" }, new[] { "ko", "한국어", "ko-KR" } };
    static List<string> chaves; static Dictionary<string, string> d; public static string Id = "pt"; public static CultureInfo Cultura = CultureInfo.CurrentCulture;
    static bool pronto; static readonly object trava = new object();
    static string[] Ler(string n) { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("textos.gz")) using (var z = new GZipStream(s, CompressionMode.Decompress)) using (var r = new StreamReader(z, Encoding.UTF8)) { var p = r.ReadToEnd().Split('\f'); foreach (var x in p) if (x.StartsWith(n + "\n")) return x.Substring(n.Length + 1).Split('\n'); return new string[0]; } }
    // Sem escolha feita, segue o idioma do Windows.
    public static string DoWindows { get { var w = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName; return Array.Exists(Idiomas, x => x[0] == w) ? w : "en"; } }
    public static void Usar(string id) {
      lock (trava) {
        if (!Array.Exists(Idiomas, x => x[0] == id)) id = DoWindows; pronto = true; Id = id; var nd = new Dictionary<string, string>();
        if (chaves == null) chaves = new List<string>(Ler("pt")); if (id != "pt") foreach (var l in new[] { Ler("en"), id == "en" ? new string[0] : Ler(id) }) for (int i = 0; i < l.Length && i < chaves.Count; i++) if (l[i] != "") nd[chaves[i].Replace("\\n", "\n")] = l[i].Replace("\\n", "\n");
        d = nd; if (CultureInfo.CurrentCulture.TwoLetterISOLanguageName == id) Cultura = CultureInfo.CurrentCulture; else { Cultura = new CultureInfo(Array.Find(Idiomas, x => x[0] == id)[2]); }
      }
    }
    public static bool Direita { get { return Id == "ar"; } }
    // Guarda os espaços das pontas, que servem para juntar com nomes e números.
    public static string G(string t) {
      if (!pronto) Usar(Casca.Op("idioma", "")); if (Id == "pt" || string.IsNullOrEmpty(t)) return t; int a = 0, b = t.Length; while (a < b && char.IsWhiteSpace(t[a])) a++; while (b > a && char.IsWhiteSpace(t[b - 1])) b--; string r; return d.TryGetValue(t.Substring(a, b - a), out r) ? t.Substring(0, a) + r + t.Substring(b) : t;
    }
    // "Texto|valor|ícone": só a primeira parte é texto.
    public static string P(string t) { int i = t.IndexOf('|'); return i < 0 ? G(t) : G(t.Substring(0, i)) + t.Substring(i); }
    public static IEnumerable<string> Todas(string t) { if (chaves == null) G(t); yield return t; int k = chaves.IndexOf(t); if (k >= 0) foreach (var x in Idiomas) { var l = Ler(x[0]); if (k < l.Length && l[k] != "") yield return l[k]; } }
    public static string Xaml(string x) { G(" "); x = Regex.Replace(x, "( (?:Text|Content|Title|ToolTip|AutomationProperties\\.Name)=\")([^\"{&]*[A-Za-zÀ-ú]{2}[^\"{&]*)\"", m => m.Groups[1].Value + System.Security.SecurityElement.Escape(G(m.Groups[2].Value)) + "\""); return Direita ? new Regex("(<Style (?:x:Key=\"\\w+\" )?TargetType=\"(?:ToolTip|ContextMenu)\"[^>]*>)").Replace(new Regex("<Window ").Replace(x, "<Window FlowDirection=\"RightToLeft\" ", 1), "$1<Setter Property=\"FlowDirection\" Value=\"RightToLeft\"/>") : x; }
    public static string Fonte { get { var asia = Id == "ja" ? "Yu Gothic UI, Microsoft YaHei UI, Malgun Gothic" : Id == "ko" ? "Malgun Gothic, Microsoft YaHei UI, Yu Gothic UI" : "Microsoft YaHei UI, Yu Gothic UI, Malgun Gothic"; return "Segoe UI Variable Text, Segoe UI, Nirmala UI, " + asia
#if TESTE
      + ", Noto Sans Arabic, Noto Sans Devanagari, Noto Sans Bengali, Noto Sans CJK JP"
#endif
      ; } }
    // Janelas feitas no código usam isto; as de XAML, os menus e as dicas viram em Xaml().
    public static FlowDirection Fluxo { get { G(" "); return Direita ? FlowDirection.RightToLeft : FlowDirection.LeftToRight; } }
    // Só nomes de dias e meses seguem o idioma; formatos de hora e data curta seguem os do Windows.
    public static string DiaLongo(DateTime x) { G(" "); string f = Id == "en" ? "dddd, MMMM d" : Id == "pt" || Id == "es" ? "dddd, d 'de' MMMM" : Id == "fr" || Id == "it" ? "dddd d MMMM" : Id == "de" ? "dddd, d. MMMM" : Id == "zh" || Id == "ja" ? "M'月'd'日' dddd" : Id == "ko" ? "M'월' d'일' dddd" : "dddd, d MMMM"; return x.ToString(f, Cultura); }
    public static string MesAno(DateTime x) { return x.ToString(Cultura.DateTimeFormat.YearMonthPattern, Cultura); }
  }
}
