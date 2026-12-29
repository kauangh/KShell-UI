using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;

namespace Config {
  static class Mn {
    public static ContextMenu Novo() { return new ContextMenu(); }
    public static MenuItem Item(ItemsControl m, string t, string ic, Action a, bool on = true, string atalho = null, bool marcado = false) { var i = new MenuItem { Header = t, IsEnabled = on, InputGestureText = atalho, IsChecked = marcado }; if (ic != null && !marcado) i.Icon = Ui.Icone(ic, 16); if (a != null) i.Click += (o, e) => { e.Handled = true; Ui.Tentar(a); }; m.Items.Add(i); return i; }
    public static void Traco(ItemsControl m) { if (m.Items.Count > 0 && !(m.Items[m.Items.Count - 1] is Separator)) m.Items.Add(new Separator()); }
    public static void Mostrar(ContextMenu m, UIElement alvo, PlacementMode onde = PlacementMode.MousePoint) { m.PlacementTarget = alvo; m.Placement = onde; if (onde == PlacementMode.Top) m.VerticalOffset = -8; var s = PresentationSource.FromVisual(alvo) as HwndSource; if (s != null && !Jans.Meu(Jans.GetForegroundWindow())) Jans.SetForegroundWindow(s.Handle); m.IsOpen = true; }
  }
  static class Fab {
    public static Button Leve(object c, Action a, double w = double.NaN, double h = double.NaN, string nome = null) { var b = new Button { Style = Ui.E("Leve"), Content = c, Width = w, Height = h }; if (nome != null) { Ui.AutomationNome(b, nome); } b.Click += (o, e) => { e.Handled = true; Ui.Tentar(a); }; return b; }
    public static Image Img(ImageSource s, double t) { var i = new Image { Source = s, Width = t, Height = t }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i; }
    public static Image ImgDe(string parse, double t, IntPtr pidl = default(IntPtr)) { var i = Img(null, t); Fila.Imagem(parse, pidl, (int)(t * 1.5), false, s => i.Source = s); return i; }
    public static TextBlock Linha(string s, double tam = 14, string cor = "Tinta", bool forte = false) { var t = Ui.Texto(s, tam, cor, forte); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; return t; }
    public static T Em<T>(T e, double l, double t = 0, double r = 0, double b = 0) where T : FrameworkElement { e.Margin = new Thickness(l, t, r, b); return e; }
    public static T Col<T>(T e, int c) where T : UIElement { Grid.SetColumn(e, c); return e; }
    public static T Lin<T>(T e, int c) where T : UIElement { Grid.SetRow(e, c); return e; }
    public static T Doca<T>(T e, Dock d) where T : UIElement { DockPanel.SetDock(e, d); return e; }
  }

  // Painel que abre perto da barra, com fundo translúcido, e some quando a pessoa clica fora.
  abstract class Painel : Window {
    protected readonly Grid Corpo = new Grid(); DateTime fechou; public static readonly List<Painel> Todos = new List<Painel>();
    protected Painel(double w, double h) {
      Width = w; Height = h; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; ShowActivated = true; FlowDirection = Tx.Fluxo; FontFamily = new FontFamily(Tx.Fonte.Replace("Variable Text", "Variable Text")); FontSize = 14; UseLayoutRounding = true; SetResourceReference(ForegroundProperty, "Tinta"); WindowStartupLocation = WindowStartupLocation.Manual;
      WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, GlassFrameThickness = new Thickness(-1), CornerRadius = new CornerRadius(Win.Onze ? 8 : 0), ResizeBorderThickness = new Thickness(0), UseAeroCaptionButtons = false });
      // No Windows 10 as janelas têm cantos retos.
      var b = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Win.Onze ? 8 : 0), Child = Corpo }; b.SetResourceReference(Border.BorderBrushProperty, "BordaControle"); Content = b;
      SourceInitialized += (o, e) => { var x = new WindowInteropHelper(this).Handle; Win.SetWindowLong(x, -20, Win.GetWindowLong(x, -20) | 0x80); Win.SetWindowLong(x, -16, Win.GetWindowLong(x, -16) & ~0x80000); HwndSource.FromHwnd(x).AddHook(Ui.SempreAtivo); Ui.Vidro(this, 3, true); Acrilico.Aplicar(this, atras); }; Ui.TemaMudou += () => { if (IsLoaded) Ui.Vidro(this, 3, true); }; LocationChanged += (o, e) => { if (atras != null) Acrilico.Aplicar(this, atras); }; SizeChanged += (o, e) => { if (atras != null) Acrilico.Aplicar(this, atras); };
      Deactivated += (o, e) => { if (!Prender) Fechar(); }; PreviewKeyDown += (o, e) => { if (e.Key == Key.Escape) { Fechar(); e.Handled = true; } }; Closing += (o, e) => { if (!Prog.Saindo) { e.Cancel = true; Fechar(); } }; Todos.Add(this);
    }
    System.Windows.Media.Imaging.BitmapSource atras; public bool Prender; protected abstract void Preparar(); protected abstract void Colocar(); protected virtual void Fechou() { } protected virtual void Focado() { }
    public void Fechar() { if (!IsVisible) return; Hide(); fechou = DateTime.Now; Fechou(); }
    public static void FecharTodos(Painel menos = null) { foreach (var p in Todos) if (p != menos) p.Fechar(); }
    public void Alternar() { if (IsVisible) { Fechar(); return; } if ((DateTime.Now - fechou).TotalMilliseconds < 180) return; Abrir(); }
    public void Abrir() {
      FecharTodos(this); atras = Acrilico.Tela(); Preparar(); Colocar(); Acrilico.Aplicar(this, atras); Show(); Activate(); var jh = new WindowInteropHelper(this).Handle; Jans.Focar(jh); int vezes = 0; var tf = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(70) }; tf.Tick += (o, e) => { if (!IsVisible || ++vezes > 5 || Jans.GetForegroundWindow() == jh && IsActive) { tf.Stop(); if (IsVisible) Focado(); return; } Activate(); Jans.Focar(jh); }; tf.Start();
      if (SystemParameters.ClientAreaAnimation) { var t = new TranslateTransform(); Corpo.RenderTransform = t; t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(40, 0, TimeSpan.FromMilliseconds(170)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); Corpo.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120))); }
    }
    protected double TelaL { get { return Telas.L; } } protected double Base { get { return Telas.A - Barra.Alt - 12; } }
  }

  // Aviso no canto da tela.
  class Balao : Window {
    static Balao atual;
    public static void Mostrar(string tit, string txt, ImageSource img = null, Action clique = null) { if (atual != null) atual.Close(); atual = new Balao(tit, txt, img, clique); atual.Show(); }
    Balao(string tit, string txt, ImageSource img, Action clique) {
      Width = 364; SizeToContent = SizeToContent.Height; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; ShowActivated = false; FlowDirection = Tx.Fluxo; FontFamily = new FontFamily(Tx.Fonte.Replace("Variable Text", "Variable Text")); FontSize = 14; SetResourceReference(BackgroundProperty, "Painel");
      WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, GlassFrameThickness = new Thickness(1), ResizeBorderThickness = new Thickness(0), UseAeroCaptionButtons = false }); var g = new DockPanel { Margin = new Thickness(16) }; g.Children.Add(Fab.Doca(Fab.Leve(Ui.Icone("E711", 12), Close, 28, 28, "Fechar"), Dock.Right)); if (img != null) g.Children.Add(Fab.Em(Fab.Img(img, 40), 0, 0, 14)); var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; if (!string.IsNullOrEmpty(tit)) s.Children.Add(Ui.Texto(tit, 14, "Tinta", true)); if (!string.IsNullOrEmpty(txt)) s.Children.Add(Ui.Texto(txt, 14, "Tinta2")); g.Children.Add(s); Content = g;
      SourceInitialized += (o, e) => { var x = new WindowInteropHelper(this).Handle; Win.SetWindowLong(x, -20, Win.GetWindowLong(x, -20) | 0x8000080); int c = 2; try { Win.DwmSetWindowAttribute(x, 33, ref c, 4); } catch { } }; Loaded += (o, e) => { Left = Tx.Direita ? 12 : Telas.L - ActualWidth - 12; Top = Telas.A - Barra.Alt - ActualHeight - 12; };
      if (clique != null) { g.Cursor = Cursors.Hand; g.Background = Brushes.Transparent; g.MouseLeftButtonUp += (o, e) => { Close(); Ui.Tentar(clique); }; } var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(Math.Max(5, (txt ?? "").Length / 14.0)) }; t.Tick += (o, e) => { t.Stop(); if (IsVisible) Close(); }; t.Start(); Closed += (o, e) => { if (atual == this) atual = null; };
    }
  }

  // Caixa de diálogo simples no estilo do Windows 11.
  class Caixa : Window {
    public bool Sim;
    public static bool Perguntar(Window dona, string tit, object corpo, string sim, string nao = null) { nao = nao ?? "Cancelar"; var c = new Caixa(tit, corpo, sim, nao); if (dona != null && dona.IsVisible) { c.Owner = dona; c.WindowStartupLocation = WindowStartupLocation.CenterOwner; } c.ShowDialog(); return c.Sim; }
    Caixa(string tit, object corpo, string sim, string nao) {
      Title = tit; Width = 440; SizeToContent = SizeToContent.Height; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; WindowStartupLocation = WindowStartupLocation.CenterScreen; FlowDirection = Tx.Fluxo; FontFamily = new FontFamily(Tx.Fonte.Replace("Variable Text", "Variable Text")); FontSize = 14; SetResourceReference(BackgroundProperty, "Dialogo"); SetResourceReference(ForegroundProperty, "Tinta"); WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 50, GlassFrameThickness = new Thickness(1), ResizeBorderThickness = new Thickness(0), UseAeroCaptionButtons = false });
      var s = new StackPanel(); var a = new StackPanel { Margin = new Thickness(24, 22, 24, 24) }; a.Children.Add(Fab.Em(Ui.Texto(tit, 20, "Tinta", true), 0, 0, 0, 12)); a.Children.Add(corpo is string ? Ui.Texto((string)corpo) : (UIElement)corpo); s.Children.Add(a); var g = new UniformGrid { Rows = 1 }; if (sim != null) { var b = Ui.Botao(sim, () => { Sim = true; Close(); }, true); b.IsDefault = true; g.Children.Add(Fab.Em(b, 0, 0, 4)); } var n = Ui.Botao(nao, Close); n.IsCancel = true; g.Children.Add(Fab.Em(n, sim == null ? 0 : 4)); var r = new Border { Child = g, Padding = new Thickness(24) }; r.SetResourceReference(Border.BackgroundProperty, "Janela"); s.Children.Add(r); Content = s;
      SourceInitialized += (o, e) => { var x = new WindowInteropHelper(this).Handle; int c = 2; try { Win.DwmSetWindowAttribute(x, 33, ref c, 4); } catch { } }; Loaded += (o, e) => { Activate(); var f = corpo as FrameworkElement; if (f != null) f.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)); };
    }
    public static string Texto(Window dona, string tit, string valor, string sim) { var t = Ui.Campo(valor, double.NaN); t.SelectAll(); return Perguntar(dona, tit, t, sim) ? t.Text.Trim() : null; }
  }
}
