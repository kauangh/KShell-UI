using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Config {
  static class App {
    static Window jan; static StackPanel nav, conteudo, achados; static WrapPanel trilha; static ScrollViewer rolagem; static Button volta; static TextBox busca; static Popup pop;
    static readonly Stack<Pag> antes = new Stack<Pag>(); static readonly Dictionary<string, RadioButton> itens = new Dictionary<string, RadioButton>();
    public static Pag Atual; static Pg pg;
    static T F<T>(string n) where T : class { return jan.FindName(n) as T; }

    static Mutex marca; // campo, para o .NET não descartar
    [STAThread]
    static void Main(string[] a) {
      if (Elevar.Passar(Elevar.Config, ref a, "/pagina [a-z0-9_]+")) return;
      bool novo; marca = new Mutex(true, "ConfiguracoesKauan", out novo); if (!novo && a.Length == 0) { foreach (var q in System.Diagnostics.Process.GetProcessesByName(System.Diagnostics.Process.GetCurrentProcess().ProcessName)) if (q.MainWindowHandle != IntPtr.Zero && q.Id != System.Diagnostics.Process.GetCurrentProcess().Id) { Win.ShowWindow(q.MainWindowHandle, 9); Win.SetForegroundWindow(q.MainWindowHandle); return; } }
      var app = new Application();
      app.DispatcherUnhandledException += (o, e) => { e.Handled = true; Registrar(e.Exception); if (Ui.Jan != null) Ui.Recado("Algo deu errado: " + e.Exception.Message); };
      AppDomain.CurrentDomain.UnhandledException += (o, e) => Registrar(e.ExceptionObject as Exception);
      Ui.AplicarTema(); app.Resources.MergedDictionaries.Add((ResourceDictionary)Ui.Recurso("Tema.xaml")); app.Resources.MergedDictionaries.Add((ResourceDictionary)Ui.Recurso("Icones.xaml"));
      jan = Ui.Jan = (Window)Ui.Recurso("Janela.xaml"); nav = F<StackPanel>("Nav"); conteudo = F<StackPanel>("Conteudo"); trilha = F<WrapPanel>("Trilha"); rolagem = F<ScrollViewer>("Rolagem"); volta = F<Button>("Volta"); busca = F<TextBox>("Busca"); pop = F<Popup>("PopBusca"); achados = F<StackPanel>("Achados");
      using (var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("icone.png")) jan.Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
      Perfil(); MontarNav(); MontarBusca();
      F<Button>("Min").Click += (o, e) => jan.WindowState = WindowState.Minimized; F<Button>("Max").Click += (o, e) => jan.WindowState = jan.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; F<Button>("Fecha").Click += (o, e) => jan.Close();
      volta.Click += (o, e) => Voltar(); jan.StateChanged += (o, e) => { bool m = jan.WindowState == WindowState.Maximized; F<Grid>("Raiz").Margin = m ? new Thickness(SystemParameters.WindowResizeBorderThickness.Left + 4) : new Thickness(0); F<Button>("Max").Content = m ? "\uE923" : "\uE922"; };
      jan.SizeChanged += (o, e) => Ajustar(); jan.PreviewMouseDown += (o, e) => { if (e.ChangedButton == MouseButton.XButton1) Voltar(); if (pop.IsOpen && !F<Grid>("AreaBusca").IsMouseOver) pop.IsOpen = false; };
      jan.PreviewKeyDown += (o, e) => { if (e.Key == Key.System && e.SystemKey == Key.Left) Voltar(); if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) busca.Focus(); };
      jan.Deactivated += (o, e) => pop.IsOpen = false; jan.Closed += (o, e) => Sair();
      jan.SourceInitialized += (o, e) => { var h = new WindowInteropHelper(jan).Handle; try { Win.SetWindowLong(h, -16, Win.GetWindowLong(h, -16) & ~0x80000); } catch { } Ui.Barra(); HwndSource.FromHwnd(h).AddHook(Mensagem); };
      Lugar.SempreCaber(jan); string ini = a.Length > 1 && a[0] == "/pagina" ? a[1] : "inicio"; Abrir(Mapa.Por(ini)); Ajustar();
#if TESTE
      if (a.Length > 0 && a[0] == "/fotos") jan.Loaded += (o, e) => Fotos(a);
#endif
      Elevar.Frente(jan); app.Run(jan); GC.KeepAlive(marca);
    }
    static void Registrar(Exception e) { try { var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Configuracoes"); Directory.CreateDirectory(d); File.AppendAllText(Path.Combine(d, "erros.log"), DateTime.Now + " " + (Atual == null ? "" : Atual.Id) + "\r\n" + e + "\r\n\r\n"); } catch { } }
    static System.Windows.Threading.DispatcherTimer tema;
    static IntPtr Mensagem(IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok) {
      if (m == 0x1A && l != IntPtr.Zero && System.Runtime.InteropServices.Marshal.PtrToStringUni(l) == "ImmersiveColorSet") {
        if (tema == null) { tema = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; tema.Tick += (o, e) => { tema.Stop(); Ui.AplicarTema(); }; } tema.Stop(); tema.Start();
      } return IntPtr.Zero;
    }
    static void Ajustar() {
      bool p = jan.ActualWidth > 0 && jan.ActualWidth < 860; F<ColumnDefinition>("ColNav").Width = new GridLength(p ? 64 : 312); F<DockPanel>("Lateral").Margin = p ? new Thickness(8, 8, 8, 8) : new Thickness(16, 8, 16, 8); F<Button>("Perfil").Visibility = p ? Visibility.Collapsed : Visibility.Visible; F<Grid>("AreaBusca").Margin = new Thickness(p ? 60 : 190, 0, 160, 0); F<TextBlock>("NomeJanela").Visibility = p ? Visibility.Collapsed : Visibility.Visible;
    }
    static void Perfil() {
      F<TextBlock>("Usuario").Text = Conta.Nome; F<TextBlock>("Email").Text = Conta.Email.Length > 0 ? Conta.Email : "Conta local"; F<TextBlock>("Inicial").Text = Conta.Nome.Substring(0, 1).ToUpper();
      try { var f = Conta.Foto; if (f != null) { F<System.Windows.Shapes.Ellipse>("Foto").Fill = new ImageBrush(Visual.Miniatura(f, 120)) { Stretch = Stretch.UniformToFill }; } } catch { } F<Button>("Perfil").Click += (o, e) => Abrir(Mapa.Por("contas"));
    }
    static void MontarNav() {
      foreach (var p in Mapa.Todas) {
        if (p.Pai != null) continue; var s = new StackPanel { Orientation = Orientation.Horizontal }; s.Children.Add(new Image { Source = (ImageSource)Application.Current.FindResource("nav_" + p.Id), Width = 20, Height = 20 }); var t = Ui.Texto(p.Titulo); t.Margin = new Thickness(15, 0, 0, 1); s.Children.Add(t);
        var r = new RadioButton { Style = Ui.E("Menu"), Content = s, GroupName = "nav", ToolTip = null }; Ui.AutomationNome(r, p.Titulo); var q = p; r.Click += (o, e) => Abrir(q); itens[p.Id] = r; nav.Children.Add(r);
      }
    }
    public static void Reabrir(string pagina) { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location, "/pagina " + pagina) { UseShellExecute = false }); jan.Close(); }
    static void Sair() { if (pg == null) return; pg.Viva = false; if (pg.AoSair != null) try { pg.AoSair(); } catch { } pg = null; }
    public static void Abrir(Pag p) { if (p.Montar == null) { Exec.Abrir(p.Uri); return; } if (Atual != null && Atual != p) antes.Push(Atual); Mostrar(p); }
    public static void Recarregar() { double y = rolagem.VerticalOffset; Mostrar(Atual, false); jan.Dispatcher.BeginInvoke((Action)(() => rolagem.ScrollToVerticalOffset(y)), System.Windows.Threading.DispatcherPriority.Loaded); }
    static void Voltar() { if (Ui.DialogoAberto) return; if (antes.Count > 0) Mostrar(antes.Pop()); }
    static void Mostrar(Pag p, bool animar = true) {
      Sair(); Atual = p; volta.IsEnabled = antes.Count > 0; pop.IsOpen = false; conteudo.Children.Clear(); trilha.Children.Clear(); itens[p.Pai ?? p.Id].IsChecked = true;
      if (p.Pai != null) { var pai = Mapa.Por(p.Pai); var b = new Button { Content = Titulo(pai.Titulo, "Tinta2"), Style = Ui.E("Elo"), Padding = new Thickness(0) }; b.Click += (o, e) => Abrir(pai); trilha.Children.Add(b); var s = Ui.Icone("E76C", 14, "Tinta2"); s.Margin = new Thickness(14, 6, 14, 0); trilha.Children.Add(s); }
      trilha.Children.Add(Titulo(p.Titulo, "Tinta")); rolagem.ScrollToTop(); pg = new Pg { C = conteudo };
      try { p.Montar(pg); if (p.Pai != null) { var e = Ui.Elo("Abrir esta página no Windows", () => Exec.Abrir(p.Uri)); e.Margin = new Thickness(1, 20, 0, 0); conteudo.Children.Add(e); } }
      catch (Exception e) { Registrar(e); conteudo.Children.Add(Ui.Aviso("Não foi possível carregar esta página: " + e.Message, "Abrir no Windows", () => Exec.Abrir(p.Uri), "E7BA")); }
      if (animar && SystemParameters.ClientAreaAnimation) { var t = new TranslateTransform(); conteudo.RenderTransform = t; var ea = new CubicEase { EasingMode = EasingMode.EaseOut }; t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(28, 0, TimeSpan.FromMilliseconds(220)) { EasingFunction = ea }); conteudo.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160))); }
    }
    static TextBlock Titulo(string s, string cor) { var t = Ui.Texto(s, 28, cor, true); t.FontFamily = new FontFamily(Tx.Fonte.Replace("Variable Text", "Variable Display")); return t; }

    static int vez; static List<Action> acoes = new List<Action>(); static int sel;
    static void MontarBusca() {
      Catalogo.Iniciar(); busca.TextChanged += (o, e) => { F<TextBlock>("Dica").Visibility = busca.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible; Procurar(busca.Text.Trim()); }; busca.GotKeyboardFocus += (o, e) => { if (busca.Text.Trim().Length > 0 && achados.Children.Count > 0) pop.IsOpen = true; };
      busca.PreviewKeyDown += (o, e) => { if (e.Key == Key.Escape) { busca.Text = ""; pop.IsOpen = false; } else if (e.Key == Key.Down || e.Key == Key.Up) { Marcar(sel + (e.Key == Key.Down ? 1 : -1)); e.Handled = true; } else if (e.Key == Key.Enter && acoes.Count > 0) { var x = acoes[sel]; e.Handled = true; Ui.Tentar(x); } };
    }
    static void Marcar(int i) { if (acoes.Count == 0) return; sel = (i + acoes.Count) % acoes.Count; for (int k = 0; k < achados.Children.Count; k++) { var b = achados.Children[k] as Button; if (b == null) continue; if (k == sel) b.SetResourceReference(Control.BackgroundProperty, "MenuSel"); else b.Background = Brushes.Transparent; } }
    static void Procurar(string q) {
      int v = ++vez; if (q.Length < 2) { pop.IsOpen = false; return; }
      ThreadPool.QueueUserWorkItem(_ => { var r = Catalogo.Procurar(q); jan.Dispatcher.BeginInvoke((Action)(() => { if (v != vez) return; Resultados(r); })); });
    }
    static void Resultados(List<Achado> l) {
      achados.Children.Clear(); acoes.Clear();
      foreach (var x in l) {
        var a = x; Action f = () => { pop.IsOpen = false; busca.Text = ""; if (a.Pagina != null) Abrir(a.Pagina); else Catalogo.Executar(a.Alvo); };
        var g = new DockPanel { Margin = new Thickness(10, 7, 10, 8) }; var i = Ui.Icone(a.Pagina != null ? a.Pagina.Icone ?? "E713" : a.Icone, 16); i.Width = 20; i.Margin = new Thickness(0, 0, 12, 0); g.Children.Add(i); if (a.Pagina == null || a.Pagina.Montar == null) { var e = Ui.Icone("E8A7", 11, "Tinta2"); DockPanel.SetDock(e, Dock.Right); g.Children.Add(e); } var s = new StackPanel(); s.Children.Add(Ui.Texto(a.Titulo)); if (!string.IsNullOrEmpty(a.Onde)) s.Children.Add(Ui.Texto(a.Onde, 12, "Tinta2")); g.Children.Add(s);
        var b = new Button { Style = Ui.E("Linha"), Content = g, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Focusable = false }; Ui.AutomationNome(b, a.Titulo); b.Click += (o, e) => Ui.Tentar(f); achados.Children.Add(b); acoes.Add(f);
      }
      if (l.Count == 0) { var t = Ui.Texto("Nenhum resultado", 14, "Tinta2"); t.Margin = new Thickness(12, 9, 12, 10); achados.Children.Add(t); } else Marcar(0); pop.IsOpen = busca.IsKeyboardFocused || l.Count > 0;
    }
#if TESTE
    static void Ditos(DependencyObject o, System.Text.StringBuilder b) { var t = o as TextBlock; if (t != null && t.Text.Length > 1) b.AppendLine(t.Text.Replace("\n", " ")); if (o is FrameworkElement && ((FrameworkElement)o).ToolTip is string) b.AppendLine(((FrameworkElement)o).ToolTip + ""); var l = o as ComboBox; if (l != null) foreach (var i in l.Items) b.AppendLine(i is ContentControl ? ((ContentControl)i).Content + "" : i + ""); for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) Ditos(VisualTreeHelper.GetChild(o, i), b); }
    static void Foto(string arq) { var sb = new System.Text.StringBuilder(); Ditos(F<Grid>("Raiz"), sb); File.WriteAllText(arq + ".txt", sb.ToString()); var r = F<Grid>("Raiz"); var b = new RenderTargetBitmap((int)r.ActualWidth, (int)r.ActualHeight, 96, 96, PixelFormats.Pbgra32); var d = new DrawingVisual(); using (var c = d.RenderOpen()) { c.DrawRectangle((Brush)Application.Current.Resources["Janela"], null, new Rect(0, 0, r.ActualWidth, r.ActualHeight)); c.DrawRectangle(new VisualBrush(r), null, new Rect(0, 0, r.ActualWidth, r.ActualHeight)); } b.Render(d); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var s = File.Create(arq)) e.Save(s); }
    static void Abre(DependencyObject o) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); var b = c as Button; if (b != null && b.Content is Grid && ((Grid)b.Content).Children.Count > 0) { var t = ((Grid)b.Content).Children[((Grid)b.Content).Children.Count - 1] as TextBlock; if (t != null && t.Text == "\uE70D") b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, b)); } Abre(c); } }
    static void Fotos(string[] a) {
      var fila = new Queue<Pag>(); foreach (var p in Mapa.Todas) if (p.Montar != null && (a.Length < 2 || a[1] == "todas" || ("," + a[1] + ",").Contains("," + p.Id + ","))) fila.Enqueue(p); Pag x = null; int passo = 0; Directory.CreateDirectory(@"C:\fotos"); var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
      t.Tick += (o, e) => { try { if (passo == 0) { if (fila.Count == 0) { jan.Close(); return; } x = fila.Dequeue(); Abrir(x); passo = 1; } else if (passo == 1) { Foto(@"C:\fotos\" + x.Id + ".png"); if (a.Length > 2) { Abre(conteudo); passo = 2; } else passo = 0; } else { Foto(@"C:\fotos\" + x.Id + "_2.png"); passo = 0; } } catch (Exception z) { Registrar(z); passo = 0; } }; t.Start();
    }
#endif
  }

  class Achado { public string Titulo, Onde, Icone = "E713", Alvo, Chaves; public Pag Pagina; public int Nota; }
  // Une as páginas deste app ao catálogo de pesquisa que já vem no Windows, traduzido pelo próprio sistema.
  static class Catalogo {
    static List<Achado> itens = new List<Achado>(); static readonly object trava = new object();
    static string N(string s) { var b = new System.Text.StringBuilder(); foreach (char c in (s ?? "").ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD)) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) b.Append(c == '-' ? ' ' : c); return b.ToString(); }
    public static void Iniciar() {
      foreach (var p in Mapa.Todas) itens.Add(new Achado { Titulo = p.Titulo, Onde = p.Pai == null ? "" : Mapa.Por(p.Pai).Titulo, Pagina = p, Chaves = N(p.Titulo + " " + p.Sub + " " + p.Uri.Replace("ms-settings:", "")) });
      var th = new Thread(Ler) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; th.Start();
    }
    static void Ler() {
      try {
        string d = Environment.ExpandEnvironmentVariables(@"%WINDIR%\ImmersiveControlPanel\Settings"); if (!Directory.Exists(d)) return; string arq = null; foreach (var f in Directory.GetFiles(d, "AllSystemSettings_*.xml")) if (arq == null || new FileInfo(f).Length > new FileInfo(arq).Length) arq = f; if (arq == null) return;
        var x = new System.Xml.XmlDocument { XmlResolver = null }; x.Load(arq); var novos = new List<Achado>(); var vistos = new HashSet<string>(); foreach (var p in Mapa.Todas) vistos.Add(N(p.Titulo));
        foreach (System.Xml.XmlNode n in x.DocumentElement.ChildNodes) {
          if (n.NodeType != System.Xml.XmlNodeType.Element || n.Attributes["ExcludeWithFeature"] != null) continue; string pag = ""; var no = n.SelectSingleNode(".//Node[@Type='Page']") ?? n.SelectSingleNode(".//PageID"); if (no != null) pag = no.InnerText.Trim(); var dl = n.SelectSingleNode(".//DeepLink"); string alvo = dl == null ? null : dl.InnerText.Trim(); Pag p = null;
          if (alvo == null) { if (!pag.StartsWith("SettingsPage")) continue; p = Mapa.PorWin(pag.Substring(12)); if (p == null) continue; } else if (pag.StartsWith("{6E6DDBCB")) alvo = "windowsdefender:"; else if (!(alvo.StartsWith("Microsoft.") || alvo.StartsWith("%"))) continue;
          var de = n.SelectSingleNode(".//Description"); var ch = n.SelectSingleNode(".//HighKeywords"); string t = Win.Traduzir(de == null ? "" : de.InnerText.Trim());
#if TESTE
          t = n.SelectSingleNode(".//Filename").InnerText.Replace("_", " ");
#endif
          if (string.IsNullOrEmpty(t) || t[0] == '@' || !vistos.Add(N(t))) continue; string k = ch == null ? "" : Win.Traduzir(ch.InnerText.Trim());
          novos.Add(new Achado { Titulo = t, Onde = p != null ? p.Titulo : alvo == "windowsdefender:" ? "Segurança do Windows" : "Painel de Controle", Pagina = p, Alvo = alvo, Icone = "E713", Chaves = N(t + " " + k) });
        }
        lock (trava) { var l = new List<Achado>(itens); l.AddRange(novos); itens = l; }
      } catch { }
    }
    public static List<Achado> Procurar(string q) {
      var p = N(q).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); List<Achado> l; lock (trava) l = itens; var r = new List<Achado>(); string nq = N(q);
      foreach (var a in l) { bool ok = true; foreach (var w in p) if (a.Chaves.IndexOf(w, StringComparison.Ordinal) < 0) { ok = false; break; } if (!ok) continue; string t = N(a.Titulo); a.Nota = (t.StartsWith(nq) ? 100 : t.Contains(nq) ? 60 : 0) + (a.Pagina != null ? 20 : 0) + (a.Pagina != null && N(a.Pagina.Titulo) == t ? 25 : 0) - Math.Min(15, t.Length / 6); r.Add(a); }
      r.Sort((a, b) => b.Nota - a.Nota); return r.GetRange(0, Math.Min(8, r.Count));
    }
    public static void Executar(string a) {
      if (a.StartsWith("Microsoft.")) { var i = a.IndexOf('\\'); Exec.Abrir("control.exe", "/name " + (i < 0 ? a : a.Substring(0, i) + " /page " + a.Substring(i + 1))); } else if (a.StartsWith("%")) { string f, g; Exec.Separar(a, out f, out g); Exec.Abrir(f, g); } else Exec.Abrir(a);
    }
  }
}
