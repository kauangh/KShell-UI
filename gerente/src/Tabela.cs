using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Config {
  class Col { public string Id, Nome, Topo = ""; public double Larg, Enc, CalorTopo = -1; public double W { get { return Larg - Enc; } } public bool Dir, Vis = true, Calor; public Col(string id, string nome, double l, bool dir = false, bool vis = true, bool calor = false) { Id = id; Nome = nome; Larg = l; Dir = dir; Vis = vis; Calor = calor; } }
  class Lin { public string Chave; public string[] T; public double[] C; public ImageSource Ic; public string Glifo; public int Nivel; public bool Tem, Aberto, Grupo, Folha, Pausa, Apagada; public object Dado; }

  // Tabela desenhada direto na tela: só as linhas visíveis custam alguma coisa, por isso atualiza sem pesar.
  class Tabela : Grid {
    public readonly List<Col> Cols; public List<Lin> Linhas = new List<Lin>(); public string Sel, Ordem; public bool Desc; public double AltCab = 32, AltLin = 32; public readonly string Id;
    public event Action<Lin> Duplo; public event Action<Lin> Alternou; public event Action Escolheu, Ordenou; public event Action<Lin> Menu; public event Action Apagar;
    readonly Tela tela; readonly ScrollBar v = new ScrollBar { Orientation = Orientation.Vertical }, h = new ScrollBar { Orientation = Orientation.Horizontal };
    public Tabela(string id, List<Col> cols, string ordem, bool desc) {
      Id = id; Cols = cols; Ordem = ordem; Desc = desc; Ler(); RowDefinitions.Add(new RowDefinition()); RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); ColumnDefinitions.Add(new ColumnDefinition()); ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
      h.Style = Deitada(); FlowDirection = FlowDirection.LeftToRight; tela = new Tela(this); Children.Add(tela); SetColumn(v, 1); Children.Add(v); SetRow(h, 1); Children.Add(h); v.ValueChanged += (o, e) => tela.InvalidateVisual(); h.ValueChanged += (o, e) => tela.InvalidateVisual(); tela.SizeChanged += (o, e) => Medir(); Ui.TemaMudou += () => { tela.Limpar(); tela.InvalidateVisual(); };
    }
    static Style Deitada() { return (Style)System.Windows.Markup.XamlReader.Parse("<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'><Setter Property='ContextMenu' Value='{x:Null}'/><Setter Property='Height' Value='12'/><Setter Property='MinHeight' Value='12'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Grid Background='Transparent'><Track x:Name='PART_Track' Orientation='Horizontal'><Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageLeftCommand' Opacity='0' Focusable='False'/></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageRightCommand' Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Grid Background='Transparent'><Border x:Name='t' Height='2' CornerRadius='3' Background='{DynamicResource Rolagem}' VerticalAlignment='Bottom' Margin='2,0,2,4'/></Grid><ControlTemplate.Triggers><DataTrigger Binding='{Binding IsMouseOver, RelativeSource={RelativeSource AncestorType=ScrollBar}}' Value='True'><Setter TargetName='t' Property='Height' Value='6'/><Setter TargetName='t' Property='Margin' Value='2,0,2,2'/></DataTrigger></ControlTemplate.Triggers></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>"); }
    public Lin Atual { get { return Sel == null ? null : Linhas.Find(x => x.Chave == Sel); } }
    double Soma() { double s = 0; foreach (var c in Cols) if (c.Vis) s += c.W; return s; }
    void Medir() {
      double vis = Math.Max(0, tela.ActualHeight - AltCab), t = Linhas.Count * AltLin; v.Maximum = Math.Max(0, t - vis); v.ViewportSize = vis; v.LargeChange = vis; v.SmallChange = AltLin; v.Visibility = t > vis + 1 ? Visibility.Visible : Visibility.Collapsed; if (v.Value > v.Maximum) v.Value = v.Maximum;
      // Em janela estreita a primeira coluna cede espaço, para os números continuarem à vista.
      var pri = Cols[0]; pri.Enc = 0; if (tela.ActualWidth > 0) pri.Enc = Math.Max(0, Math.Min(pri.Larg - Math.Min(pri.Larg, 190), Soma() - tela.ActualWidth));
      double w = Soma(), a = tela.ActualWidth; h.Maximum = Math.Max(0, w - a); h.ViewportSize = a; h.LargeChange = a; h.SmallChange = 40; h.Visibility = w > a + 1 && a > 0 ? Visibility.Visible : Visibility.Collapsed; if (h.Value > h.Maximum) h.Value = h.Maximum; tela.InvalidateVisual();
    }
    public void Por(List<Lin> l) { Linhas = l; if (Sel != null && Atual == null) { Sel = null; if (Escolheu != null) Escolheu(); } Medir(); }
    public void Focar() { tela.Focus(); }
    public void Escolher(string k, bool ver) { bool m = k != Sel; Sel = k; if (ver && k != null) { int i = Linhas.FindIndex(x => x.Chave == k); if (i >= 0) { double y = i * AltLin, vis = Math.Max(AltLin, tela.ActualHeight - AltCab); if (y < v.Value) v.Value = y; else if (y + AltLin > v.Value + vis) v.Value = y + AltLin - vis; } } tela.InvalidateVisual(); if (m && Escolheu != null) Escolheu(); }
    void Ler() { foreach (var p in Casca.Op("tm_cols_" + Id, "").Split(';')) { var q = p.Split(','); if (q.Length != 3) continue; var c = Cols.Find(x => x.Id == q[0]); double w; if (c == null || !double.TryParse(q[1], NumberStyles.Float, CultureInfo.InvariantCulture, out w)) continue; c.Larg = Math.Max(40, w); c.Vis = q[2] == "1"; } }
    void Guardar() { var s = ""; foreach (var c in Cols) s += c.Id + "," + c.Larg.ToString("0", CultureInfo.InvariantCulture) + "," + (c.Vis ? 1 : 0) + ";"; Casca.Por("tm_cols_" + Id, s); }
    void MenuCols() { var m = Mn.Novo(); for (int i = 1; i < Cols.Count; i++) { var c = Cols[i]; Mn.Item(m, c.Nome, null, () => { c.Vis = !c.Vis; Guardar(); Medir(); }, true, null, c.Vis); } Mn.Mostrar(m, this); }

    class Tela : FrameworkElement {
      readonly Tabela t; int sobre = -1, cabSobre = -1, puxa = -1; double xPuxa, lPuxa; string digitou = ""; DateTime quando; readonly Dictionary<string, FormattedText> textos = new Dictionary<string, FormattedText>(); Typeface normal, forte, icones;
      public Tela(Tabela t) { this.t = t; Focusable = true; FocusVisualStyle = null; ClipToBounds = true; UseLayoutRounding = true; }
      public void Limpar() { textos.Clear(); normal = null; }
      Brush B(string k) { return (Brush)Application.Current.Resources[k]; }
      FormattedText F(string s, double tam, string cor, bool fo, double max, bool gl = false) {
        if (max < 4) max = 4; string k = s + "\u0001" + tam + cor + (fo ? "f" : "") + (gl ? "g" : "") + (int)max; FormattedText r; if (textos.TryGetValue(k, out r)) return r; if (textos.Count > 1200) textos.Clear();
        if (normal == null) { var ff = new FontFamily(Tx.Fonte); normal = new Typeface(ff, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal); forte = new Typeface(ff, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal); icones = new Typeface(new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal); }
        r = new FormattedText(s, Tx.Cultura, Tx.Direita && !gl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, gl ? icones : fo ? forte : normal, tam, B(cor), VisualTreeHelper.GetDpi(this).PixelsPerDip) { MaxTextWidth = max, MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis }; if (Tx.Direita && !gl) r.TextAlignment = TextAlignment.Right; return textos[k] = r;
      }
      void Texto(DrawingContext d, string s, double x, double y, double w, double alt, bool dir, double tam, string cor, bool fo = false) { if (string.IsNullOrEmpty(s) || w < 6) return; var f = F(s, tam, cor, fo, w); double lx = dir ? x + Math.Max(0, w - f.WidthIncludingTrailingWhitespace) : x; if (Tx.Direita) lx = dir ? x : x; d.DrawText(f, new Point(lx, y + (alt - f.Height) / 2)); }
      // Quanto mais usa, mais forte a cor.
      Brush Calor(double c) { if (c < 0) return null; var a = ((SolidColorBrush)B("Azul")).Color; double o = c <= .001 ? .05 : .10 + .50 * Math.Min(1, Math.Pow(c, .6)); var b = new SolidColorBrush(Color.FromArgb((byte)(o * 255), a.R, a.G, a.B)); b.Freeze(); return b; }
      protected override void OnRender(DrawingContext d) {
        double W = ActualWidth, H = ActualHeight, x0 = -t.h.Value, y0 = t.AltCab - t.v.Value; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, W, H)); var risco = new Pen(B("Risco"), 1); risco.Freeze();
        d.PushClip(new RectangleGeometry(new Rect(0, t.AltCab, W, Math.Max(0, H - t.AltCab)))); int a = Math.Max(0, (int)(t.v.Value / t.AltLin)), b = Math.Min(t.Linhas.Count - 1, (int)((t.v.Value + H - t.AltCab) / t.AltLin));
        for (int i = a; i <= b; i++) {
          var l = t.Linhas[i]; double y = y0 + i * t.AltLin, x = x0; if (l.Grupo) { Texto(d, l.T[0], x + 16, y, 500, t.AltLin, false, 14, "Tinta", true); continue; } if (l.Apagada) d.PushOpacity(.5);
          for (int k = 0; k < t.Cols.Count; k++) {
            var c = t.Cols[k]; if (!c.Vis) continue; if (x + c.W < 0 || x > W) { x += c.W; continue; } if (l.C != null && c.Calor && l.C[k] >= 0) d.DrawRectangle(Calor(l.C[k]), null, new Rect(x + .5, y, Math.Max(0, c.W - 1), t.AltLin));
            if (k == 0) { double p = x + 12 + l.Nivel * 22; bool arv = t.Alternou != null; if (l.Tem) { var g = F(l.Aberto ? "\uE70D" : "\uE76C", 9, "Tinta2", false, 20, true); d.DrawText(g, new Point(p + 2, y + (t.AltLin - g.Height) / 2)); } if (arv) p += 20; if (l.Ic != null) d.DrawImage(l.Ic, new Rect(p, y + (t.AltLin - 16) / 2, 16, 16)); else if (l.Glifo != null) { var g = F(((char)Convert.ToInt32(l.Glifo, 16)).ToString(), 14, "Tinta2", false, 20, true); d.DrawText(g, new Point(p + 1, y + (t.AltLin - g.Height) / 2)); } p += 26; Texto(d, l.T[0], p, y, x + c.W - p - 8, t.AltLin, false, 12, "Tinta"); }
            else { double p = x + 8, w = c.W - 16; if (c.Id == "estado" && (l.Folha || l.Pausa)) { var g = F(l.Pausa ? "\uE769" : "\uE8BE", 12, l.Pausa ? "Tinta2" : "TintaAzul", false, 20, true); d.DrawText(g, new Point(p, y + (t.AltLin - g.Height) / 2)); p += 20; w -= 20; } Texto(d, l.T[k], p, y, w, t.AltLin, c.Dir, 12, l.T[k] != null && c.Id == "estado" ? "Tinta2" : "Tinta"); } x += c.W;
          }
          if (l.Apagada) d.Pop(); double lw = Math.Min(W, t.Soma()); if (l.Chave == t.Sel) { d.DrawRectangle(B("SelHover"), null, new Rect(0, y, W, t.AltLin)); d.DrawRoundedRectangle(B("Azul"), null, new Rect(1, y + 8, 3, t.AltLin - 16), 1.5, 1.5); } else if (i == sobre) d.DrawRectangle(B("MenuHover"), null, new Rect(0, y, W, t.AltLin));
        }
        d.Pop(); double cx = x0; for (int k = 0; k < t.Cols.Count; k++) {
          var c = t.Cols[k]; if (!c.Vis) continue; var r = new Rect(cx, 0, c.W, t.AltCab); if (c.CalorTopo >= 0) d.DrawRectangle(Calor(c.CalorTopo), null, new Rect(cx + .5, 0, Math.Max(0, c.W - 1), t.AltCab)); if (k == cabSobre && puxa < 0) d.DrawRectangle(B("MenuHover"), null, r); double rec = k == 0 ? 16 : 8, w = c.W - rec - 8;
          if (c.Topo != "") { Texto(d, c.Topo, cx + rec, 8, w, 20, c.Dir, 15, "Tinta"); Texto(d, c.Nome, cx + rec, 30, w, 18, c.Dir, 12, "Tinta2"); } else Texto(d, c.Nome, cx + rec, t.AltCab > 40 ? 30 : 0, w, t.AltCab > 40 ? 18 : t.AltCab, c.Dir, 12, "Tinta2");
          if (c.Id == t.Ordem) { var g = F(t.Desc ? "\uE70D" : "\uE70E", 8, "Tinta2", false, 12, true); d.DrawText(g, new Point(cx + c.W / 2 - 4, 1)); } cx += c.W; d.DrawLine(risco, new Point(cx - .5, 0), new Point(cx - .5, t.AltCab));
        } d.DrawLine(risco, new Point(0, t.AltCab - .5), new Point(W, t.AltCab - .5));
      }
      int ColEm(double x, out bool borda, out double ini) { double p = -t.h.Value; borda = false; ini = 0; for (int k = 0; k < t.Cols.Count; k++) { var c = t.Cols[k]; if (!c.Vis) continue; if (Math.Abs(x - p - c.W) < 5) { borda = true; ini = p; return k; } if (x >= p && x < p + c.W) { ini = p; return k; } p += c.W; } return -1; }
      int LinEm(double y) { if (y < t.AltCab) return -1; int i = (int)((y - t.AltCab + t.v.Value) / t.AltLin); return i < t.Linhas.Count ? i : -1; }
      protected override void OnMouseMove(MouseEventArgs e) { var p = e.GetPosition(this); if (puxa >= 0) { t.Cols[puxa].Larg = Math.Max(puxa == 0 ? 120 : 44, lPuxa + p.X - xPuxa); t.Medir(); return; } bool b; double z; int c = p.Y < t.AltCab ? ColEm(p.X, out b, out z) : Zero(out b); Cursor = b ? Cursors.SizeWE : null; int l = LinEm(p.Y); if (c != cabSobre || l != sobre) { cabSobre = c; sobre = l; InvalidateVisual(); } }
      static int Zero(out bool b) { b = false; return -1; }
      protected override void OnMouseLeave(MouseEventArgs e) { if (puxa < 0) { sobre = cabSobre = -1; InvalidateVisual(); } }
      protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) {
        Focus(); var p = e.GetPosition(this); e.Handled = true; if (p.Y < t.AltCab) { bool b; double z; int c = ColEm(p.X, out b, out z); if (c < 0) return; if (b) { puxa = c; xPuxa = p.X; lPuxa = t.Cols[c].W; CaptureMouse(); return; } var k = t.Cols[c]; if (t.Ordem == k.Id) t.Desc = !t.Desc; else { t.Ordem = k.Id; t.Desc = k.Dir; } if (t.Ordenou != null) t.Ordenou(); return; }
        int i = LinEm(p.Y); if (i < 0 || t.Linhas[i].Grupo) { t.Escolher(null, false); return; } var l = t.Linhas[i]; double sx = 12 + l.Nivel * 22 - t.h.Value; if (l.Tem && p.X >= sx - 4 && p.X < sx + 20) { t.Escolher(l.Chave, false); if (t.Alternou != null) t.Alternou(l); return; } t.Escolher(l.Chave, false); if (e.ClickCount == 2) { if (l.Tem && t.Alternou != null) t.Alternou(l); else if (t.Duplo != null) t.Duplo(l); }
      }
      protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (puxa >= 0) { puxa = -1; ReleaseMouseCapture(); t.Guardar(); InvalidateVisual(); } }
      protected override void OnMouseRightButtonUp(MouseButtonEventArgs e) { Focus(); e.Handled = true; var p = e.GetPosition(this); if (p.Y < t.AltCab) { t.MenuCols(); return; } int i = LinEm(p.Y); if (i < 0 || t.Linhas[i].Grupo) return; t.Escolher(t.Linhas[i].Chave, false); if (t.Menu != null) t.Menu(t.Linhas[i]); }
      protected override void OnMouseWheel(MouseWheelEventArgs e) { e.Handled = true; if (Keyboard.Modifiers == ModifierKeys.Shift) t.h.Value -= e.Delta; else t.v.Value = Math.Max(0, Math.Min(t.v.Maximum, t.v.Value - e.Delta / 120.0 * t.AltLin * 3)); }
      protected override void OnKeyDown(KeyEventArgs e) {
        if (Keyboard.Modifiers != ModifierKeys.None) return; int i = t.Linhas.FindIndex(x => x.Chave == t.Sel), pag = Math.Max(1, (int)((ActualHeight - t.AltCab) / t.AltLin) - 1), n = t.Linhas.Count; if (n == 0) return; Action<int, int> ir = (k, pa) => { k = Math.Max(0, Math.Min(n - 1, k)); while (k >= 0 && k < n && t.Linhas[k].Grupo) k += pa; if (k < 0) for (k = 0; k < n && t.Linhas[k].Grupo; k++) { } if (k < n) t.Escolher(t.Linhas[k].Chave, true); }; var l = t.Atual; e.Handled = true;
        switch (e.Key) { case Key.Down: ir(i + 1, 1); break; case Key.Up: ir(i < 0 ? 0 : i - 1, -1); break; case Key.PageDown: ir(i + pag, 1); break; case Key.PageUp: ir(i - pag, -1); break; case Key.Home: ir(0, 1); break; case Key.End: ir(n - 1, -1); break;
          case Key.Right: if (l != null && l.Tem && !l.Aberto && t.Alternou != null) t.Alternou(l); break; case Key.Left: if (l != null && l.Tem && l.Aberto && t.Alternou != null) t.Alternou(l); break; case Key.Enter: if (l != null && t.Duplo != null) t.Duplo(l); break; case Key.Delete: if (t.Apagar != null) t.Apagar(); break; case Key.Apps: if (l != null && t.Menu != null) t.Menu(l); break; default: e.Handled = false; break; }
      }
      // Digitar leva à linha que começa com aquelas letras.
      protected override void OnTextInput(TextCompositionEventArgs e) { if (string.IsNullOrEmpty(e.Text) || char.IsControl(e.Text[0])) return; if ((DateTime.Now - quando).TotalMilliseconds > 900) digitou = ""; quando = DateTime.Now; digitou += e.Text; bool igual = digitou.Trim(digitou[0]) == ""; string q = igual ? digitou.Substring(0, 1) : digitou; int n = t.Linhas.Count, i0 = t.Linhas.FindIndex(x => x.Chave == t.Sel); for (int k = igual ? 1 : 0; k <= n; k++) { if (n == 0) return; var l = t.Linhas[(Math.Max(0, i0) + k) % n]; if (!l.Grupo && l.T[0].StartsWith(q, StringComparison.CurrentCultureIgnoreCase)) { t.Escolher(l.Chave, true); break; } } e.Handled = true; }
    }
  }

  // Gráfico de 60 pontos, do mais antigo à esquerda para o atual à direita.
  class Grafico : FrameworkElement {
    public readonly List<double> A = new List<double>(), B2 = new List<double>(); public double Max = 100; public Color Cor; public bool Grade = true, Fina;
    public Grafico(Color c) { Cor = c; ClipToBounds = true; FlowDirection = FlowDirection.LeftToRight; }
    public void Por(List<double> a, List<double> b, double max) { A.Clear(); A.AddRange(a); B2.Clear(); if (b != null) B2.AddRange(b); Max = max <= 0 ? 1 : max; InvalidateVisual(); }
    static readonly Dictionary<Color, Brush> br = new Dictionary<Color, Brush>(); static Brush S(Color c) { Brush b; if (br.TryGetValue(c, out b)) return b; b = new SolidColorBrush(c); b.Freeze(); return br[c] = b; }
    void Linha(DrawingContext d, List<double> v, double w, double h, bool cheia, bool tracos) {
      if (v.Count < 2) return; double p = w / 59, x = w - (v.Count - 1) * p; var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(x, h - v[0] / Max * h), false, false); for (int i = 1; i < v.Count; i++) c.LineTo(new Point(x + i * p, h - Math.Min(1, v[i] / Max) * h), true, true); } g.Freeze();
      if (cheia) { var k = new StreamGeometry(); using (var c = k.Open()) { c.BeginFigure(new Point(x, h), true, true); for (int i = 0; i < v.Count; i++) c.LineTo(new Point(x + i * p, h - Math.Min(1, v[i] / Max) * h), false, false); c.LineTo(new Point(w, h), false, false); } k.Freeze(); d.DrawGeometry(S(Color.FromArgb(56, Cor.R, Cor.G, Cor.B)), null, k); }
      var pe = new Pen(S(Cor), Fina ? 1 : 1.4) { LineJoin = PenLineJoin.Round }; if (tracos) pe.DashStyle = new DashStyle(new double[] { 3, 2 }, 0); pe.Freeze(); d.DrawGeometry(null, pe, g);
    }
    protected override void OnRender(DrawingContext d) {
      double w = ActualWidth, h = ActualHeight; if (w < 4 || h < 4) return; var borda = new Pen(S(Color.FromArgb(150, Cor.R, Cor.G, Cor.B)), 1); borda.Freeze(); d.DrawRectangle(S(Color.FromArgb(10, Cor.R, Cor.G, Cor.B)), null, new Rect(0, 0, w, h));
      if (Grade) { var g = new Pen(S(Color.FromArgb(38, Cor.R, Cor.G, Cor.B)), 1); g.Freeze(); for (int i = 1; i < 10; i++) { double y = Math.Round(h * i / 10) + .5; d.DrawLine(g, new Point(0, y), new Point(w, y)); } for (int i = 1; i < 20; i++) { double x = Math.Round(w * i / 20) + .5; d.DrawLine(g, new Point(x, 0), new Point(x, h)); } }
      Linha(d, A, w, h, true, false); Linha(d, B2, w, h, false, true); d.DrawRectangle(null, borda, new Rect(.5, .5, w - 1, h - 1));
    }
  }
}
