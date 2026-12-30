using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;

[assembly: AssemblyTitle("KShell UI Task Manager")]
[assembly: AssemblyVersion("3.0.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7.2")]

namespace Config {
  static class Prog {
    // Sem o Explorer, quem abre programas sem permissão de administrador é o ajudante da interface.
    public static bool Completo { get { return Casca.Rodando && System.Diagnostics.Process.GetProcessesByName("explorer").Length == 0; } }
    const string Sinal = "KShellGerenciadorMostrar"; [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string s); [DllImport("user32.dll")] static extern bool ChangeWindowMessageFilterEx(IntPtr h, int m, int a, IntPtr s); [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int p); static int msg;
    [STAThread]
    static int Main(string[] a) {
      bool novo; Mutex mx; try { mx = new Mutex(true, "KShellGerenciadorTarefas", out novo); } catch (UnauthorizedAccessException) { mx = null; novo = false; } msg = RegisterWindowMessage(Sinal); if (!novo) { AllowSetForegroundWindow(-1); Nt.PostMessage((IntPtr)0xffff, msg, IntPtr.Zero, IntPtr.Zero); return 0; }
      bool abriu = false; try {
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose }; app.DispatcherUnhandledException += (o, e) => { if (!abriu) return; Dados.Erro(e.Exception); Ui.Recado(Ui.Msg(e.Exception)); e.Handled = true; };
        Ui.AplicarTema(); foreach (var r in new[] { "Tema.xaml", "Tema2.xaml" }) app.Resources.MergedDictionaries.Add((ResourceDictionary)Ui.Recurso(r)); int v; int.TryParse(Casca.Op("tm_veloc", "1"), out v); Motor.Intervalo = PgOpcoes.Veloc[Math.Max(0, Math.Min(3, v))];
        var w = new Janela(); app.MainWindow = w; w.SourceInitialized += (o, e) => { var h = new WindowInteropHelper(w).Handle; ChangeWindowMessageFilterEx(h, msg, 1, IntPtr.Zero); HwndSource.FromHwnd(h).AddHook(Mensagens); }; w.Show(); abriu = true; Motor.Iniciar(); Microsoft.Win32.SystemEvents.UserPreferenceChanged += (o, e) => w.Dispatcher.BeginInvoke((Action)(() => { Ui.AplicarTema(); })); app.Run(); Motor.Parar(); Hist.Gravar(); w.Guardar(); GC.KeepAlive(mx); return 0;
      } catch (Exception e) {
        // Quem chama o gerenciador costuma estar com problema: se o nosso não abrir, abre o do Windows.
        Dados.Erro(e); if (!abriu) try { Nt.AbrirOriginal(); } catch (Exception x) { Dados.Erro(x); } return 1;
      }
    }
    static IntPtr Mensagens(IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok) { if (m == msg && msg != 0) { var j = Janela.Eu; if (j.WindowState == WindowState.Minimized) j.WindowState = WindowState.Normal; j.Activate(); Nt.SetForegroundWindow(h); ok = true; } return IntPtr.Zero; }
  }

  class Janela : Window {
    public static Janela Eu; readonly List<Pagina> pags = new List<Pagina>(); readonly Dictionary<string, Border> botoes = new Dictionary<string, Border>(); readonly ColumnDefinition colMenu = new ColumnDefinition(); readonly TextBlock titulo; readonly StackPanel barra = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; readonly ContentControl area = new ContentControl { Focusable = false }; readonly TextBox busca; readonly TextBlock dica; readonly Border recado, caixaBusca; readonly TextBlock txRecado; readonly DispatcherTimer tRecado = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) }; Pagina atual; bool aberto = Casca.Op("tm_menu", "0") == "1"; readonly List<TextBlock> nomes = new List<TextBlock>(); Button maxi;
    public Janela() {
      Eu = this; Title = Tx.G("Gerenciador de Tarefas"); FlowDirection = Tx.Fluxo; FontFamily = new FontFamily(Tx.Fonte); FontSize = 14; UseLayoutRounding = true; MinWidth = 620; MinHeight = 420; SetResourceReference(ForegroundProperty, "Tinta"); SetResourceReference(BackgroundProperty, "Janela"); Topmost = Casca.Op("tm_topo", "0") == "1"; Lugar(); try { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("icone.png")) Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); } catch { }
      WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 48, GlassFrameThickness = new Thickness(-1), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false, ResizeBorderThickness = new Thickness(6) }); SourceInitialized += (o, e) => { Ui.Vidro(this, 2, true); HwndSource.FromHwnd(new WindowInteropHelper(this).Handle).AddHook(Tamanho); }; Ui.TemaMudou += () => { if (IsLoaded) Ui.Vidro(this, 2, true); };
      var g = new Grid(); g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) }); g.RowDefinitions.Add(new RowDefinition()); Content = g; var topo = new Grid(); topo.ColumnDefinitions.Add(new ColumnDefinition()); topo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.2, GridUnitType.Star), MaxWidth = 470 }); topo.ColumnDefinitions.Add(new ColumnDefinition()); g.Children.Add(topo);
      var nome = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(18, 0, 0, 0) }; nome.Children.Add(new Image { Source = Icon, Width = 16, Height = 16, Margin = new Thickness(0, 0, 14, 0) }); nome.Children.Add(Fab.Linha(Title, 12)); topo.Children.Add(nome);
      var gb = new Grid(); busca = new TextBox { Style = Ui.E("Campo"), VerticalAlignment = VerticalAlignment.Center }; Ui.AutomationNome(busca, Tx.G("Pesquisar")); dica = Fab.Linha(Tx.G("Digite um nome, editor ou PID para pesquisar"), 13, "Tinta2"); dica.IsHitTestVisible = false; dica.Margin = new Thickness(12, 0, 8, 0); gb.Children.Add(busca); gb.Children.Add(dica); caixaBusca = new Border { Child = gb, VerticalAlignment = VerticalAlignment.Center }; WindowChrome.SetIsHitTestVisibleInChrome(caixaBusca, true); topo.Children.Add(Fab.Col(caixaBusca, 1)); busca.TextChanged += (o, e) => { dica.Visibility = busca.Text == "" ? Visibility.Visible : Visibility.Collapsed; if (atual != null) atual.Buscar(busca.Text.Trim()); };
      var cx = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Height = 32 }; WindowChrome.SetIsHitTestVisibleInChrome(cx, true); Func<string, string, string, Action, Button> bt = (gl, n, es, a) => { var b = new Button { Style = Ui.E(es), Content = gl }; Ui.AutomationNome(b, n); b.Click += (o, e) => a(); cx.Children.Add(b); return b; }; bt("\uE921", Tx.G("Minimizar"), /*~*/"Titulo", () => WindowState = WindowState.Minimized); maxi = bt("\uE922", Tx.G("Maximizar"), /*~*/"Titulo", () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized); bt("\uE8BB", Tx.G("Fechar"), /*~*/"Fechar", Close); topo.Children.Add(Fab.Col(cx, 2));
      StateChanged += (o, e) => { maxi.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922"; g.Margin = WindowState == WindowState.Maximized ? new Thickness(SystemParameters.WindowResizeBorderThickness.Left + SystemParameters.WindowNonClientFrameThickness.Left) : new Thickness(0); Motor.Dormindo = WindowState == WindowState.Minimized; if (!Motor.Dormindo) Motor.Agora(); };
      var c = new Grid(); g.Children.Add(Fab.Lin(c, 1)); c.ColumnDefinitions.Add(colMenu); c.ColumnDefinitions.Add(new ColumnDefinition()); var menu = new DockPanel { Margin = new Thickness(4, 0, 4, 4), LastChildFill = false }; c.Children.Add(menu); var mh = Item("E700", null, () => { aberto = !aberto; Casca.Por("tm_menu", aberto ? 1 : 0); Largura(); }); Ui.AutomationNome(mh, "Menu"); menu.Children.Add(Fab.Doca(mh, Dock.Top));
      pags.AddRange(new Pagina[] { new PgProcessos(), new PgDesempenho(), new PgHistorico(), new PgInicio(), new PgUsuarios(), new PgDetalhes(), new PgServicos(), new PgOpcoes() }); foreach (var p in pags) { var x = p; p.Titulo = Tx.G(p.Titulo); var b = Item(p.Glifo, p.Titulo, () => Ir(x.Id)); b.ToolTip = p.Titulo; Ui.AutomationNome(b, p.Titulo); botoes[p.Id] = b; menu.Children.Add(Fab.Doca(b, p.Id == "opcoes" ? Dock.Bottom : Dock.Top)); }
      var q = new Border { CornerRadius = new CornerRadius(8, 0, 0, 0), BorderThickness = new Thickness(1, 1, 0, 0) }; q.SetResourceReference(Border.BackgroundProperty, "Cartao"); q.SetResourceReference(Border.BorderBrushProperty, "Risco"); c.Children.Add(Fab.Col(q, 1)); var d = new Grid(); d.RowDefinitions.Add(new RowDefinition { Height = new GridLength(56) }); d.RowDefinitions.Add(new RowDefinition()); q.Child = d; var cab = new DockPanel { Margin = new Thickness(18, 0, 14, 0) }; titulo = Fab.Linha("", 16, "Tinta", true); cab.Children.Add(titulo); cab.Children.Add(barra); d.Children.Add(cab); d.Children.Add(Fab.Lin(area, 1));
      txRecado = Ui.Texto("", 13); recado = new Border { Child = txRecado, Padding = new Thickness(18, 12, 18, 12), CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(20), MaxWidth = 620, Visibility = Visibility.Collapsed }; recado.SetResourceReference(Border.BackgroundProperty, "Flutuante"); recado.SetResourceReference(Border.BorderBrushProperty, "BordaFlut"); d.Children.Add(Fab.Lin(recado, 1)); recado.MouseLeftButtonDown += (o, e) => recado.Visibility = Visibility.Collapsed; tRecado.Tick += (o, e) => { tRecado.Stop(); recado.Visibility = Visibility.Collapsed; }; Ui.AoRecado = s => { txRecado.Text = s; recado.Visibility = Visibility.Visible; tRecado.Stop(); tRecado.Start(); };
      Largura(); Ir(Casca.Op("tm_pagina", "processos")); Motor.Leu += f => { Series.Somar(f); if (WindowState != WindowState.Minimized && atual != null) atual.Atualizar(f); };
      PreviewKeyDown += (o, e) => {
        var m = Keyboard.Modifiers; if (m == ModifierKeys.Control && e.Key == Key.F) { if (caixaBusca.Visibility == Visibility.Visible) { busca.Focus(); busca.SelectAll(); } e.Handled = true; } else if (e.Key == Key.F5) { Motor.Agora(); Recarregar(); e.Handled = true; } else if (e.Key == Key.Escape && busca.Text != "") { busca.Text = ""; e.Handled = true; } else if (m == ModifierKeys.Alt && e.SystemKey == Key.N) { Ui.Tentar(Agir.NovaTarefa); e.Handled = true; } else if (m == ModifierKeys.Control && e.Key == Key.Tab || m == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.Tab) { int i = pags.IndexOf(atual) + (m == ModifierKeys.Control ? 1 : pags.Count - 1); Ir(pags[i % pags.Count].Id); e.Handled = true; }
      };
    }
    Border Item(string gl, string n, Action a) {
      var s = new Grid(); s.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) }); s.ColumnDefinitions.Add(new ColumnDefinition()); var m = new Border { Width = 3, Height = 16, CornerRadius = new CornerRadius(1.5), HorizontalAlignment = HorizontalAlignment.Left, Visibility = Visibility.Hidden }; m.SetResourceReference(Border.BackgroundProperty, "Azul"); s.Children.Add(m); s.Children.Add(Ui.Icone(gl, 16)); if (n != null) { var t = Fab.Linha(n, 14); t.Margin = new Thickness(6, 0, 4, 0); s.Children.Add(Fab.Col(t, 1)); nomes.Add(t); }
      var b = new Border { Child = s, Height = 38, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 1, 0, 1), Background = Brushes.Transparent, Focusable = true, Tag = m, HorizontalAlignment = n == null ? HorizontalAlignment.Left : HorizontalAlignment.Stretch }; if (n == null) b.Width = 40; b.MouseEnter += (o, e) => Cor(b, true); b.MouseLeave += (o, e) => Cor(b, false); b.MouseLeftButtonUp += (o, e) => Ui.Tentar(a); b.KeyDown += (o, e) => { if (e.Key == Key.Enter || e.Key == Key.Space) { e.Handled = true; Ui.Tentar(a); } }; b.IsKeyboardFocusedChanged += (o, e) => { b.BorderThickness = new Thickness(b.IsKeyboardFocused ? 1 : 0); b.SetResourceReference(Border.BorderBrushProperty, "Tinta"); }; return b;
    }
    void Cor(Border b, bool so) { bool s = atual != null && botoes.ContainsKey(atual.Id) && botoes[atual.Id] == b; b.SetResourceReference(Border.BackgroundProperty, s ? "MenuSel" : so ? "MenuHover" : "Nada"); ((Border)b.Tag).Visibility = s ? Visibility.Visible : Visibility.Hidden; }
    void Largura() { colMenu.Width = new GridLength(aberto ? 250 : 48); foreach (var t in nomes) t.Visibility = aberto ? Visibility.Visible : Visibility.Collapsed; }
    public void Ir(string id) {
      var p = pags.Find(x => x.Id == id) ?? pags[0]; if (atual != null) atual.Sair(); atual = p; foreach (var b in botoes.Values) Cor(b, false); titulo.Text = p.Titulo; barra.Children.Clear(); foreach (var b in p.Acoes) barra.Children.Add(b); area.Content = p.Corpo; caixaBusca.Visibility = p.Filtra ? Visibility.Visible : Visibility.Hidden; p.Busca = busca.Text.Trim(); if (p.Filtra && busca.Text != "") busca.Text = ""; Ui.Tentar(() => { p.Abrir(); if (Motor.Ultima != null) p.Atualizar(Motor.Ultima); });
    }
    public void IrPara(string id, string chave) { Ir(id); atual.Achar(chave); } public void Recarregar() { if (atual != null) Ui.Tentar(atual.Abrir); }

    // ---- lugar da janela
    void Lugar() { double[] v = Array.ConvertAll((Casca.Op("tm_lugar", "") + ",,,,").Split(','), x => { double y; return double.TryParse(x, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out y) ? y : double.NaN; }); var a = SystemParameters.WorkArea; Width = double.IsNaN(v[2]) ? Math.Min(1060, a.Width - 40) : v[2]; Height = double.IsNaN(v[3]) ? Math.Min(700, a.Height - 40) : v[3]; bool cabe = !double.IsNaN(v[0]) && v[0] > SystemParameters.VirtualScreenLeft - 60 && v[0] < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 80 && v[1] >= SystemParameters.VirtualScreenTop - 10 && v[1] < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 60; if (cabe) { Left = v[0]; Top = v[1]; } else WindowStartupLocation = WindowStartupLocation.CenterScreen; if (v[4] == 1) WindowState = WindowState.Maximized; Closing += (o, e) => { lugar = RestoreBounds; maxi_ = WindowState == WindowState.Maximized; }; }
    Rect lugar; bool maxi_; public void Guardar() { if (lugar.Width < 100 || double.IsInfinity(lugar.Width)) return; Casca.Por("tm_lugar", string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0},{1:0},{2:0},{3:0},{4}", lugar.Left, lugar.Top, lugar.Width, lugar.Height, maxi_ ? 1 : 0)); }
    static IntPtr Tamanho(IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok) { return IntPtr.Zero; }
  }
}
