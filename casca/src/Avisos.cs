using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Config {
  class AvisoItem { public string App, Tit = "", Txt = "", Img, Lancar, TipoAt; public DateTime Quando; }

  // Lê, sem alterar, o histórico de notificações que o Windows guarda para o usuário.
  static class LerAvisos {
    const string D = "winsqlite3.dll";
    [DllImport(D, EntryPoint = "sqlite3_open_v2")] static extern int Open(byte[] n, out IntPtr d, int f, IntPtr v);
    [DllImport(D, EntryPoint = "sqlite3_close")] static extern int Close(IntPtr d);
    [DllImport(D, EntryPoint = "sqlite3_prepare_v2")] static extern int Prep(IntPtr d, byte[] s, int n, out IntPtr t, IntPtr z);
    [DllImport(D, EntryPoint = "sqlite3_step")] static extern int Step(IntPtr t);
    [DllImport(D, EntryPoint = "sqlite3_finalize")] static extern int Fim(IntPtr t);
    [DllImport(D, EntryPoint = "sqlite3_busy_timeout")] static extern int Espera(IntPtr d, int ms);
    [DllImport(D, EntryPoint = "sqlite3_column_blob")] static extern IntPtr Blob(IntPtr t, int c);
    [DllImport(D, EntryPoint = "sqlite3_column_bytes")] static extern int Tam(IntPtr t, int c);
    [DllImport(D, EntryPoint = "sqlite3_column_int64")] static extern long Int(IntPtr t, int c);
    static string S(IntPtr t, int c) { int n = Tam(t, c); if (n <= 0) return ""; var b = new byte[n]; Marshal.Copy(Blob(t, c), b, 0, n); return System.Text.Encoding.UTF8.GetString(b); }
    public static List<AvisoItem> Ler(DateTime desde) {
      var l = new List<AvisoItem>(); string f = Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\Microsoft\Windows\Notifications\wpndatabase.db"); if (!File.Exists(f)) return l; IntPtr d; if (Open(System.Text.Encoding.UTF8.GetBytes(f + "\0"), out d, 1, IntPtr.Zero) != 0) { Close(d); return l; }
      try { Espera(d, 800); IntPtr t; if (Prep(d, System.Text.Encoding.UTF8.GetBytes("SELECT h.PrimaryId, n.Payload, n.ArrivalTime FROM Notification n JOIN NotificationHandler h ON n.HandlerId = h.RecordId WHERE n.Type = 'toast' ORDER BY n.ArrivalTime DESC LIMIT 60\0"), -1, out t, IntPtr.Zero) != 0) return l; while (Step(t) == 100) { try { var q = DateTime.FromFileTime(Int(t, 2)); if (q <= desde) continue; var a = Item(S(t, 1)); if (a == null) continue; a.App = S(t, 0); a.Quando = q; l.Add(a); } catch { } } Fim(t); } finally { Close(d); } return l;
    }
    public static AvisoItem Item(string xml) {
      var x = new System.Xml.XmlDocument { XmlResolver = null }; x.LoadXml(xml.TrimStart('\uFEFF')); var r = x.DocumentElement; if (r == null || r.Name != "toast") return null; var a = new AvisoItem { Lancar = r.GetAttribute("launch"), TipoAt = r.GetAttribute("activationType") }; int n = 0; var b = x.GetElementsByTagName("binding"); if (b.Count == 0) return null; foreach (System.Xml.XmlElement t in ((System.Xml.XmlElement)b[0]).GetElementsByTagName("text")) { if (t.GetAttribute("placement") == "attribution") continue; var s = t.InnerText.Trim(); if (s.StartsWith("ms-resource:")) s = ""; if (n++ == 0) a.Tit = s; else a.Txt += (a.Txt == "" ? "" : "\n") + s; } foreach (System.Xml.XmlElement i in x.GetElementsByTagName("image")) { var s = i.GetAttribute("src"); if (s.StartsWith("file:///")) s = new Uri(s).LocalPath; if (s.Length > 3 && s[1] == ':' && File.Exists(s)) { a.Img = s; break; } } return a.Tit == "" && a.Txt == "" ? null : a;
    }
  }

  class Avisos : Painel {
    public static Avisos Eu; DateTime mes; bool aberto = true; int vez;
    public Avisos() : base(336, 700) { Eu = this; Title = "Notificações"; }
    protected override void Colocar() { Height = Math.Max(420, Math.Min(810, Telas.A - Barra.Alt - 24)); Left = Tx.Direita ? 12 : TelaL - Width - 12; Top = Base - Height; } protected override void Preparar() { mes = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1); Montar(); } protected override void Fechou() { vez++; }
    static DateTime Corte { get { DateTime d; var l = Dados.Op("avisos", ""); return DateTime.TryParse(l, CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : DateTime.Now.AddDays(-3); } }
    void Montar() {
      int v = ++vez; Corpo.Children.Clear(); Corpo.RowDefinitions.Clear(); Corpo.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); Corpo.RowDefinitions.Add(new RowDefinition()); Corpo.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); var c = new DockPanel { Margin = new Thickness(16, 12, 12, 8) }; c.Children.Add(Fab.Doca(Ui.Botao("Limpar tudo", () => { Dados.Por("avisos", DateTime.Now.ToString("o")); Montar(); }), Dock.Right)); c.Children.Add(Ui.Texto("Notificações", 14, "Tinta", true)); Corpo.Children.Add(c); var s = new StackPanel { Margin = new Thickness(6, 0, 6, 8) }; Corpo.Children.Add(Fab.Lin(new ScrollViewer { Content = s, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }, 1)); Corpo.Children.Add(Fab.Lin(Calendario(), 2));
      Ui.Fundo(() => { var l = LerAvisos.Ler(Corte); var g = new List<KeyValuePair<string[], List<AvisoItem>>>(); foreach (var a in l) { var k = g.Find(x => x.Key[0] == a.App); if (k.Value == null) { string n = Sh.Nome("shell:AppsFolder\\" + a.App); if (string.IsNullOrEmpty(n)) { n = Win.Traduzir(Reg.Texto(@"HKCR\AppUserModelId\" + a.App, "DisplayName")); if (string.IsNullOrEmpty(n)) n = a.App.StartsWith("Windows.") ? "Windows" : a.App.Split('!', '_')[0]; } k = new KeyValuePair<string[], List<AvisoItem>>(new[] { a.App, n }, new List<AvisoItem>()); g.Add(k); } k.Value.Add(a); } return g; }, g => {
        if (v != vez) return; if (g.Count == 0) { var t = Ui.Texto("Nenhuma notificação nova", 14, "Tinta2"); t.TextAlignment = TextAlignment.Center; s.Children.Add(Fab.Em(t, 0, 60)); return; }
        foreach (var k in g) { var h = new DockPanel { Margin = new Thickness(10, 8, 6, 8) }; h.Children.Add(Fab.ImgDe("shell:AppsFolder\\" + k.Key[0], 16)); h.Children.Add(Fab.Em(Fab.Linha(k.Key[1], 12), 8)); s.Children.Add(h); int n = 0; var resto = new StackPanel { Visibility = Visibility.Collapsed }; foreach (var a in k.Value) (n++ == 0 ? s : resto).Children.Add(Cartao(a)); if (n > 1) { Button b = null; b = Ui.Botao("+" + (n - 1) + (n == 2 ? " notificação" : " notificações"), () => { resto.Visibility = Visibility.Visible; b.Visibility = Visibility.Collapsed; }); b.HorizontalAlignment = HorizontalAlignment.Left; s.Children.Add(Fab.Em(b, 10, 2, 0, 6)); s.Children.Add(resto); } } }, m => { if (v == vez) s.Children.Add(Fab.Em(Ui.Texto("Não foi possível ler as notificações.", 14, "Tinta2"), 12, 20, 12)); });
    }
    FrameworkElement Cartao(AvisoItem a) {
      var d = new StackPanel { Margin = new Thickness(12, 10, 12, 12) }; d.Children.Add(Fab.Linha(a.Quando.Date == DateTime.Today ? a.Quando.ToString("t") : a.Quando.ToString("g"), 11, "Tinta2")); var g = new DockPanel { Margin = new Thickness(0, 8, 0, 0) }; if (a.Img != null) try { var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = 96; i.UriSource = new Uri(a.Img); i.EndInit(); var m = Fab.Img(i, 48); m.VerticalAlignment = VerticalAlignment.Top; g.Children.Add(Fab.Em(m, 0, 0, 14)); } catch { } var t = new StackPanel(); if (a.Tit != "") t.Children.Add(Ui.Texto(a.Tit, 14, "Tinta", true)); if (a.Txt != "") { var x = Ui.Texto(a.Txt, 14, "Tinta2"); x.MaxHeight = 80; x.TextTrimming = TextTrimming.CharacterEllipsis; t.Children.Add(x); } g.Children.Add(t); d.Children.Add(g);
      var b = new Button { Style = Ui.E("Linha"), Content = d, Margin = new Thickness(0, 0, 0, 4) }; b.Click += (o, e) => { Fechar(); Ui.Tentar(() => { if (a.TipoAt == "protocol" && (a.Lancar.StartsWith("https://") || a.Lancar.StartsWith("ms-settings:"))) Sh.Abrir(a.Lancar); else Sh.Abrir("shell:AppsFolder\\" + a.App); }); }; return b;
    }
    FrameworkElement Calendario() {
      var pt = Tx.Cultura; var s = new StackPanel(); var c = new DockPanel { Margin = new Thickness(16, 8, 12, 8) }; c.Children.Add(Fab.Doca(Fab.Leve(Ui.Icone(aberto ? "E70D" : "E70E", 11), () => { aberto = !aberto; Montar(); }, 30, 30, "Mostrar ou ocultar o calendário"), Dock.Right)); c.Children.Add(Ui.Texto(Tx.DiaLongo(DateTime.Now))); s.Children.Add(c);
      if (aberto) { var cx = new StackPanel { Margin = new Thickness(12, 4, 12, 12) }; s.Children.Add(cx); Action pinta = null; pinta = () => { cx.Children.Clear(); var h = new DockPanel { Margin = new Thickness(6, 0, 0, 6) }; h.Children.Add(Fab.Doca(Fab.Leve(Ui.Icone("E70D", 11), () => { mes = mes.AddMonths(1); pinta(); }, 32, 32, "Próximo mês"), Dock.Right)); h.Children.Add(Fab.Doca(Fab.Leve(Ui.Icone("E70E", 11), () => { mes = mes.AddMonths(-1); pinta(); }, 32, 32, "Mês anterior"), Dock.Right)); var tm = Fab.Leve(Ui.Texto(Tx.MesAno(mes), 14, "Tinta", true), () => { mes = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1); pinta(); }, double.NaN, 32); tm.HorizontalAlignment = HorizontalAlignment.Left; h.Children.Add(tm); cx.Children.Add(h); var g = new UniformGrid { Columns = 7 }; int ini = (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek; for (int i = 0; i < 7; i++) { var t = Ui.Texto(pt.DateTimeFormat.ShortestDayNames[(i + ini) % 7], 12, "Tinta", true); t.TextAlignment = TextAlignment.Center; t.Height = 26; g.Children.Add(t); } var d = mes.AddDays(-(((int)mes.DayOfWeek - ini + 7) % 7)); for (int i = 0; i < 42; i++, d = d.AddDays(1)) { bool hj = d == DateTime.Today; var t = Ui.Texto(d.Day.ToString(), 12, hj ? "SobreAzul" : d.Month == mes.Month ? "Tinta" : "Tinta2", hj); t.HorizontalAlignment = HorizontalAlignment.Center; var b = new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(18), Child = t }; if (hj) b.SetResourceReference(Border.BackgroundProperty, "Azul"); g.Children.Add(b); } cx.Children.Add(g); }; pinta(); }
      var r = new Border { Child = s, BorderThickness = new Thickness(0, 1, 0, 0) }; r.SetResourceReference(Border.BackgroundProperty, "Rodape"); r.SetResourceReference(Border.BorderBrushProperty, "BordaControle"); return r;
    }
  }
}
