using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace UniversalStore
{
    public static class Ui
    {
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int t, int f);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);

        // Mesmas cores do app Configurações; as últimas linhas são só da loja.
        static readonly Dictionary<string, string[]> Cores = new Dictionary<string, string[]>
        {
            { "Janela", new[] { "#F3F3F3", "#202020" } }, { "Tinta", new[] { "#E4000000", "#FFFFFF" } }, { "Tinta2", new[] { "#9E000000", "#C5FFFFFF" } }, { "Cartao", new[] { "#B3FFFFFF", "#0DFFFFFF" } },
            { "CartaoHover", new[] { "#80F9F9F9", "#15FFFFFF" } }, { "CartaoPress", new[] { "#4DF9F9F9", "#08FFFFFF" } }, { "Borda", new[] { "#0F000000", "#1A000000" } }, { "Controle", new[] { "#B3FFFFFF", "#0FFFFFFF" } },
            { "ControleHover", new[] { "#80F9F9F9", "#15FFFFFF" } }, { "ControlePress", new[] { "#4DF9F9F9", "#08FFFFFF" } }, { "BordaControle", new[] { "#1A000000", "#18FFFFFF" } }, { "BordaForte", new[] { "#72000000", "#8BFFFFFF" } },
            { "ChaveFundo", new[] { "#06000000", "#19000000" } }, { "Cinza", new[] { "#9E000000", "#C5FFFFFF" } }, { "MenuHover", new[] { "#09000000", "#0FFFFFFF" } }, { "MenuSel", new[] { "#0C000000", "#12FFFFFF" } },
            { "Flutuante", new[] { "#F9F9F9", "#2C2C2C" } }, { "BordaFlut", new[] { "#1F000000", "#33000000" } }, { "Dialogo", new[] { "#FFFFFF", "#2B2B2B" } }, { "Pino", new[] { "#FFFFFF", "#454545" } }, { "Rolagem", new[] { "#72000000", "#8BFFFFFF" } }, { "Risco", new[] { "#0F000000", "#15FFFFFF" } }, { "TintaAzul", new[] { "#003E92", "#99EBFF" } },
            { "Verde", new[] { "#0F7B0F", "#6CCB5F" } }, { "Vermelho", new[] { "#C42B1C", "#FF99A4" } }, { "Aviso", new[] { "#FFF4CE", "#433519" } }, { "FundoLog", new[] { "#0A000000", "#26000000" } }, { "AzulClaro", new[] { "#0F000000", "#15FFFFFF" } }, { "TextoEtiqueta", new[] { "#9E000000", "#C5FFFFFF" } }
        };

        static Color Destaque()
        {
            try
            {
                var p = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent", "AccentPalette", null) as byte[]; int i = Escuro ? 1 : 4;
                if (p != null && p.Length >= 32) return Color.FromRgb(p[i * 4], p[i * 4 + 1], p[i * 4 + 2]);
            }
            catch { }
            return C(Escuro ? "#4CC2FF" : "#0067C0");
        }

        public static bool Escuro;
        public static event Action TemaMudou;

        public static string Hex(string nome) { return Cores[nome][Escuro ? 1 : 0]; }
        static Color C(string h) { return (Color)ColorConverter.ConvertFromString(h); }

        static bool WindowsEscuro
        {
            get { try { return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) ?? 1) == 0; } catch { return false; } }
        }

        public static void AplicarTema()
        {
            bool novo = Opcoes.Tema == "escuro" || (Opcoes.Tema != "claro" && WindowsEscuro);
            var r = Application.Current.Resources;
            var cor = Escuro == novo && r.Contains("Azul") ? ((SolidColorBrush)r["Azul"]).Color : (Color?)null;
            Escuro = novo; var az = Destaque();
            if (cor == az) return;
            foreach (var kv in Cores) { var b = new SolidColorBrush(C(kv.Value[novo ? 1 : 0])); b.Freeze(); r[kv.Key] = b; }
            var ab = new SolidColorBrush(az); ab.Freeze(); r["Azul"] = ab; r["SobreAzul"] = (0.299 * az.R + 0.587 * az.G + 0.114 * az.B) > 140 ? Brushes.Black : Brushes.White;
            foreach (Window w in Application.Current.Windows) Barra(w);
            var h = TemaMudou; if (h != null) h();
        }

        static void Barra(Window w)
        {
            try
            {
                var h = new WindowInteropHelper(w).Handle;
                if (h == IntPtr.Zero) return;
                // Sem isto os botões do Windows aparecem por baixo dos nossos no fundo translúcido.
                int est = GetWindowLong(h, -16); if ((est & 0x80000) != 0) { SetWindowLong(h, -16, est & ~0x80000); SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, 0x37); }
                int e = Escuro ? 1 : 0, mica = 2;
                if (DwmSetWindowAttribute(h, 20, ref e, 4) != 0) DwmSetWindowAttribute(h, 19, ref e, 4);
                bool ok = Sistema.Build >= 22621 && !SystemParameters.HighContrast && DwmSetWindowAttribute(h, 38, ref mica, 4) == 0;
                if (ok) { HwndSource.FromHwnd(h).CompositionTarget.BackgroundColor = Colors.Transparent; w.Background = Brushes.Transparent; } else w.SetResourceReference(Control.BackgroundProperty, "Janela");
            }
            catch { }
        }

        public static void Iniciar(Application a)
        {
            AplicarTema();
            using (var s = Res.Abrir("Tema.xaml")) a.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(s));
            using (var s = Res.Abrir("Icones.xaml")) a.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(s));
            SystemEvents.UserPreferenceChanged += (o, e) => a.Dispatcher.BeginInvoke(new Action(AplicarTema));
            a.Activated += (o, e) => AplicarTema();
        }

        public static BitmapImage Icone()
        {
            var b = new BitmapImage();
            b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = Res.Abrir("icone.png"); b.EndInit(); b.Freeze();
            return b;
        }

        public static Window Janela(string nome)
        {
            var w = (Window)XamlReader.Parse(T.Xaml(Res.Texto(nome)));
            w.Icon = Icone();
            w.SourceInitialized += (o, e) => Barra(w); if (nome == "Janela.xaml") Lugar.SempreCaber(w);
            return w;
        }

        public static void Trilho(Border trilho, bool ligado)
        {
            trilho.Child = null;
            if (!ligado) return;
            var t = new TranslateTransform();
            var b = new Border { Width = 160, CornerRadius = new CornerRadius(1.5), HorizontalAlignment = HorizontalAlignment.Left, RenderTransform = t };
            b.SetResourceReference(Border.BackgroundProperty, "Azul");
            trilho.Child = b;
            if (!SystemParameters.ClientAreaAnimation) return;
            t.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-160, Math.Max(400, trilho.ActualWidth), new Duration(TimeSpan.FromSeconds(1.8))) { RepeatBehavior = RepeatBehavior.Forever });
        }

        public static TextBlock Texto(string t, string cor, double tam = 14, bool forte = false)
        {
            var b = new TextBlock { Text = t, FontSize = tam, TextWrapping = TextWrapping.Wrap };
            if (forte) b.FontWeight = FontWeights.SemiBold;
            b.SetResourceReference(TextBlock.ForegroundProperty, cor);
            return b;
        }

        public static Border Cartao(UIElement filho, Thickness dentro, Thickness fora)
        {
            var b = new Border { Child = filho, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = dentro, Margin = fora };
            b.SetResourceReference(Border.BackgroundProperty, "Cartao"); b.SetResourceReference(Border.BorderBrushProperty, "Borda");
            return b;
        }

        public static Style Estilo(string k) { return (Style)Application.Current.FindResource(k); }

        static readonly object Trava = new object();
        public static void Registrar(string t)
        {
            try
            {
                Directory.CreateDirectory(Opcoes.Pasta);
                lock (Trava) File.AppendAllText(Path.Combine(Opcoes.Pasta, "registro.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + t + "\r\n");
            }
            catch { }
        }
    }
}
