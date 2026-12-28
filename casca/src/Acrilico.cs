using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Config {
  // Translucidez feita aqui mesmo: desfoca o que está atrás e troca a luminosidade pela da tinta do Windows.
  // O efeito pronto do DWM fica cinza em janelas sem borda, por isso não é usado.
  static class Acrilico {
    const int D = 8;
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleBitmap(IntPtr d, int w, int h);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr d);
    [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr d, int m);
    [DllImport("gdi32.dll")] static extern bool StretchBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, int sw, int sh, int r);

    public static bool Ligado { get { return Dados.Op("transp", "1") == "1" && Reg.Num(@"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1) == 1 && !SystemParameters.HighContrast; } }

    static BitmapSource Tratar(BitmapSource s, bool barra) {
      var f = new FormatConvertedBitmap(s, PixelFormats.Bgr32, null, 0); int w = f.PixelWidth, h = f.PixelHeight; var p = new byte[w * h * 4]; f.CopyPixels(p, w * 4, 0); for (int i = 0; i < 3; i++) { Desfocar(p, w, h, 4, true); Desfocar(p, w, h, 4, false); }
      double lt = Ui.Escuro ? (barra ? 32 : 44) : (barra ? 238 : 248), op = Ui.Escuro ? .96 : .9, tinta = barra ? 0 : Ui.Escuro ? .55 : .3;
      for (int i = 0; i < p.Length; i += 4) {
        double b = p[i], g = p[i + 1], r = p[i + 2], l = .3 * r + .59 * g + .11 * b, l2 = l + (lt - l) * op, d = l2 - l; r += d; g += d; b += d; double n = Math.Min(r, Math.Min(g, b)), x = Math.Max(r, Math.Max(g, b));
        if (n < 0) { double k = l2 / (l2 - n); r = l2 + (r - l2) * k; g = l2 + (g - l2) * k; b = l2 + (b - l2) * k; } if (x > 255) { double k = (255 - l2) / (x - l2); r = l2 + (r - l2) * k; g = l2 + (g - l2) * k; b = l2 + (b - l2) * k; }
        p[i] = (byte)(b + (lt - b) * tinta); p[i + 1] = (byte)(g + (lt - g) * tinta); p[i + 2] = (byte)(r + (lt - r) * tinta);
      }
      var o = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, p, w * 4); o.Freeze(); return o;
    }
    static void Desfocar(byte[] p, int w, int h, int r, bool horiz) {
      int n = horiz ? w : h, m = horiz ? h : w, passo = horiz ? 4 : w * 4, linha = horiz ? w * 4 : 4, q = 2 * r + 1; var t = new byte[n];
      for (int j = 0; j < m; j++) for (int c = 0; c < 3; c++) { int b = j * linha + c, s = 0; for (int i = -r; i <= r; i++) s += p[b + Math.Max(0, Math.Min(n - 1, i)) * passo]; for (int i = 0; i < n; i++) { t[i] = (byte)(s / q); s += p[b + Math.Min(n - 1, i + r + 1) * passo] - p[b + Math.Max(0, i - r) * passo]; } for (int i = 0; i < n; i++) p[b + i * passo] = t[i]; }
    }

    // O que está na tela agora, para os painéis que abrem por cima das janelas.
    public static BitmapSource Tela() {
      if (!Ligado) return null; int w = Win.GetSystemMetrics(0), h = Win.GetSystemMetrics(1), lw = Math.Max(8, w / D), lh = Math.Max(8, h / D); IntPtr tela = GetDC(IntPtr.Zero), dc = IntPtr.Zero, bm = IntPtr.Zero;
      try { dc = CreateCompatibleDC(tela); bm = CreateCompatibleBitmap(tela, lw, lh); var v = SelectObject(dc, bm); SetStretchBltMode(dc, 4); bool ok = StretchBlt(dc, 0, 0, lw, lh, tela, 0, 0, w, h, 0xCC0020); SelectObject(dc, v); return ok ? Tratar(Imaging.CreateBitmapSourceFromHBitmap(bm, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()), false) : null; }
      catch (Exception e) { Dados.Erro(e); return null; } finally { if (bm != IntPtr.Zero) DeleteObject(bm); if (dc != IntPtr.Zero) DeleteDC(dc); ReleaseDC(IntPtr.Zero, tela); }
    }

    static string chave; static BitmapSource parede;
    static string Arquivo() { string f = Reg.Texto(@"HKCU\Control Panel\Desktop", "WallPaper"), t = Environment.ExpandEnvironmentVariables(@"%APPDATA%\Microsoft\Windows\Themes\TranscodedWallpaper"); return f == "" ? "" : File.Exists(t) ? t : File.Exists(f) ? f : ""; }
    // Papel de parede, para a barra. Devolve null se nada mudou desde a última vez.
    public static BitmapSource Parede(bool forcar) {
      string f = Arquivo(), e = Reg.Texto(@"HKCU\Control Panel\Desktop", "WallpaperStyle", "10"), cor = Reg.Texto(@"HKCU\Control Panel\Colors", "Background", "0 0 0"); int w = Win.GetSystemMetrics(0) / D, h = Win.GetSystemMetrics(1) / D;
      string k = f + "|" + (f == "" ? 0 : File.GetLastWriteTimeUtc(f).Ticks) + "|" + e + cor + w + "x" + h + Ui.Escuro; if (k == chave && !forcar) return null; if (k == chave && parede != null) return parede;
      Color c = Colors.Black; try { var q = cor.Split(' '); c = Color.FromRgb(byte.Parse(q[0]), byte.Parse(q[1]), byte.Parse(q[2])); } catch { }
      var v = new DrawingVisual(); using (var g = v.RenderOpen()) {
        g.DrawRectangle(new SolidColorBrush(c), null, new Rect(0, 0, w, h));
        if (f != "") using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) {
          var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; b.DecodePixelWidth = w * 2; b.StreamSource = s; b.EndInit();
          double iw = b.PixelWidth, ih = b.PixelHeight, z = e == "2" ? 0 : e == "6" || e == "0" ? Math.Min(w / iw, h / ih) : Math.Max(w / iw, h / ih); double lw = z == 0 ? w : iw * z, lh = z == 0 ? h : ih * z; g.PushClip(new RectangleGeometry(new Rect(0, 0, w, h))); g.DrawImage(b, new Rect((w - lw) / 2, (h - lh) / 2, lw, lh));
        }
      }
      var o = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); o.Render(v); parede = Tratar(o, true); chave = k; return parede;
    }

    // Mostra na janela o pedaço da imagem que fica atrás dela.
    public static void Aplicar(Window w, BitmapSource m) {
      if (m == null) { w.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "Painel"); return; } double sw = Telas.L, sh = Telas.A, wi = w.ActualWidth > 0 ? w.ActualWidth : w.Width, he = w.ActualHeight > 0 ? w.ActualHeight : w.Height; if (double.IsNaN(wi) || double.IsNaN(he) || double.IsNaN(w.Left) || double.IsNaN(w.Top)) return;
      var b = new ImageBrush(m) { Stretch = Stretch.Fill, ViewboxUnits = BrushMappingMode.RelativeToBoundingBox, Viewbox = new Rect(w.Left / sw, w.Top / sh, wi / sw, he / sh) }; if (Tx.Direita) b.RelativeTransform = new ScaleTransform(-1, 1, .5, .5); RenderOptions.SetBitmapScalingMode(b, BitmapScalingMode.HighQuality); b.Freeze(); w.Background = b;
    }
  }
}
