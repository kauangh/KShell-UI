using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Config {
  class Grupo { public string Parse, Aumid = "", Exe = "", Nome; public bool Fixo; public List<Jan> Js = new List<Jan>(); public Button B; public Border Traco, Fundo; public Image Img; public bool Pisca; }

  class Barra : Window {
    public const double Alt = 48; public static Barra Eu; readonly StackPanel botoes = new StackPanel { Orientation = Orientation.Horizontal }; readonly StackPanel centro = new StackPanel { Orientation = Orientation.Horizontal }; readonly StackPanel tray = new StackPanel { Orientation = Orientation.Horizontal }; readonly List<Grupo> gs = new List<Grupo>();
    TextBlock hora, dia, icRede, icSom, icBat; DispatcherTimer t1, t2; IntPtr h; int msgHook; string assinatura = ""; Previa previa; Button btIniciar; bool escondida; Popup oculto; WrapPanel ocultos = new WrapPanel { MaxWidth = 200 };
    [DllImport("user32.dll")] static extern bool RegisterShellHookWindow(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string s);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool SpiR(int a, int b, ref RECT r, int f);

    public Barra() {
      Eu = this; Title = "Barra de tarefas"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; ShowActivated = false; Focusable = false; UseLayoutRounding = true; FlowDirection = Tx.Fluxo; FontFamily = new FontFamily(Tx.Fonte.Replace("Variable Text", "Variable Text")); FontSize = 12; SetResourceReference(ForegroundProperty, "Tinta");
      WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, GlassFrameThickness = new Thickness(-1), ResizeBorderThickness = new Thickness(0), UseAeroCaptionButtons = false }); Montar(); Posicionar();
      SourceInitialized += (o, e) => { h = new WindowInteropHelper(this).Handle; Win.SetWindowLong(h, -20, Win.GetWindowLong(h, -20) | 0x8000080); Win.SetWindowLong(h, -16, Win.GetWindowLong(h, -16) & ~0x80000); var s = HwndSource.FromHwnd(h); s.AddHook(Ui.SempreAtivo); s.AddHook(Msg); msgHook = RegisterWindowMessage("SHELLHOOK"); RegisterShellHookWindow(h); Ui.Vidro(this, 3, false); Fundo(true); };
      Ui.TemaMudou += () => { Ui.Vidro(this, 3, false); Fundo(true); assinatura = ""; }; Loaded += (o, e) => { Bandeja.Mudou += Tray; Tray(); Bandeja.Iniciar(); Original(false); Janelas(); Estado(); t1 = Tempo(500, () => { Prog.Escutar(); Janelas(); Relogio(); Vigia(); }); t2 = Tempo(4000, () => { Estado(); Bandeja.Limpar(); Fundo(false); if (Prog.Completo && !Prog.Saindo) Mesa.Chamar(); Originais(); }); if (Prog.Completo) Area(); };
      MouseRightButtonUp += (o, e) => MenuBarra(); PreviewMouseDown += (o, e) => { if (previa != null) previa.Sumir(); }; PreviewMouseWheel += (o, e) => { if (icSom != null && ((FrameworkElement)icSom.Parent).IsMouseOver) { bool m; int v = Audio.Volume(0, out m); if (v >= 0) Audio.Volume(0, Math.Max(0, Math.Min(100, v + (e.Delta > 0 ? 2 : -2)))); Estado(); } };
    }
    static DispatcherTimer Tempo(int ms, Action a) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += (o, e) => { try { a(); } catch (Exception x) { Dados.Erro(x); } }; t.Start(); return t; }
    void Fundo(bool forcar) { try { if (!Acrilico.Ligado) { if (forcar) Acrilico.Aplicar(this, null); return; } var m = Acrilico.Parede(forcar); if (m != null) Acrilico.Aplicar(this, m); } catch (Exception e) { Dados.Erro(e); Acrilico.Aplicar(this, null); } }
    // Se o bloqueio não segurou os originais, encerra algumas vezes e desiste, para não brigar com o Windows sem parar.
    int tiros, voltas; void Originais() { if (++voltas % 8 == 0 && Casca.Admin) try { Casca.LimparCompat(); } catch { } if (Prog.Completo || tiros >= 4 || Dados.Op("bloquear", "0") != "1") return; if (Casca.Encerrar() > 0) tiros++; }
    int pedaco; public void Ajustar() { Painel.FecharTodos(); if (previa != null) previa.Sumir(); if (oculto != null) oculto.IsOpen = false; Posicionar(); if (Prog.Completo) Area(); Dispatcher.BeginInvoke((Action)(() => Fundo(true)), DispatcherPriority.Background); }
    // O Windows às vezes move as janelas depois do aviso de troca; confere o lugar de verdade.
    void Medir() { if (Telas.Mudou()) Ajustar(); else { RECT r; if (Jans.GetWindowRect(h, out r) && (Math.Abs(r.L) > 2 || Math.Abs(r.R - Win.GetSystemMetrics(0)) > 2 || Math.Abs(r.B - Win.GetSystemMetrics(1)) > 2)) Posicionar(); } if (++pedaco % 2 == 0 && Telas.EscalaMudou()) Prog.Sair(77); }
    void Posicionar() { Left = 0; Width = Telas.L; Height = Alt; Top = Telas.A - Alt; }
    void Area() { var r = new RECT { L = 0, T = 0, R = Win.GetSystemMetrics(0), B = (int)(Win.GetSystemMetrics(1) * (1 - Alt / Telas.A)) }; SpiR(0x2F, 0, ref r, 2); }
    // A barra do Windows fica só escondida; volta assim que este programa fecha.
    public static void Original(bool mostrar) { var o = Jans.BarraOriginal(); if (o != IntPtr.Zero && Jans.IsWindowVisible(o) != mostrar) Jans.ShowWindow(o, mostrar ? 5 : 0); }
    void Vigia() { if (!Prog.Completo) Original(false); Bandeja.Topo(); bool c = Jans.TelaCheia(); if (c != escondida) { escondida = c; Visibility = c ? Visibility.Hidden : Visibility.Visible; } if (!c && !Prog.Saindo) Medir(); if (!c) Jans.SetWindowPos(h, (IntPtr)(-1), 0, 0, 0, 0, 0x13); }

    IntPtr Msg(IntPtr a, int m, IntPtr w, IntPtr l, ref bool ok) {
      if (m == msgHook && msgHook != 0) { int c = (int)w & 0x7fff; if ((int)w == 0x8006) foreach (var g in gs) if (g.Js.Exists(x => x.H == l)) { g.Pisca = true; assinatura = ""; } if (c == 1 || c == 2 || c == 4 || c == 6) Dispatcher.BeginInvoke((Action)Janelas, DispatcherPriority.Background); }
      else if (m == 0x1A && (int)w == 0x14) Dispatcher.BeginInvoke((Action)(() => Fundo(true)), DispatcherPriority.Background); else if (m == 0x7E) Dispatcher.BeginInvoke((Action)(() => { if (!escondida) Medir(); }), DispatcherPriority.Background); else if (m == 0x1A && l != IntPtr.Zero) { var s = Marshal.PtrToStringUni(l); if (s == "ImmersiveColorSet") Dispatcher.BeginInvoke((Action)Ui.AplicarTema); } else if (m == 0x21) { ok = true; return (IntPtr)3; } return IntPtr.Zero;
    }

    static readonly string[] Tons = { "#5AC8FA", "#3B9EFF", "#3B82F6", "#7C6CF6" };
    static FrameworkElement Marca() { var g = new Grid { Width = 22, Height = 22 }; for (int i = 0; i < 4; i++) { var r = new Rectangle { Width = 10, Height = 10, RadiusX = i == 3 ? 5 : 3, RadiusY = i == 3 ? 5 : 3, Fill = (Brush)new BrushConverter().ConvertFromString(Tons[i]), HorizontalAlignment = i % 2 == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right, VerticalAlignment = i < 2 ? VerticalAlignment.Top : VerticalAlignment.Bottom }; g.Children.Add(r); } return g; }
    void Montar() {
      var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); var linha = new Border { Height = 1, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false }; linha.SetResourceReference(Border.BackgroundProperty, "BordaControle"); Grid.SetColumnSpan(linha, 3); g.Background = Brushes.Transparent; g.Children.Add(linha);
      btIniciar = Fab.Leve(Marca(), () => { FecharOutros(Iniciar.Eu); Iniciar.Eu.Alternar(); }, 44, 44, "Iniciar"); btIniciar.MouseRightButtonUp += (o, e) => { e.Handled = true; MenuIniciar(); }; centro.Children.Add(btIniciar);
      if (Dados.Op("busca", "1") == "1") { var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0) }; s.Children.Add(Ui.Icone("E721", 15)); s.Children.Add(Fab.Em(Fab.Linha("Pesquisar", 14, "Tinta2"), 12)); var b = Fab.Leve(s, () => { if (!Iniciar.Eu.IsVisible) Iniciar.Eu.Abrir(); }, 220, 32, "Pesquisar"); b.HorizontalContentAlignment = HorizontalAlignment.Left; var f = new Border { CornerRadius = new CornerRadius(16), Child = b, Margin = new Thickness(4, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center, BorderThickness = new Thickness(1) }; f.SetResourceReference(Border.BackgroundProperty, "Controle"); f.SetResourceReference(Border.BorderBrushProperty, "BordaControle"); centro.Children.Add(f); }
      if (Dados.Op("visao", "1") == "1") centro.Children.Add(Fab.Leve(Ui.Icone("E7C4", 20), Prog.VisaoTarefas, 44, 44, "Visão de tarefas")); centro.Children.Add(botoes); bool esq = Dados.Op("alinhar", "centro") == "esquerda"; Grid.SetColumn(centro, esq ? 0 : 1); if (esq) { Grid.SetColumnSpan(centro, 2); centro.HorizontalAlignment = HorizontalAlignment.Left; centro.Margin = new Thickness(6, 0, 0, 0); } g.Children.Add(centro);
      var d = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; Grid.SetColumn(d, 2); var ch = Fab.Leve(Ui.Icone("E70E", 12), () => { oculto.IsOpen = !oculto.IsOpen; }, 28, 40, "Mostrar ícones ocultos"); d.Children.Add(ch); var cx = new Border { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(6), Child = ocultos }; cx.SetResourceReference(Border.BackgroundProperty, "Flutuante"); cx.SetResourceReference(Border.BorderBrushProperty, "BordaFlut"); oculto = new Popup { PlacementTarget = ch, Placement = PlacementMode.Top, VerticalOffset = -10, StaysOpen = false, AllowsTransparency = true, Child = cx }; d.Children.Add(tray);
      var r = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 0, 6, 0) }; icRede = Ui.Icone("E701", 16); icSom = Ui.Icone("E767", 16); icBat = Ui.Icone("E83F", 18); icSom.Margin = icBat.Margin = new Thickness(8, 0, 0, 0); r.Children.Add(icRede); r.Children.Add(icSom); r.Children.Add(icBat); d.Children.Add(Fab.Leve(r, () => { FecharOutros(Rapido.Eu); Rapido.Eu.Alternar(); }, double.NaN, 40, "Rede, volume e bateria"));
      var c = new StackPanel { Margin = new Thickness(8, 0, 8, 0) }; hora = Fab.Linha("", 12); dia = Fab.Linha("", 12); hora.HorizontalAlignment = dia.HorizontalAlignment = HorizontalAlignment.Right; c.Children.Add(hora); c.Children.Add(dia); d.Children.Add(Fab.Leve(c, () => { FecharOutros(Avisos.Eu); Avisos.Eu.Alternar(); }, double.NaN, 40, "Relógio e notificações")); d.Children.Add(Fab.Leve(null, Prog.AreaTrabalho, 10, 48, "Mostrar a área de trabalho")); g.Children.Add(d); Content = g; Relogio(); CarregarFixos();
    }
    void FecharOutros(Painel p) { Painel.FecharTodos(p); }
    readonly bool segundos = Dados.Op("segundos", "0") == "1";
    void Relogio() { var n = DateTime.Now; string a = n.ToString(segundos ? "T" : "t"), b = n.ToString("d"); if (hora.Text != a) hora.Text = a; if (dia.Text != b) dia.Text = b; }
    void Estado() {
      Ui.Fundo(() => { bool m = false; int v = -1; try { v = Audio.Volume(0, out m); } catch { } string r = "F384"; try { foreach (var n in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up && n.GetIPProperties().GatewayAddresses.Count > 0) { r = n.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211 ? "E701" : "E839"; break; } } catch { } return new object[] { v < 0 || m || v == 0 ? "E74F" : v < 33 ? "E993" : v < 66 ? "E994" : "E995", r, Energia.Estado() }; }, x => {
        icSom.Text = Cod((string)x[0]); icRede.Text = Cod((string)x[1]); var e = (Energia.ESTADO)x[2]; bool tem = e.bateria != 128 && e.bateria != 255 && e.pct <= 100; icBat.Visibility = tem ? Visibility.Visible : Visibility.Collapsed; if (tem) { int n = Math.Min(10, e.pct / 10); icBat.Text = Cod(e.tomada == 1 ? (n == 10 ? "EA93" : n == 9 ? "E83E" : (0xE85A + n).ToString("X4")) : (n == 10 ? "E83F" : (0xE850 + n).ToString("X4"))); } }, m => { });
    }
    static string Cod(string s) { return ((char)Convert.ToInt32(s, 16)).ToString(); }

    void Tray() {
      tray.Children.Clear(); ocultos.Children.Clear(); var ver = Dados.Ler("bandeja") ?? new List<string>();
      foreach (var i in Bandeja.Icones) { if (i.Oculto || i.Img == null) continue; var x = i; string nome = Nome(i); bool fixo = ver.Contains(nome); var b = Fab.Leve(Fab.Img(i.Img, 16), () => { Bandeja.Clique(x, false, false); }, fixo ? 28 : 40, 40, i.Dica); b.ToolTip = i.Dica == "" ? null : i.Dica; b.MouseRightButtonUp += (o, e) => { e.Handled = true; oculto.IsOpen = false; if (Keyboard.Modifiers == ModifierKeys.Shift) { var m = Mn.Novo(); Mn.Item(m, fixo ? "Ocultar da barra" : "Mostrar sempre na barra", "E718", () => { if (fixo) ver.Remove(nome); else ver.Add(nome); Dados.Gravar("bandeja", ver); Tray(); }); Mn.Mostrar(m, b, PlacementMode.Top); } else Bandeja.Clique(x, true, false); }; b.MouseDoubleClick += (o, e) => { if (e.ChangedButton == MouseButton.Left) Bandeja.Clique(x, false, true); }; b.MouseMove += (o, e) => Bandeja.Mover(x); (fixo ? (Panel)tray : ocultos).Children.Add(b); }
      if (ocultos.Children.Count == 0) ocultos.Children.Add(Fab.Em(Ui.Texto("Nenhum ícone oculto", 12, "Tinta2"), 8, 6, 8, 6));
    }
    static string Nome(IconeBandeja i) { int p; Jans.GetWindowThreadProcessId(i.H, out p); try { return System.Diagnostics.Process.GetProcessById(p).ProcessName + "|" + i.Id; } catch { return "?" + i.Id; } }

    void CarregarFixos() {
      var l = Dados.Ler("fixados"); if (l == null) { l = new List<string> { Prog.Arq + "|" }; try { foreach (var f in Directory.GetFiles(Environment.ExpandEnvironmentVariables(@"%APPDATA%\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"), "*.lnk")) { var a = Sh.Alvo(f); if (a != null && a.EndsWith("explorer.exe", StringComparison.OrdinalIgnoreCase) || System.IO.Path.GetFileName(f).StartsWith("File Explorer")) continue; l.Add(f + "|" + (a ?? "")); } } catch { } Dados.Gravar("fixados", l); }
      foreach (var x in l) { var p = x.Split('|'); if (p[0] == "" || p[0] != Prog.Arq && !p[0].StartsWith("shell:") && !File.Exists(p[0])) continue; var g = new Grupo { Parse = p[0], Exe = p.Length > 1 ? p[1] : "", Fixo = true, Aumid = p[0] == Prog.Arq ? Prog.IdArq : p[0].StartsWith("shell:AppsFolder\\") ? p[0].Substring(17) : "" }; g.Nome = p[0] == Prog.Arq ? "Arquivos" : p[0].StartsWith("shell:") ? (Sh.Nome(p[0]) ?? "Aplicativo") : System.IO.Path.GetFileNameWithoutExtension(p[0]); gs.Add(g); }
    }
    void SalvarFixos() { var l = new List<string>(); foreach (var g in gs) if (g.Fixo) l.Add(g.Parse + "|" + g.Exe); Dados.Gravar("fixados", l); }
    public void Fixar(string parse, string exe, string nome) { var g = gs.Find(x => string.Equals(x.Parse, parse, StringComparison.OrdinalIgnoreCase) || exe != "" && string.Equals(x.Exe, exe, StringComparison.OrdinalIgnoreCase)); if (g == null) { g = new Grupo(); int n = gs.FindLastIndex(x => x.Fixo); gs.Insert(n + 1, g); } g.Parse = parse; g.Exe = exe ?? ""; g.Nome = nome; g.Fixo = true; if (parse.StartsWith("shell:AppsFolder\\")) g.Aumid = parse.Substring(17); SalvarFixos(); assinatura = ""; Janelas(); }

    void Janelas() {
      var l = Jans.Listar(); foreach (var g in gs) g.Js.Clear();
      foreach (var j in l) { string au = j.Aumid ?? ""; var g = gs.Find(x => au != "" && string.Equals(x.Aumid, au, StringComparison.OrdinalIgnoreCase)) ?? gs.Find(x => j.Exe != "" && string.Equals(x.Exe, j.Exe, StringComparison.OrdinalIgnoreCase) && (au == "" || x.Fixo && x.Aumid != Prog.IdArq || string.Equals(x.Aumid, au, StringComparison.OrdinalIgnoreCase))); if (g == null) { g = new Grupo { Aumid = au, Exe = j.Exe, Parse = au != "" && !File.Exists(j.Exe) ? "shell:AppsFolder\\" + au : j.Exe }; gs.Add(g); } g.Js.Add(j); }
      gs.RemoveAll(x => !x.Fixo && x.Js.Count == 0); var fg = Jans.GetForegroundWindow(); var s = new System.Text.StringBuilder(); foreach (var g in gs) { bool a = g.Js.Exists(x => x.H == fg); if (a) g.Pisca = false; s.Append(g.Parse).Append(g.Js.Count).Append(a).Append(g.Pisca).Append(';'); } if (s.ToString() == assinatura) return; assinatura = s.ToString();
      double larg = Math.Max(300, ActualWidth - 760); double bw = Math.Max(26, Math.Min(44, larg / Math.Max(1, gs.Count))); for (int i = 0; i < gs.Count; i++) { var g = gs[i]; if (g.B == null) Criar(g); g.B.Width = bw; Pintar(g, g.Js.Exists(x => x.H == fg)); if (botoes.Children.Count <= i || botoes.Children[i] != g.B) { botoes.Children.Remove(g.B); botoes.Children.Insert(i, g.B); } } while (botoes.Children.Count > gs.Count) botoes.Children.RemoveAt(botoes.Children.Count - 1);
    }
    void Pintar(Grupo g, bool ativo) { if (g.Js.Count == 0) { g.Traco.Visibility = Visibility.Hidden; g.Fundo.Background = Brushes.Transparent; return; } g.Traco.Visibility = Visibility.Visible; double w = ativo ? 16 : g.Pisca ? 16 : 6; if (g.Traco.ActualWidth != w) g.Traco.BeginAnimation(WidthProperty, new DoubleAnimation(w, TimeSpan.FromMilliseconds(120))); if (g.Pisca) g.Traco.Background = Brushes.OrangeRed; else g.Traco.SetResourceReference(Border.BackgroundProperty, ativo ? "Azul" : "Cinza"); if (ativo) g.Fundo.SetResourceReference(Border.BackgroundProperty, "Cartao"); else g.Fundo.Background = Brushes.Transparent; }
    void Criar(Grupo g) {
      g.Img = Fab.Img(null, 24); g.Traco = new Border { Height = 3, Width = 6, CornerRadius = new CornerRadius(1.5), VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 1) }; g.Fundo = new Border { CornerRadius = new CornerRadius(4) }; var c = new Grid { Width = 40, Height = 40 }; c.Children.Add(g.Fundo); c.Children.Add(g.Img); c.Children.Add(g.Traco); var b = g.B = Fab.Leve(c, () => Clique(g), 44, 44); Icone(g);
      b.MouseRightButtonUp += (o, e) => { e.Handled = true; MenuApp(g); }; b.PreviewMouseDown += (o, e) => { if (e.ChangedButton == MouseButton.Middle) Ui.Tentar(() => Novo(g)); }; b.MouseEnter += (o, e) => { if (previa == null) previa = new Previa(); previa.Pedir(g, b); }; b.MouseLeave += (o, e) => previa.Largar(); b.AllowDrop = true; b.DragEnter += (o, e) => { if (g.Js.Count > 0) Jans.Ativar(g.Js[0].H); };
      Point p0 = new Point(); b.PreviewMouseLeftButtonDown += (o, e) => p0 = e.GetPosition(botoes); b.PreviewMouseMove += (o, e) => { if (e.LeftButton != MouseButtonState.Pressed) return; double dx = e.GetPosition(botoes).X; if (Math.Abs(dx - p0.X) < 24) return; int de = gs.IndexOf(g), para = Math.Max(0, Math.Min(gs.Count - 1, (int)(dx / b.ActualWidth))); if (de == para) return; gs.RemoveAt(de); gs.Insert(para, g); p0 = e.GetPosition(botoes); botoes.Children.Clear(); assinatura = ""; SalvarFixos(); Janelas(); };
    }
    void Icone(Grupo g) {
      if (g.Parse == Prog.Arq || g.Aumid == Prog.IdArq) { Fila.Imagem(Environment.ExpandEnvironmentVariables(@"%WINDIR%\explorer.exe"), IntPtr.Zero, 48, false, s => g.Img.Source = s); return; } var j = g.Js.Count > 0 ? g.Js[0].H : IntPtr.Zero; string pr = g.Parse, ex = g.Exe, au = g.Aumid;
      Fila.Por(() => { ImageSource s = null; if (!string.IsNullOrEmpty(pr)) s = Sh.Imagem(pr, IntPtr.Zero, 48, false); if (s == null && !string.IsNullOrEmpty(au)) s = Sh.Imagem("shell:AppsFolder\\" + au, IntPtr.Zero, 48, false); if (s == null && j != IntPtr.Zero) s = Jans.Icone(j); if (s == null && ex != "") s = Sh.Imagem(ex, IntPtr.Zero, 48, false); if (s != null) Dispatcher.BeginInvoke((Action)(() => g.Img.Source = s)); });
    }
    void Clique(Grupo g) {
      Painel.FecharTodos(); if (previa != null) previa.Sumir(); if (Keyboard.Modifiers == ModifierKeys.Shift || g.Js.Count == 0) { Novo(g, Keyboard.Modifiers == (ModifierKeys.Shift | ModifierKeys.Control)); return; } var fg = Jans.GetForegroundWindow();
      if (g.Js.Count == 1) { if (g.Js[0].H == fg && !Jans.IsIconic(fg)) Jans.Minimizar(fg); else Jans.Ativar(g.Js[0].H); return; } if (Keyboard.Modifiers == ModifierKeys.Control) { int i = g.Js.FindIndex(x => x.H == fg); Jans.Ativar(g.Js[(i + 1) % g.Js.Count].H); return; } previa.Mostrar(g, g.B);
    }
    public void Numero(int n) { if (n < gs.Count) Clique(gs[n]); }
    void Novo(Grupo g, bool admin = false) { if (g.Aumid == Prog.IdArq) Prog.Arquivos(null); else Apps.Rodar(g.Parse, g.Exe, admin); }
    void MenuApp(Grupo g) {
      if (previa != null) previa.Sumir(); var m = Mn.Novo(); if (g.Aumid == Prog.IdArq) { foreach (var x in new[] { new[] { "Downloads", "shell:Downloads", "E896" }, new[] { "Documentos", "shell:Personal", "E8A5" }, new[] { "Área de Trabalho", "shell:Desktop", "E8FC" } }) { var q = x; Mn.Item(m, q[0], q[2], () => Prog.Arquivos(q[1])); } Mn.Traco(m); }
      Mn.Item(m, g.Nome ?? NomeDe(g), "E8A7", () => Novo(g)); if (g.Aumid != Prog.IdArq && File.Exists(g.Exe)) { Mn.Item(m, "Executar como administrador", "E7EF", () => Novo(g, true)); Mn.Item(m, "Abrir local do arquivo", "E838", () => Prog.Arquivos(System.IO.Path.GetDirectoryName(g.Exe))); }
      Mn.Traco(m); if (g.Fixo) Mn.Item(m, "Desafixar da barra de tarefas", "E77A", () => { g.Fixo = false; SalvarFixos(); assinatura = ""; Janelas(); }); else if (!string.IsNullOrEmpty(g.Parse)) Mn.Item(m, "Fixar na barra de tarefas", "E718", () => { g.Nome = NomeDe(g); g.Fixo = true; SalvarFixos(); }); if (g.Js.Count > 0) { var js = new List<Jan>(g.Js); if (Dados.Op("finalizar", "1") == "1" && g.Js[0].Pid != System.Diagnostics.Process.GetCurrentProcess().Id) Mn.Item(m, "Finalizar tarefa", "E71A", () => { try { System.Diagnostics.Process.GetProcessById(js[0].Pid).Kill(); } catch { throw new Falha("O Windows não deixou finalizar este programa."); } }); Mn.Item(m, js.Count == 1 ? "Fechar janela" : "Fechar todas as janelas", "E711", () => { foreach (var j in js) Jans.Fechar(j.H); }); } Mn.Mostrar(m, g.B, PlacementMode.Top);
    }
    static string NomeDe(Grupo g) { if (g.Aumid == Prog.IdArq) return "Arquivos"; var a = g.Aumid != "" ? Apps.Lista.Find(x => x.Aumid == g.Aumid) : null; if (a != null) return a.Nome; try { var d = System.Diagnostics.FileVersionInfo.GetVersionInfo(g.Exe).FileDescription; if (!string.IsNullOrWhiteSpace(d)) return d.Trim(); } catch { } return g.Exe == "" ? "Aplicativo" : System.IO.Path.GetFileNameWithoutExtension(g.Exe); }
    void MenuIniciar() {
      Painel.FecharTodos(); var m = Mn.Novo(); foreach (var x in new[] { "Aplicativos instalados|config:instalados", "Opções de energia|config:energia", "Sistema|config:sobre", "Gerenciador de Dispositivos|devmgmt.msc", "Conexões de Rede|ncpa.cpl", "Gerenciamento de Disco|diskmgmt.msc", "-", "Terminal|terminal", "Terminal (Admin)|terminal:admin", "Gerenciador de Tarefas|taskmgr.exe", "Configurações|config:inicio", "Explorador de Arquivos|arq", "Executar|executar" }) { if (x == "-") { Mn.Traco(m); continue; } var p = x.Split('|'); Mn.Item(m, p[0], null, () => Prog.Comando(p[1])); }
      Mn.Traco(m); var d = Mn.Item(m, "Desligar ou sair", null, null); Prog.MenuEnergia(d); Mn.Item(m, "Área de Trabalho", null, Prog.AreaTrabalho); Mn.Mostrar(m, btIniciar, PlacementMode.Top);
    }
    void MenuBarra() {
      var m = Mn.Novo(); Mn.Item(m, "Gerenciador de Tarefas", "E9D9", () => Sh.Abrir("taskmgr.exe")); Mn.Item(m, "Configurações da barra de tarefas", "E713", () => Dados.Config("interface")); Mn.Traco(m); var a = Mn.Item(m, "Aparência", "E771", null); Action re = () => Prog.Sair(77); bool esq = Dados.Op("alinhar", "centro") == "esquerda", bu = Dados.Op("busca", "1") == "1", vi = Dados.Op("visao", "1") == "1"; Mn.Item(a, "Ícones no centro", null, () => { Dados.Por("alinhar", "centro"); re(); }, true, null, !esq); Mn.Item(a, "Ícones à esquerda", null, () => { Dados.Por("alinhar", "esquerda"); re(); }, true, null, esq); Mn.Traco(a); Mn.Item(a, "Caixa de pesquisa", null, () => { Dados.Por("busca", bu ? 0 : 1); re(); }, true, null, bu); Mn.Item(a, "Visão de tarefas", null, () => { Dados.Por("visao", vi ? 0 : 1); re(); }, true, null, vi);
      Mn.Traco(m); Mn.Item(m, "Voltar para a barra do Windows", "E7A7", Prog.VoltarOriginal); m.HorizontalOffset = Mouse.GetPosition(this).X; Mn.Mostrar(m, this, PlacementMode.Top);
    }
  }

  // Prévia das janelas ao passar o mouse, desenhada pelo próprio Windows.
  class Previa : Window {
    [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr d, IntPtr s, out IntPtr t);
    [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr t);
    [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr t, ref PROP p);
    [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr t, out PONTO s);
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct PROP { public int f; public RECT d, s; public byte op; public int vis, so; }
    readonly List<IntPtr> ts = new List<IntPtr>(); readonly DispatcherTimer abre = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(420) }, fecha = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(280) }; Grupo g; FrameworkElement alvo; IntPtr h;
    public Previa() {
      WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; ShowActivated = false; SizeToContent = SizeToContent.WidthAndHeight; FlowDirection = Tx.Fluxo; FontFamily = new FontFamily(Tx.Fonte.Replace("Variable Text", "Variable Text")); SetResourceReference(BackgroundProperty, "Painel"); WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, GlassFrameThickness = new Thickness(1), ResizeBorderThickness = new Thickness(0), UseAeroCaptionButtons = false }); SourceInitialized += (o, e) => { h = new WindowInteropHelper(this).Handle; Win.SetWindowLong(h, -20, Win.GetWindowLong(h, -20) | 0x8000080); int c = 2; try { Win.DwmSetWindowAttribute(h, 33, ref c, 4); } catch { } };
      abre.Tick += (o, e) => { abre.Stop(); if (alvo != null && alvo.IsMouseOver) Mostrar(g, alvo); }; fecha.Tick += (o, e) => { fecha.Stop(); if (!IsMouseOver && (alvo == null || !alvo.IsMouseOver)) Sumir(); }; MouseLeave += (o, e) => { fecha.Stop(); fecha.Start(); }; MouseEnter += (o, e) => fecha.Stop();
    }
    public void Pedir(Grupo a, FrameworkElement b) { g = a; alvo = b; fecha.Stop(); abre.Stop(); foreach (var p in Painel.Todos) if (p.IsVisible) return; if (IsVisible) Mostrar(a, b); else abre.Start(); }
    public void Largar() { abre.Stop(); fecha.Stop(); fecha.Start(); }
    void Soltar() { foreach (var t in ts) DwmUnregisterThumbnail(t); ts.Clear(); }
    public void Sumir() { abre.Stop(); Soltar(); if (IsVisible) Hide(); }
    public void Mostrar(Grupo a, FrameworkElement b) {
      g = a; alvo = b; Soltar(); if (a.Js.Count == 0) { Content = Fab.Em(Fab.Linha(a.Nome ?? "", 12), 10, 6, 10, 7); } else {
        var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6) }; var ar = new List<KeyValuePair<Jan, Border>>(); foreach (var j in a.Js) { var x = j; if (s.Children.Count >= 7) break; var c = new Grid { Width = 208 }; c.RowDefinitions.Add(new RowDefinition { Height = new GridLength(32) }); c.RowDefinitions.Add(new RowDefinition { Height = new GridLength(122) }); var d = new DockPanel { Margin = new Thickness(8, 0, 2, 0) }; d.Children.Add(Fab.Doca(Fab.Leve(Ui.Icone("E711", 10), () => { Jans.Fechar(x.H); Sumir(); }, 28, 26, "Fechar " + x.Titulo), Dock.Right)); d.Children.Add(Fab.Em(Fab.Img(a.Img.Source, 16), 0, 0, 8)); d.Children.Add(Fab.Linha(j.Titulo, 12)); c.Children.Add(d); var v = new Border { Margin = new Thickness(8, 2, 8, 8) }; Grid.SetRow(v, 1); c.Children.Add(v); var k = Fab.Leve(c, () => { Sumir(); Jans.Ativar(x.H); }); k.MouseRightButtonUp += (o, e) => { e.Handled = true; }; k.PreviewMouseDown += (o, e) => { if (e.ChangedButton == MouseButton.Middle) { Jans.Fechar(x.H); Sumir(); } }; s.Children.Add(k); ar.Add(new KeyValuePair<Jan, Border>(j, v)); } Content = s;
        Dispatcher.BeginInvoke((Action)(() => { if (!IsVisible) return; double dpi = PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11; foreach (var k in ar) { IntPtr t; if (DwmRegisterThumbnail(h, k.Key.H, out t) != 0) continue; ts.Add(t); PONTO tm; if (DwmQueryThumbnailSourceSize(t, out tm) != 0 || tm.X == 0 || tm.Y == 0) continue; var p = k.Value.TranslatePoint(new Point(), this); if (Tx.Direita) p.X = ActualWidth - p.X - k.Value.ActualWidth; double w = k.Value.ActualWidth, al = k.Value.ActualHeight, f = Math.Min(w / tm.X, al / tm.Y), lw = tm.X * f, lh = tm.Y * f, x0 = p.X + (w - lw) / 2, y0 = p.Y + (al - lh) / 2; var pr = new PROP { f = 1 | 4 | 8, d = new RECT { L = (int)(x0 * dpi), T = (int)(y0 * dpi), R = (int)((x0 + lw) * dpi), B = (int)((y0 + lh) * dpi) }, op = 255, vis = 1 }; DwmUpdateThumbnailProperties(t, ref pr); } }), DispatcherPriority.Loaded);
      }
      if (!IsVisible) { Left = -9999; Show(); } UpdateLayout(); var q = b.TranslatePoint(new Point(b.ActualWidth / 2, 0), Barra.Eu); Left = Math.Max(8, Math.Min(Telas.L - ActualWidth - 8, (Tx.Direita ? Barra.Eu.ActualWidth - q.X : q.X) - ActualWidth / 2)); Top = Telas.A - Barra.Alt - ActualHeight - 10;
    }
  }
}
