using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Config {
  static class Ui {
    public static bool Escuro, Mica; public static Window Jan;
    const string Tm = @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    static FontFamily fonteSeg, fonteCfg;

    public static object Recurso(string n) { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(n)) using (var r = new System.IO.StreamReader(s)) return XamlReader.Parse(Tx.Xaml(r.ReadToEnd()).Replace("Segoe UI Variable Text, Segoe UI", Tx.Fonte).Replace("Segoe UI Variable Display, Segoe UI", "Segoe UI Variable Display, " + Tx.Fonte)); }
    public static Style E(string n) { return (Style)Application.Current.FindResource(n); }
    static SolidColorBrush B(string h) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(h)); b.Freeze(); return b; }

    public static Color Destaque() {
      var p = Reg.Ler(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent", "AccentPalette") as byte[]; int i = Escuro ? 1 : 4;
      if (p != null && p.Length >= 32) return Color.FromRgb(p[i * 4], p[i * 4 + 1], p[i * 4 + 2]);
      return (Color)ColorConverter.ConvertFromString(Escuro ? "#4CC2FF" : "#0067C0");
    }
    public static void AplicarTema() {
      Escuro = Reg.Num(Tm, "AppsUseLightTheme", 1) == 0; var r = Application.Current.Resources;
      string[] k = { "Janela", "Tinta", "Tinta2", "Cartao", "CartaoHover", "CartaoPress", "Borda", "Controle", "ControleHover", "ControlePress", "BordaControle", "BordaForte", "ChaveFundo", "Cinza", "MenuHover", "MenuSel", "Flutuante", "BordaFlut", "Dialogo", "Pino", "Rolagem", "Risco" };
      string[] e = { "#202020", "#FFFFFF", "#C5FFFFFF", "#0DFFFFFF", "#15FFFFFF", "#08FFFFFF", "#1A000000", "#0FFFFFFF", "#15FFFFFF", "#08FFFFFF", "#18FFFFFF", "#8BFFFFFF", "#19000000", "#C5FFFFFF", "#0FFFFFFF", "#12FFFFFF", "#2C2C2C", "#33000000", "#2B2B2B", "#454545", "#8BFFFFFF", "#15FFFFFF" };
      string[] c = { "#F3F3F3", "#E4000000", "#9E000000", "#B3FFFFFF", "#80F9F9F9", "#4DF9F9F9", "#0F000000", "#B3FFFFFF", "#80F9F9F9", "#4DF9F9F9", "#1A000000", "#72000000", "#06000000", "#9E000000", "#09000000", "#0C000000", "#F9F9F9", "#1F000000", "#FFFFFF", "#FFFFFF", "#72000000", "#0F000000" };
      for (int i = 0; i < k.Length; i++) r[k[i]] = B(Escuro ? e[i] : c[i]);
      var a = Destaque(); var ab = new SolidColorBrush(a); ab.Freeze(); r["Azul"] = ab;
      r["SobreAzul"] = (0.299 * a.R + 0.587 * a.G + 0.114 * a.B) > 140 ? Brushes.Black : Brushes.White; r["TintaAzul"] = B(Escuro ? "#99EBFF" : "#003E92");
      Barra();
    }
    public static void Barra() {
      if (Jan == null) return; var h = new WindowInteropHelper(Jan).Handle; if (h == IntPtr.Zero) return; int v = Escuro ? 1 : 0;
      try {
        Win.DwmSetWindowAttribute(h, 20, ref v, 4); bool quer = Win.Build >= 22621 && Reg.Num(Tm, "EnableTransparency", 1) == 1 && !SystemParameters.HighContrast; int t = quer ? 2 : 1;
        Mica = Win.DwmSetWindowAttribute(h, 38, ref t, 4) == 0 && quer;
        if (Mica) { HwndSource.FromHwnd(h).CompositionTarget.BackgroundColor = Colors.Transparent; Jan.Background = Brushes.Transparent; } else Jan.SetResourceReference(Control.BackgroundProperty, "Janela");
      } catch { Mica = false; Jan.SetResourceReference(Control.BackgroundProperty, "Janela"); }
    }

    // "E701" usa a fonte de ícones do Windows; "S:E770/E7F4" tenta antes a fonte do app Configurações.
    public static TextBlock Icone(string g, double tam = 20, string cor = "Tinta") {
      if (fonteSeg == null) {
        fonteSeg = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        string d = Environment.ExpandEnvironmentVariables(@"%WINDIR%\SystemResources\Windows.UI.SettingsAppThreshold\SystemSettings\Assets\Fonts\");
        try { if (File.Exists(d + "SettingsIcons.ttf")) { var f = new FontFamily(new Uri("file:///" + d.Replace('\\', '/')), "./#Settings Fluent Icons"); GlyphTypeface gt; if (new Typeface(f, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal).TryGetGlyphTypeface(out gt)) fonteCfg = f; } } catch { }
      }
      var fonte = fonteSeg; string cod = g ?? "E713";
      if (cod.StartsWith("S:")) { var p = cod.Substring(2).Split('/'); if (fonteCfg != null) { cod = p[0]; fonte = fonteCfg; } else cod = p.Length > 1 ? p[1] : "E713"; }
      var t = new TextBlock { Text = ((char)Convert.ToInt32(Win.Glifo(cod), 16)).ToString(), FontFamily = fonte, FontSize = tam, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
      t.SetResourceReference(TextBlock.ForegroundProperty, cor); return t;
    }
    public static TextBlock Texto(string s, double tam = 14, string cor = "Tinta", bool forte = false) {
      var t = new TextBlock { Text = s, FontSize = tam, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }; if (forte) t.FontWeight = FontWeights.SemiBold; t.SetResourceReference(TextBlock.ForegroundProperty, cor); return t;
    }
    public static TextBlock Secao(string s) { var t = Texto(s, 14, "Tinta", true); t.Margin = new Thickness(1, 24, 0, 6); return t; }

    static DispatcherTimer relogio;
    public static void Recado(string s) {
      var b = (Border)Jan.FindName("Recado"); ((TextBlock)Jan.FindName("RecadoTexto")).Text = s; b.Visibility = Visibility.Visible; AutomationNome(b, s);
      if (relogio == null) { relogio = new DispatcherTimer(); relogio.Tick += (o, e) => { relogio.Stop(); b.Visibility = Visibility.Collapsed; }; }
      relogio.Stop(); relogio.Interval = TimeSpan.FromSeconds(Math.Max(4, s.Length / 14.0)); relogio.Start();
    }
    public static void AutomationNome(DependencyObject o, string s) { System.Windows.Automation.AutomationProperties.SetName(o, s); }
    static string Msg(Exception e) { while ((e is TargetInvocationException || e is AggregateException) && e.InnerException != null) e = e.InnerException; return e.Message; }
    public static void Tentar(Action a) { try { a(); } catch (Exception e) { Recado(Msg(e)); } }
    public static void Fundo<T>(Func<T> f, Action<T> ok, Action<string> erro = null) {
      ThreadPool.QueueUserWorkItem(_ => {
        T r = default(T); string m = null; try { r = f(); } catch (Exception e) { m = Msg(e); if (string.IsNullOrEmpty(m)) m = "Erro desconhecido."; }
        Jan.Dispatcher.BeginInvoke((Action)(() => Tentar(() => { if (m == null) ok(r); else if (erro != null) erro(m); else Recado(m); })));
      });
    }
    // Executa uma ação demorada com o controle travado e avisa se falhar.
    public static void Executar(UIElement c, Action f, Action ok = null, Action falha = null) {
      if (c != null) c.IsEnabled = false;
      Fundo(() => { f(); return 0; }, _ => { if (c != null) c.IsEnabled = true; if (ok != null) ok(); }, m => { if (c != null) c.IsEnabled = true; Recado(m); if (falha != null) falha(); });
    }

    public static Button Botao(string s, Action a, bool azul = false) { var b = new Button { Content = s, Style = E(azul ? "BotaoAzul" : "Botao") }; b.Click += (o, e) => { e.Handled = true; Tentar(a); }; return b; }
    public static Button Botao(string s, Action<Button> a, bool azul = false) { Button b = null; b = Botao(s, () => a(b), azul); return b; }
    public static Button Elo(string s, Action a) { var b = new Button { Content = new TextBlock { Text = s, TextWrapping = TextWrapping.Wrap }, Style = E("Elo") }; b.Click += (o, e) => Tentar(a); return b; }

    public static FrameworkElement Chave(bool v, Action<bool> a, bool demorado = false) {
      var p = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; var r = Texto(v ? "Ativado" : "Desativado"); r.Margin = new Thickness(0, 0, 12, 0);
      var t = new ToggleButton { Style = E("Chave"), IsChecked = v }; p.Children.Add(r); p.Children.Add(t); Action pinta = () => r.Text = t.IsChecked == true ? "Ativado" : "Desativado"; p.Tag = t;
      t.Click += (o, e) => {
        e.Handled = true; bool n = t.IsChecked == true; pinta(); Action desfaz = () => { t.IsChecked = !n; pinta(); };
        if (demorado) Executar(t, () => a(n), null, desfaz); else try { a(n); } catch (Exception x) { desfaz(); Recado(Msg(x)); }
      };
      return p;
    }
    public static ComboBox Lista(IEnumerable<string> it, int sel, Action<int> a) {
      var c = new ComboBox(); foreach (var s in it) c.Items.Add(new ComboBoxItem { Content = s }); c.SelectedIndex = sel; int ant = sel; bool volta = false;
      c.SelectionChanged += (o, e) => { e.Handled = true; if (volta || c.SelectedIndex < 0) return; try { a(c.SelectedIndex); ant = c.SelectedIndex; } catch (Exception x) { volta = true; c.SelectedIndex = ant; volta = false; Recado(Msg(x)); } };
      return c;
    }
    public static StackPanel Deslizante(int min, int max, int v, Action<int> a, string sufixo = "", int atraso = 60, int passo = 1) {
      var p = new StackPanel { Orientation = Orientation.Horizontal }; var n = Texto(v + sufixo); n.Width = 52; n.TextAlignment = TextAlignment.Right; n.Margin = new Thickness(0, 0, 10, 0);
      var s = new Slider { Minimum = min, Maximum = max, Value = v, TickFrequency = passo, IsSnapToTickEnabled = true, SmallChange = passo, LargeChange = Math.Max(passo, (max - min) / 10) }; p.Children.Add(n); p.Children.Add(s); p.Tag = s;
      var d = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(atraso) }; d.Tick += (o, e) => { d.Stop(); int x = (int)s.Value; Tentar(() => a(x)); }; s.ValueChanged += (o, e) => { n.Text = (int)s.Value + sufixo; d.Stop(); d.Start(); }; return p;
    }
    public static TextBox Campo(string v, double larg = 240) { return new TextBox { Style = E("Campo"), Text = v, Width = larg, VerticalAlignment = VerticalAlignment.Center }; }
    public static StackPanel Lado(params UIElement[] e) { var p = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; foreach (FrameworkElement x in e) { if (p.Children.Count > 0) x.Margin = new Thickness(8, 0, 0, 0); p.Children.Add(x); } return p; }

    static Grid Miolo(FrameworkElement icone, string tit, string sub, UIElement dir, string seta, double recuo) {
      var g = new Grid { MinHeight = recuo > 0 ? 50 : 66 }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(icone != null || recuo > 0 ? 58 : 16) }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(seta != null ? 44 : 16) });
      if (icone != null) g.Children.Add(icone);
      var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 10, 16, 10) }; t.Children.Add(Texto(tit)); if (!string.IsNullOrEmpty(sub)) t.Children.Add(Texto(sub, 12, "Tinta2")); Grid.SetColumn(t, 1); g.Children.Add(t); g.Tag = t;
      if (dir != null) { Grid.SetColumn(dir, 2); g.Children.Add(dir); }
      if (seta != null) { var s = Icone(seta, 12, "Tinta2"); Grid.SetColumn(s, 3); g.Children.Add(s); } return g;
    }
    static CornerRadius R(double c, double b) { return new CornerRadius(c, c, b, b); }
    public static FrameworkElement Cartao(string ic, string tit, string sub, UIElement dir, Action clique = null, string seta = "E76C") {
      var g = Miolo(ic == null ? null : Icone(ic), tit, sub, dir, clique != null ? seta : null, 0);
      if (clique == null) { var b = new Border { Child = g, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 4) }; b.SetResourceReference(Border.BackgroundProperty, "Cartao"); b.SetResourceReference(Border.BorderBrushProperty, "Borda"); return b; }
      var k = new Button { Style = E("Linha"), Content = g, Margin = new Thickness(0, 0, 0, 4), Tag = new CornerRadius(4) }; AutomationNome(k, tit); k.Click += (o, e) => { if (e.OriginalSource == k) Tentar(clique); }; return k;
    }
    public static FrameworkElement Bloco(UIElement c, double pad = 16) { var b = new Border { Child = c, Padding = new Thickness(pad), CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 4) }; b.SetResourceReference(Border.BackgroundProperty, "Cartao"); b.SetResourceReference(Border.BorderBrushProperty, "Borda"); return b; }
    public static FrameworkElement Sub(string tit, string sub, UIElement dir, Action clique = null, string ic = null) {
      var g = Miolo(ic == null ? null : Icone(ic), tit, sub, dir, clique != null ? "E76C" : null, 1); if (clique == null) { var b = new Border { Child = g, BorderThickness = new Thickness(0, 1, 0, 0) }; b.SetResourceReference(Border.BorderBrushProperty, "Borda"); return b; }
      var k = new Button { Style = E("Linha"), Content = g, BorderThickness = new Thickness(0, 1, 0, 0), Background = Brushes.Transparent, Tag = new CornerRadius(0) }; AutomationNome(k, tit); k.Click += (o, e) => { if (e.OriginalSource == k) Tentar(clique); }; return k;
    }
    // Cartão que abre para baixo; o conteúdo só é montado na primeira abertura.
    public static FrameworkElement Expansor(string ic, string tit, string sub, UIElement dir, Action<StackPanel> montar, bool aberto = false) {
      var fora = new StackPanel(); var corpo = new StackPanel { Visibility = Visibility.Collapsed }; var g = Miolo(ic == null ? null : Icone(ic), tit, sub, dir, "E70D", 0); var seta = (TextBlock)g.Children[g.Children.Count - 1];
      var k = new Button { Style = E("Linha"), Content = g, BorderThickness = new Thickness(0), Background = Brushes.Transparent, Tag = new CornerRadius(4) }; AutomationNome(k, tit); bool feito = false;
      Action alterna = () => { bool a = corpo.Visibility != Visibility.Visible; if (a && !feito) { feito = true; montar(corpo); } corpo.Visibility = a ? Visibility.Visible : Visibility.Collapsed; seta.Text = a ? "\uE70E" : "\uE70D"; k.Tag = a ? new CornerRadius(4, 4, 0, 0) : new CornerRadius(4); };
      k.Click += (o, e) => { if (e.OriginalSource == k) Tentar(alterna); }; fora.Children.Add(k); fora.Children.Add(corpo);
      var b = new Border { Child = fora, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 4) }; b.SetResourceReference(Border.BackgroundProperty, "Cartao"); b.SetResourceReference(Border.BorderBrushProperty, "Borda"); b.Tag = g.Tag; if (aberto) alterna(); return b;
    }
    public static FrameworkElement Aviso(string txt, string botao = null, Action a = null, string ic = "E946") {
      var d = new DockPanel(); var i = Icone(ic, 16, "Azul"); i.Margin = new Thickness(0, 0, 14, 0); d.Children.Add(i); if (botao != null) { var b = Botao(botao, a); b.Margin = new Thickness(12, 0, 0, 0); DockPanel.SetDock(b, Dock.Right); d.Children.Add(b); } d.Children.Add(Texto(txt)); return Bloco(d, 14);
    }
    public static FrameworkElement Girando(string txt) {
      var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 10, 0, 10) }; var a = new System.Windows.Shapes.Path { Width = 18, Height = 18, StrokeThickness = 2.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Data = Geometry.Parse("M9,1.5 A7.5,7.5 0 0 1 16.5,9"), RenderTransformOrigin = new Point(.5, .5) }; a.SetResourceReference(Shape.StrokeProperty, "Azul");
      var r = new RotateTransform(); a.RenderTransform = r; r.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1)) { RepeatBehavior = RepeatBehavior.Forever }); p.Children.Add(a); var t = Texto(txt, 14, "Tinta2"); t.Margin = new Thickness(12, 0, 0, 0); p.Children.Add(t); return p;
    }
    public static FrameworkElement Medidor(double f) { var g = new Grid { Height = 4, Margin = new Thickness(0, 8, 0, 0) }; f = Math.Max(0.004, Math.Min(1, f)); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(f, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - f, GridUnitType.Star) }); var a = new Border { CornerRadius = new CornerRadius(2) }; a.SetResourceReference(Border.BackgroundProperty, "BordaControle"); Grid.SetColumnSpan(a, 2); var b = new Border { CornerRadius = new CornerRadius(2) }; b.SetResourceReference(Border.BackgroundProperty, "Azul"); g.Children.Add(a); g.Children.Add(b); return g; }

    static Action sim, nao; static bool veuPronto; static IInputElement antes;
    public static bool DialogoAberto { get { return ((UIElement)Jan.FindName("Veu")).Visibility == Visibility.Visible; } }
    public static void Fechar(bool ok) { ((UIElement)Jan.FindName("Veu")).Visibility = Visibility.Collapsed; var a = ok ? sim : nao; sim = nao = null; if (antes != null) antes.Focus(); if (a != null) Tentar(a); }
    public static void Dialogo(string tit, object corpo, string bSim, Action aSim, string bNao = null, Action aNao = null) { bNao = bNao ?? "Cancelar";
      var s = (Button)Jan.FindName("VeuSim"); var n = (Button)Jan.FindName("VeuNao"); if (!veuPronto) { veuPronto = true; s.Click += (o, e) => Fechar(true); n.Click += (o, e) => Fechar(false); }
      antes = System.Windows.Input.Keyboard.FocusedElement; ((TextBlock)Jan.FindName("VeuTitulo")).Text = tit; ((ContentControl)Jan.FindName("VeuCorpo")).Content = corpo is string ? Texto((string)corpo) : corpo; s.Content = bSim; s.Visibility = bSim == null ? Visibility.Collapsed : Visibility.Visible; s.IsDefault = true; n.Content = bNao; n.IsCancel = true; sim = aSim; nao = aNao; ((UIElement)Jan.FindName("Veu")).Visibility = Visibility.Visible;
      Jan.Dispatcher.BeginInvoke((Action)(() => { var f = corpo as FrameworkElement; if (f == null || !f.MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.First))) n.Focus(); }), DispatcherPriority.Input);
    }
  }

  // Uma visita a uma página. "Viva" fica falsa quando a pessoa sai dela.
  class Pg {
    public StackPanel C; public bool Viva = true; public Action AoSair;
    public T Add<T>(T e) where T : UIElement { C.Children.Add(e); return e; }
    public void Secao(string s) { Add(Ui.Secao(s)); }
    public void Nota(string s) { var t = Ui.Texto(s, 12, "Tinta2"); t.Margin = new Thickness(1, 4, 0, 10); Add(t); }
    public FrameworkElement Item(string ic, string t, string s, UIElement d = null, Action a = null) { return Add(Ui.Cartao(ic, t, s, d, a)); }
    public void Chave(string ic, string t, string s, bool v, Action<bool> a, bool dem = false) { Add(Ui.Cartao(ic, t, s, Ui.Chave(v, a, dem))); }
    public void RegT(string ic, string t, string s, string chave, string nome, int padrao, int on = 1, int off = 0, Action depois = null) { Chave(ic, t, s, Reg.Num(chave, nome, padrao) == on, v => { Reg.Gravar(chave, nome, v ? on : off); if (depois != null) depois(); }); }
    public void RegL(string ic, string t, string s, string chave, string nome, int padrao, string[] op, int[] val, Action depois = null) { int a = Array.IndexOf(val, Reg.Num(chave, nome, padrao)); Add(Ui.Cartao(ic, t, s, Ui.Lista(op, a, i => { Reg.Gravar(chave, nome, val[i]); if (depois != null) depois(); }))); }
    public void Ir(string id) { if (!Mapa.Tem(id)) return; var p = Mapa.Por(id); Add(Ui.Cartao(p.Icone, p.Titulo, p.Sub, null, () => App.Abrir(p), p.Montar == null ? "E8A7" : "E76C")); }
    public void NoWindows(string t, string uri, string s = null, string ic = "E713") { if (!Win.Onze) { if (uri == "ms-settings:display-hdr" || uri == "ms-settings:disksandvolumes") return; if (uri == "ms-settings:network-advancedsharing") { Add(Ui.Cartao(ic, t, s, null, () => Exec.Abrir("control.exe", "/name Microsoft.NetworkAndSharingCenter /page Advanced"), "E8A7")); return; } } Add(Ui.Cartao(ic, t, s, null, () => Exec.Abrir(uri), "E8A7")); }
    // Carrega dados fora da thread da janela, com indicador, e ignora a resposta se a pessoa saiu.
    public void Carregar<T>(string txt, Func<T> f, Action<StackPanel, T> ok, Action<StackPanel, string> erro = null) {
      var cx = Add(new StackPanel()); cx.Children.Add(Ui.Girando(txt)); Ui.Fundo(f, r => { if (!Viva) return; cx.Children.Clear(); ok(cx, r); }, m => { if (!Viva) return; cx.Children.Clear(); if (erro != null) erro(cx, m); else cx.Children.Add(Ui.Aviso(m, null, null, "E7BA")); });
    }
  }
}
