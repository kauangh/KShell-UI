using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;

namespace Config {
  static class Mn {
    public static ContextMenu Novo() { return new ContextMenu(); }
    public static MenuItem Item(ItemsControl m, string t, string ic, Action a, bool on = true, string atalho = null, bool marcado = false) { var i = new MenuItem { Header = t, IsEnabled = on, InputGestureText = atalho, IsChecked = marcado }; if (ic != null && !marcado) i.Icon = Ui.Icone(ic, 16); if (a != null) i.Click += (o, e) => { e.Handled = true; Ui.Tentar(a); }; m.Items.Add(i); return i; }
    public static void Traco(ItemsControl m) { if (m.Items.Count > 0 && !(m.Items[m.Items.Count - 1] is Separator)) m.Items.Add(new Separator()); }
    public static void Mostrar(ContextMenu m, UIElement alvo, PlacementMode onde = PlacementMode.MousePoint) { m.PlacementTarget = alvo; m.Placement = onde; m.IsOpen = true; }
  }
  static class Fab {
    public static Button Leve(object c, Action a, double w = double.NaN, double h = double.NaN, string nome = null) { var b = new Button { Style = Ui.E("Leve"), Content = c, Width = w, Height = h }; if (nome != null) Ui.AutomationNome(b, nome); b.Click += (o, e) => { e.Handled = true; Ui.Tentar(a); }; return b; }
    public static TextBlock Linha(string s, double tam = 14, string cor = "Tinta", bool forte = false) { var t = Ui.Texto(s, tam, cor, forte); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; return t; }
    public static T Em<T>(T e, double l, double t = 0, double r = 0, double b = 0) where T : FrameworkElement { e.Margin = new Thickness(l, t, r, b); return e; }
    public static T Col<T>(T e, int c) where T : UIElement { Grid.SetColumn(e, c); return e; }
    public static T Lin<T>(T e, int c) where T : UIElement { Grid.SetRow(e, c); return e; }
    public static T Doca<T>(T e, Dock d) where T : UIElement { DockPanel.SetDock(e, d); return e; }
  }
  class Caixa : Window {
    public bool Sim;
    public static bool Perguntar(string tit, object corpo, string sim, string nao = null, Func<bool> antes = null) { var c = new Caixa(tit, corpo, sim, nao ?? Tx.G("Cancelar"), antes); var d = Janela.Eu; if (d != null && d.IsVisible) { c.Owner = d; c.WindowStartupLocation = WindowStartupLocation.CenterOwner; } c.ShowDialog(); return c.Sim; }
    Caixa(string tit, object corpo, string sim, string nao, Func<bool> antes) {
      Title = tit; Width = 460; SizeToContent = SizeToContent.Height; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = Janela.Eu != null && Janela.Eu.Topmost; WindowStartupLocation = WindowStartupLocation.CenterScreen; FlowDirection = Tx.Fluxo; FontFamily = new FontFamily(Tx.Fonte); FontSize = 14; UseLayoutRounding = true; SetResourceReference(BackgroundProperty, "Dialogo"); SetResourceReference(ForegroundProperty, "Tinta"); WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 50, GlassFrameThickness = new Thickness(1), ResizeBorderThickness = new Thickness(0), UseAeroCaptionButtons = false });
      var s = new StackPanel(); var a = new StackPanel { Margin = new Thickness(24, 22, 24, 24) }; a.Children.Add(Fab.Em(Ui.Texto(tit, 20, "Tinta", true), 0, 0, 0, 12)); a.Children.Add(corpo is string ? Ui.Texto((string)corpo) : (UIElement)corpo); s.Children.Add(a);
      var g = new UniformGrid { Rows = 1 }; if (sim != null) { var b = Ui.Botao(sim, () => { if (antes != null && !antes()) return; Sim = true; Close(); }, true); b.IsDefault = true; g.Children.Add(Fab.Em(b, 0, 0, 4)); } var n = Ui.Botao(nao, Close); n.IsCancel = true; g.Children.Add(Fab.Em(n, sim == null ? 0 : 4)); var r = new Border { Child = g, Padding = new Thickness(24) }; r.SetResourceReference(Border.BackgroundProperty, "Janela"); s.Children.Add(r); Content = s;
      SourceInitialized += (o, e) => { var x = new WindowInteropHelper(this).Handle; int c = 2, v = Ui.Escuro ? 1 : 0; try { Win.DwmSetWindowAttribute(x, 33, ref c, 4); Win.DwmSetWindowAttribute(x, 20, ref v, 4); } catch { } }; Loaded += (o, e) => { Activate(); var f = corpo as FrameworkElement; if (f != null) f.MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.First)); };
    }
  }
}
