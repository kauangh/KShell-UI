using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace UniversalStore
{
    public class Item : INotifyPropertyChanged
    {
        public Pacote P;
        public string Modo = "normal";
        public string Resumo = "";
        static readonly string[] Cores = { "#0067C0", "#0C7C8C", "#5B3A8E", "#9A3412", "#15703D", "#A3123A", "#374151", "#7C5A03" };

        public string Nome { get { return P.Nome; } }
        public string Inicial { get { var c = P.Nome.TrimStart('@', '.').FirstOrDefault(char.IsLetterOrDigit); return c == 0 ? "?" : char.ToUpper(c).ToString(); } }
        string cor;
        public string Cor { get { return cor ?? Cores[(P.Nome.Sum(c => (int)c)) % Cores.Length]; } set { cor = value; } }
        public string Metodo { get { return P.Id == "store" ? "Windows" : Ger.Get(P.Metodo).Nome; } }
        public string Descricao { get { return Resumo; } }
        public string Detalhe
        {
            get
            {
                var v = Modo == "atualizar" ? P.Versao + "  →  " + P.Nova : P.Versao;
                return P.Id + (v != "" ? "   ·   " + v : "") + (P.Descricao != "" ? "   ·   " + P.Descricao.Replace('\n', ' ').Replace('\r', ' ') : "");
            }
        }

        public bool Tem, Ocupado, Agora, Teimoso;
        public string TextoRemover { get { return Teimoso ? T.G("btn_force") : T.G("btn_uninstall"); } }
        public string Estado { get { return Agora ? T.G("st_running") : Ocupado ? T.G("st_queue") : Modo == "normal" && Tem ? T.G("st_installed") : ""; } }
        public string CorEstado { get { return Ui.Hex(Ocupado ? "Cinza" : "Verde"); } }
        public string Acao { get { return Modo == "atualizar" ? T.G("btn_update") : T.G("btn_install"); } }
        public Visibility VerAcao { get { return Modo == "atualizar" || (Modo == "normal" && !Tem) ? Visibility.Visible : Visibility.Collapsed; } }
        public Visibility VerRemover { get { return Modo == "instalado" || (Modo == "normal" && Tem) ? Visibility.Visible : Visibility.Collapsed; } }
        public bool Livre { get { return !Ocupado; } }

        public event PropertyChangedEventHandler PropertyChanged;
        public void Avisar() { var h = PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs("")); }
    }

    class Op { public string Titulo, Chave, Feito; public Func<Action<string>, Task<string>> Fazer; public Func<Task> Depois; }

    public class Loja
    {
        readonly Window w;
        readonly Dictionary<string, List<Pacote>> inst = new Dictionary<string, List<Pacote>>();
        readonly List<Item> inicio = new List<Item>();
        List<Item> busca = new List<Item>(), instalados = new List<Item>(), updates = new List<Item>();
        readonly Queue<Op> fila = new Queue<Op>();
        readonly HashSet<string> ocupados = new HashSet<string>(), teimosos = new HashSet<string>();
        bool rodando, fechar, detectado, instCarregado, upCarregado, carregandoInst, carregandoUp;
        int pesquisaAtual;
        string atual;

        T E<T>(string n) where T : class { return (T)w.FindName(n); }

        public Loja(Window janela, string pagina)
        {
            w = janela;
            E<Image>("Logo").Source = E<Image>("LogoBarra").Source = Ui.Icone();
            E<Button>("Min").Click += (o, e) => w.WindowState = WindowState.Minimized;
            E<Button>("Max").Click += (o, e) => w.WindowState = w.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            E<Button>("Fecha").Click += (o, e) => w.Close();
            w.StateChanged += (o, e) => { bool m = w.WindowState == WindowState.Maximized; E<Grid>("Raiz").Margin = m ? new Thickness(SystemParameters.WindowResizeBorderThickness.Left + 4) : new Thickness(0); E<Button>("Max").Content = m ? "\uE923" : "\uE922"; };
            w.SizeChanged += (o, e) => { bool p = w.ActualWidth < 860; E<ColumnDefinition>("ColNav").Width = new GridLength(p ? 64 : 312); E<DockPanel>("Lateral").Margin = p ? new Thickness(8, 8, 8, 16) : new Thickness(16, 8, 16, 16); E<StackPanel>("Perfil").Visibility = p ? Visibility.Collapsed : Visibility.Visible; };
            w.PreviewKeyDown += (o, e) => { if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) E<TextBox>("BuscaInicio").Focus(); };
            E<TextBlock>("Pc").Text = Sistema.Nome.Trim() + ", " + Sistema.Build;

            Pagina("mInicio", "pInicio", null);
            Pagina("mPesquisa", "pPesquisa", () => E<TextBox>("Busca").Focus());
            Pagina("mInstalados", "pInstalados", () => { if (!instCarregado) CarregarInstalados(); });
            Pagina("mUpdates", "pUpdates", () => { if (!upCarregado) CarregarUpdates(); });
            Pagina("mGer", "pGer", null);
            Pagina("mOpcoes", "pOpcoes", null);

            w.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(CliqueItem));

            E<TextBox>("BuscaInicio").KeyDown += (o, e) => { if (e.Key == Key.Enter) { E<TextBox>("Busca").Text = E<TextBox>("BuscaInicio").Text; E<RadioButton>("mPesquisa").IsChecked = true; Pesquisar(); } };
            E<TextBox>("Busca").KeyDown += (o, e) => { if (e.Key == Key.Enter) Pesquisar(); };
            E<Button>("BotaoBusca").Click += (o, e) => Pesquisar();
            E<TextBox>("Filtro").TextChanged += (o, e) => MostrarInstalados();
            E<Button>("RecInst").Click += (o, e) => CarregarInstalados();
            E<Button>("RecUp").Click += (o, e) => CarregarUpdates();
            E<Button>("TudoUp").Click += (o, e) => { foreach (var i in updates.Where(x => !x.Ocupado).ToList()) Enfileirar("atualizar", i.P); };
            E<Button>("AvisoBotao").Click += (o, e) => InstalarGer(Ger.Get("winget"));
            E<Button>("Arquivo").Click += (o, e) => InstalarArquivo();
            E<Button>("VerLog").Click += (o, e) => { var l = E<TextBox>("Log"); l.Visibility = l.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible; l.ScrollToEnd(); };
            E<Button>("FecharBarra").Click += (o, e) => E<Border>("Barra").Visibility = Visibility.Collapsed;
            E<Button>("LimparFila").Click += (o, e) => { foreach (var op in fila) ocupados.Remove(op.Chave); fila.Clear(); Estados(); BotaoFila(); };
            w.Closing += AoFechar;

            MontarInicio();
            MontarGer();
            MontarFontes();
            MontarOpcoes();
            Ui.TemaMudou += () => { Estados(); };
            E<RadioButton>(pagina).IsChecked = true;
            w.Loaded += async (o, e) => { try { await Preparar(); } catch (Exception ex) { Ui.Registrar("Preparar: " + ex); } };
        }

        void Pagina(string botao, string painel, Action aoAbrir)
        {
            E<RadioButton>(botao).Checked += (o, e) =>
            {
                foreach (var p in new[] { "pInicio", "pPesquisa", "pInstalados", "pUpdates", "pGer", "pOpcoes" }) E<DockPanel>(p).Visibility = p == painel ? Visibility.Visible : Visibility.Collapsed;
                if (aoAbrir != null) w.Dispatcher.BeginInvoke(aoAbrir);
            };
        }

        async Task Preparar()
        {
            await Redetectar();
            if (Ger.Get("winget").Instalado) await RecarregarMetodo("winget");
            if (Opcoes.VerUpdates) CarregarUpdates();
        }

        async Task Redetectar()
        {
            try { await Ger.Detectar(); } catch (Exception ex) { Ui.Registrar("Detectar: " + ex); }
            detectado = true;
            E<Border>("Aviso").Visibility = Ger.Get("winget").Instalado ? Visibility.Collapsed : Visibility.Visible;
            MontarGer(); MontarFontes(); Estados();
        }

        async Task RecarregarMetodo(string m)
        {
            if (m == "msstore") m = "winget";
            var g = Ger.Get(m);
            if (!g.Lista || !Ger.Pronto(g)) return;
            inst[m] = await Ger.Instalados(g);
            Estados();
            if (instCarregado) { MontarInstalados(); }
        }

        bool Tem(Pacote p)
        {
            if (p.Id == "store") return Ger.Get("msstore").Instalado;
            List<Pacote> l;
            if (!inst.TryGetValue(p.Metodo == "msstore" ? "winget" : p.Metodo, out l)) return false;
            var id = p.Metodo == "scoop" ? p.Id.Split('/').Last() : p.Id;
            return l.Any(x => string.Equals(p.Metodo == "scoop" ? x.Id.Split('/').Last() : x.Id, id, StringComparison.OrdinalIgnoreCase));
        }

        void Estados()
        {
            foreach (var i in inicio.Concat(busca).Concat(instalados).Concat(updates)) { i.Tem = Tem(i.P); i.Ocupado = ocupados.Contains(i.P.Chave); i.Agora = i.P.Chave == atual; i.Teimoso = teimosos.Contains(i.P.Chave); i.Avisar(); }
            E<Button>("TudoUp").IsEnabled = updates.Any(x => !x.Ocupado);
        }

        static readonly Dictionary<string, string> Firefox = new Dictionary<string, string> { { "pt", "pt-BR" }, { "es", "es-ES" }, { "fr", "fr" }, { "it", "it" }, { "de", "de" }, { "ru", "ru" }, { "zh", "zh-CN" }, { "hi", "hi-IN" }, { "ar", "ar" }, { "bn", "bn" }, { "id", "id" }, { "ja", "ja" }, { "ko", "ko" } };

        void MontarInicio()
        {
            var painel = E<StackPanel>("Grupos");
            var arq = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "catalogo.json");
            object cat;
            try { cat = Web.Json(File.Exists(arq) ? File.ReadAllText(arq, Encoding.UTF8) : Res.Texto("catalogo.json")); }
            catch (Exception ex) { Ui.Registrar("catalogo.json: " + ex.Message); cat = Web.Json(Res.Texto("catalogo.json")); }
            foreach (var g in (IEnumerable<object>)cat)
            {
                var nome = Web.Str(g, "grupo");
                var cab = Ui.Texto(nome.StartsWith("@") ? T.G(nome.Substring(1)) : nome, "Tinta", 14, true);
                cab.Margin = new Thickness(1, 12, 0, 8);
                painel.Children.Add(cab);
                var wp = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
                foreach (var o in Web.Lista(g, "itens"))
                {
                    var fonte = Web.Str(o, "fonte");
                    var pid = Web.Str(o, "id");
                    if (pid == "Mozilla.Firefox" && Firefox.ContainsKey(T.Idioma)) pid += "." + Firefox[T.Idioma];
                    var it = new Item { P = new Pacote { Nome = Web.Str(o, "nome"), Id = pid, Metodo = fonte == "store" ? "msstore" : fonte == "" ? "winget" : fonte }, Resumo = Web.Str(o, "desc") };
                    if (Web.Str(o, "cor") != "") it.Cor = Web.Str(o, "cor");
                    inicio.Add(it);
                    wp.Children.Add(new ContentControl { Content = it, ContentTemplate = (DataTemplate)w.Resources["Quadro"], Focusable = false });
                }
                painel.Children.Add(wp);
            }
        }

        static bool MarcadoDeInicio(Gerenciador g) { return !(g.Id == "psget" && Ger.Get("psresource").Instalado) && !(g.Id == "uv" && Ger.Get("pip").Instalado); }

        void MontarFontes()
        {
            var fp = E<WrapPanel>("Fontes");
            var desmarcados = fp.Children.OfType<ToggleButton>().Where(b => b.IsEnabled && b.IsChecked != true).Select(b => (string)b.Tag).ToList();
            fp.Children.Clear();
            foreach (var g in Ger.Todos.Where(x => x.Pesquisa))
            {
                bool ok = Ger.Pronto(g);
                fp.Children.Add(new ToggleButton { Content = g.Nome, Tag = g.Id, Style = Ui.Estilo("Ficha"), IsEnabled = ok, IsChecked = ok && MarcadoDeInicio(g) && !desmarcados.Contains(g.Id) });
            }
            if (!detectado) E<TextBlock>("StatusBusca").Text = T.G("st_checking");
            else if (busca.Count == 0) E<TextBlock>("StatusBusca").Text = T.G("s_intro");
        }

        async void Pesquisar()
        {
            var q = E<TextBox>("Busca").Text.Trim();
            var st = E<TextBlock>("StatusBusca");
            if (q.Length < 2) { st.Text = T.G("s_min"); return; }
            int minha = ++pesquisaAtual;
            busca = new List<Item>();
            E<ListBox>("ListaBusca").ItemsSource = null;
            st.Text = T.G("s_searching");
            if (!detectado) { while (!detectado) await Task.Delay(200); }
            if (minha != pesquisaAtual) return;
            var fontes = E<WrapPanel>("Fontes").Children.OfType<ToggleButton>().Where(b => b.IsChecked == true).Select(b => Ger.Get((string)b.Tag)).ToList();
            if (fontes.Count == 0) { st.Text = T.G("s_nosel"); return; }
            var estado = fontes.ToDictionary(g => g.Id, g => "…");
            await Task.WhenAll(fontes.Select(async g =>
            {
                List<Pacote> r = null; string erro = null;
                try { r = await Ger.Pesquisar(g, q); }
                catch (Falha f) { erro = f.Message; }
                catch (Exception ex) { erro = T.G("s_noresp"); Ui.Registrar("Pesquisa " + g.Id + ": " + ex); }
                if (minha != pesquisaAtual) return;
                estado[g.Id] = erro ?? r.Count.ToString();
                if (r != null) busca = busca.Concat(r.Select(p => new Item { P = p })).OrderByDescending(i => Ger.Nota(i.P, q)).ToList();
                E<ListBox>("ListaBusca").ItemsSource = busca;
                Estados();
                st.Text = string.Join("   ·   ", fontes.Select(x => x.Nome + ": " + estado[x.Id]).ToArray());
            }));
            if (minha == pesquisaAtual && busca.Count == 0) st.Text = T.G("s_nothing", q) + "   " + st.Text;
        }

        async void CarregarInstalados()
        {
            if (carregandoInst) return;
            carregandoInst = true;
            var st = E<TextBlock>("StatusInst");
            st.Text = T.G("i_reading");
            E<Button>("RecInst").IsEnabled = false;
            while (!detectado) await Task.Delay(200);
            var erros = new List<string>();
            await Task.WhenAll(Ger.Todos.Where(g => g.Lista && Ger.Pronto(g)).Select(async g =>
            {
                try { inst[g.Id] = await Ger.Instalados(g); }
                catch (Exception ex) { erros.Add(g.Nome); Ui.Registrar("Instalados " + g.Id + ": " + ex); }
                MontarInstalados();
            }));
            instCarregado = true; carregandoInst = false;
            E<Button>("RecInst").IsEnabled = true;
            MontarInstalados();
            if (erros.Count > 0) st.Text += "   " + T.G("couldnt", string.Join(", ", erros.ToArray()));
            Estados();
        }

        void MontarInstalados()
        {
            instalados = inst.Values.SelectMany(l => l).Select(p => new Item { P = p, Modo = "instalado", Ocupado = ocupados.Contains(p.Chave), Teimoso = teimosos.Contains(p.Chave) }).OrderBy(i => i.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
            var fp = E<WrapPanel>("FontesInst");
            var sel = fp.Children.OfType<ToggleButton>().Where(b => b.IsChecked == true).Select(b => (string)b.Tag).FirstOrDefault() ?? "";
            fp.Children.Clear();
            var ms = instalados.GroupBy(i => i.P.Metodo).ToDictionary(g => g.Key, g => g.Count());
            if (!ms.ContainsKey(sel)) sel = "";
            foreach (var id in new[] { "" }.Concat(Ger.Todos.Select(g => g.Id).Where(ms.ContainsKey)))
            {
                var b = new ToggleButton { Tag = id, Content = id == "" ? T.G("all") + " " + instalados.Count : Ger.Get(id).Nome + " " + ms[id], IsChecked = id == sel, Style = Ui.Estilo("Ficha") };
                b.Click += (o, e) => { foreach (ToggleButton x in fp.Children) x.IsChecked = x == b; MostrarInstalados(); };
                fp.Children.Add(b);
            }
            MostrarInstalados();
        }

        void MostrarInstalados()
        {
            var f = E<TextBox>("Filtro").Text.Trim();
            var m = E<WrapPanel>("FontesInst").Children.OfType<ToggleButton>().Where(b => b.IsChecked == true).Select(b => (string)b.Tag).FirstOrDefault() ?? "";
            var l = instalados.Where(i => (m == "" || i.P.Metodo == m) && (f == "" || i.Nome.IndexOf(f, StringComparison.CurrentCultureIgnoreCase) >= 0 || i.P.Id.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
            E<ListBox>("ListaInst").ItemsSource = l;
            if (!carregandoInst) E<TextBlock>("StatusInst").Text = l.Count == 0 && instalados.Count > 0 ? T.G("i_nofilter") : T.G("i_count", l.Count);
        }

        async void CarregarUpdates()
        {
            if (carregandoUp) return;
            carregandoUp = true; upCarregado = true;
            var st = E<TextBlock>("StatusUp");
            st.Text = T.G("u_looking");
            E<Button>("RecUp").IsEnabled = false;
            updates = new List<Item>();
            E<ListBox>("ListaUp").ItemsSource = null;
            while (!detectado) await Task.Delay(200);
            var erros = new List<string>();
            await Task.WhenAll(Ger.Todos.Where(g => g.Lista && Ger.Pronto(g)).Select(async g =>
            {
                try
                {
                    var r = await Ger.Atualizacoes(g);
                    updates = updates.Concat(r.Select(p => new Item { P = p, Modo = "atualizar" })).OrderBy(i => i.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
                    E<ListBox>("ListaUp").ItemsSource = updates;
                    Estados();
                }
                catch (Exception ex) { erros.Add(g.Nome); Ui.Registrar("Atualizacoes " + g.Id + ": " + ex); }
            }));
            carregandoUp = false;
            E<Button>("RecUp").IsEnabled = true;
            TextoUpdates();
            if (erros.Count > 0) st.Text += " " + T.G("couldnt", string.Join(", ", erros.ToArray()));
        }

        void TextoUpdates()
        {
            E<TextBlock>("StatusUp").Text = updates.Count == 0 ? T.G("u_none") : T.G("u_count", updates.Count);
            E<RadioButton>("mUpdates").Content = T.G("nav_updates") + (updates.Count == 0 ? "" : " (" + updates.Count + ")");
            E<Button>("TudoUp").IsEnabled = updates.Any(x => !x.Ocupado);
        }

        void MontarGer()
        {
            var painel = E<StackPanel>("ListaGer");
            painel.Children.Clear();
            foreach (var g0 in Ger.Todos)
            {
                var g = g0;
                var linha = new DockPanel();
                var botoes = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(botoes, Dock.Right);
                bool ocup = ocupados.Contains("ger|" + g.Id);
                var estado = atual == "ger|" + g.Id ? T.G("st_running") : ocup ? T.G("st_queue") : !detectado ? T.G("st_checking") : g.SoSite ? "" : g.Instalado ? T.G("st_installed") + (g.Versao == "?" ? "" : " " + g.Versao) : T.G("st_missing");
                var est = Ui.Texto(estado, g.Instalado && !ocup ? "Verde" : "Cinza", 13);
                est.VerticalAlignment = VerticalAlignment.Center; est.Margin = new Thickness(12, 0, 12, 0);
                botoes.Children.Add(est);
                var site = new Button { Content = T.G("btn_site") };
                site.Click += (o, e) => Abrir(g.Site);
                botoes.Children.Add(site);
                bool antigo = g.Id == "psget" && g.Instalado && g.Versao.StartsWith("1.");
                if (detectado && !g.SoSite && (!g.Instalado || antigo))
                {
                    var b = new Button { Content = antigo ? T.G("btn_update") : T.G("btn_install"), Style = Ui.Estilo("BotaoAzul"), Margin = new Thickness(8, 0, 0, 0), IsEnabled = !ocup, MinWidth = 96 };
                    b.Click += (o, e) => InstalarGer(g);
                    botoes.Children.Add(b);
                }
                linha.Children.Add(botoes);
                var txt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var tit = new StackPanel { Orientation = Orientation.Horizontal };
                tit.Children.Add(Ui.Texto(g.Nome, "Tinta", 14, false));
                var com = Ui.Texto(g.Comando, "Cinza", 12);
                com.FontFamily = new FontFamily("Cascadia Mono, Consolas"); com.Margin = new Thickness(10, 0, 0, 0); com.VerticalAlignment = VerticalAlignment.Center;
                tit.Children.Add(com);
                txt.Children.Add(tit);
                var des = Ui.Texto(g.Descricao, "Cinza", 12);
                des.Margin = new Thickness(0, 1, 0, 0);
                txt.Children.Add(des);
                linha.Children.Add(txt);
                painel.Children.Add(Ui.Cartao(linha, new Thickness(16, 14, 16, 14), new Thickness(0, 0, 12, 4)));
            }
        }

        void Secao(Panel p, string chave)
        {
            var t = Ui.Texto(T.G(chave), "Tinta", 14, true);
            t.Margin = new Thickness(1, p.Children.Count == 0 ? 0 : 20, 0, 8);
            p.Children.Add(t);
        }

        void Linha(Panel p, string icone, string texto, FrameworkElement controle)
        {
            var d = new DockPanel { MinHeight = 38 };
            var ic = new TextBlock { Text = ((char)Convert.ToInt32(icone, 16)).ToString(), FontFamily = (FontFamily)Application.Current.FindResource("Icones"), FontSize = 20, Width = 20, Margin = new Thickness(2, 0, 18, 0), VerticalAlignment = VerticalAlignment.Center };
            controle.Margin = new Thickness(16, 0, 0, 0); System.Windows.Automation.AutomationProperties.SetName(controle, texto);
            DockPanel.SetDock(controle, Dock.Right);
            d.Children.Add(ic); d.Children.Add(controle);
            var t = Ui.Texto(texto, "Tinta"); t.VerticalAlignment = VerticalAlignment.Center;
            d.Children.Add(t);
            p.Children.Add(Ui.Cartao(d, new Thickness(16, 14, 16, 14), new Thickness(0, 0, 12, 4)));
        }

        void Escolha(Panel p, string icone, string chave, IEnumerable<string[]> itens, string atualId, Action<string> mudar)
        {
            var c = new ComboBox { MinWidth = 160 };
            foreach (var x in itens) c.Items.Add(new ComboBoxItem { Content = x[1], Tag = x[0], IsSelected = x[0] == atualId });
            c.SelectionChanged += (o, e) => { e.Handled = true; var i = c.SelectedItem as ComboBoxItem; if (i != null) mudar((string)i.Tag); };
            Linha(p, icone, T.G(chave), c);
        }

        void Interruptor(Panel p, string icone, string chave, bool valor, Action<bool> mudar)
        {
            var c = new ToggleButton { IsChecked = valor, Style = Ui.Estilo("Chave") };
            c.Click += (o, e) => { mudar(c.IsChecked == true); Opcoes.Salvar(); };
            Linha(p, icone, T.G(chave), c);
        }

        void MontarOpcoes()
        {
            var p = E<StackPanel>("ListaOpcoes");
            p.Children.Clear();
            var aviso = Ui.Texto(T.G("o_wait"), "Vermelho", 13); aviso.Visibility = Visibility.Collapsed;
            Escolha(p, "E774", "o_language", T.Idiomas, Opcoes.Idioma, id =>
            {
                if (id == Opcoes.Idioma) return;
                if (rodando) { MontarOpcoes(); var ps = E<StackPanel>("ListaOpcoes"); ps.Children[1].Visibility = Visibility.Visible; return; }
                Opcoes.Idioma = id; Opcoes.Salvar();
                Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location, "/opcoes") { UseShellExecute = false });
                Application.Current.Shutdown();
            });
            p.Children.Add(aviso);
            Escolha(p, "E790", "o_theme", new[] { new[] { "auto", T.G("o_system") }, new[] { "claro", T.G("o_light") }, new[] { "escuro", T.G("o_dark") } }, Opcoes.Tema, id => { Opcoes.Tema = id; Opcoes.Salvar(); Ui.AplicarTema(); });
            Secao(p, "o_removal");
            Interruptor(p, "E8FB", "o_confirm", Opcoes.Confirmar, v => Opcoes.Confirmar = v);
            Interruptor(p, "E7BA", "o_risk", Opcoes.Riscos, v => Opcoes.Riscos = v);
            Interruptor(p, "E777", "o_restore", Opcoes.Restauracao, v => Opcoes.Restauracao = v);
            Interruptor(p, "E74D", "o_autoforce", Opcoes.ForcarSozinho, v => Opcoes.ForcarSozinho = v);
            Interruptor(p, "E72E", "o_edge", Opcoes.BloquearEdge, v => Opcoes.BloquearEdge = v);
            Secao(p, "o_behavior");
            Interruptor(p, "E895", "o_updates", Opcoes.VerUpdates, v => Opcoes.VerUpdates = v);
            Interruptor(p, "E8A5", "o_details", Opcoes.Detalhes, v => Opcoes.Detalhes = v);
            var fim = new WrapPanel { Margin = new Thickness(0, 10, 0, 16) };
            var log = new Button { Content = T.G("o_log") };
            log.Click += (o, e) => { Ui.Registrar("log"); Abrir(Path.Combine(Opcoes.Pasta, "registro.log")); };
            var pad = new Button { Content = T.G("o_reset"), Margin = new Thickness(8, 0, 12, 0) };
            pad.Click += (o, e) => { Opcoes.Padroes(); Opcoes.Salvar(); Ui.AplicarTema(); MontarOpcoes(); };
            fim.Children.Add(log); fim.Children.Add(pad);
            var ver = Ui.Texto("Universal Store " + System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3), "Cinza", 13);
            ver.VerticalAlignment = VerticalAlignment.Center;
            fim.Children.Add(ver);
            p.Children.Add(fim);
        }

        void InstalarGer(Gerenciador g)
        {
            foreach (var d in g.Precisa) if (!Ger.Pronto(Ger.Get(d)) && !ocupados.Contains("ger|" + d)) InstalarGer(Ger.Get(d));
            Por(new Op
            {
                Titulo = T.G("op_install", g.Nome), Feito = T.G("ok_install", g.Nome), Chave = "ger|" + g.Id,
                Fazer = async l => { await Ger.InstalarGerenciador(g, l); return null; },
                Depois = async () => { await Redetectar(); if (g.Id == "winget") await RecarregarMetodo("winget"); }
            });
            MontarGer();
        }

        async void InstalarArquivo()
        {
            var d = new Microsoft.Win32.OpenFileDialog { Filter = "exe, msi, msix, appx|*.exe;*.msi;*.msix;*.msixbundle;*.appx;*.appxbundle" };
            if (d.ShowDialog(w) != true) return;
            var f = d.FileName; var nome = Path.GetFileName(f); var ext = Path.GetExtension(f).ToLowerInvariant();
            if (Opcoes.Riscos && !await Perguntar(T.G("q_file", nome), T.G("q_file_t"), T.G("btn_install"))) return;
            Por(new Op
            {
                Titulo = T.G("op_install", nome), Feito = T.G("ok_install", nome), Chave = "arq|" + f,
                Fazer = async l =>
                {
                    if (ext == ".exe" || ext == ".msi")
                    {
                        l(T.G("a_follow"));
                        var psi = ext == ".msi" ? new ProcessStartInfo("msiexec.exe", "/i " + Exec.Aspas(f)) : new ProcessStartInfo(f) { UseShellExecute = true };
                        int rc = await Task.Run(() => { try { using (var p = Process.Start(psi)) { if (p == null) return 0; p.WaitForExit(); return p.ExitCode; } } catch (Win32Exception) { return 1223; } });
                        if (rc == 3010 || rc == 1641) return T.G("a_restart");
                        if (rc == 1602 || rc == 1223) throw new Falha(T.G("e_cancelled"));
                        if (rc != 0) throw new Falha(T.G("e_code", nome, rc));
                        return null;
                    }
                    var r = await Exec.Script("arquivo-appx", false, l, 0, new Dictionary<string, string> { { "US_NOME", f } });
                    if (!r.Ok) throw new Falha((r.Saida.Split('\n').LastOrDefault(x => x.StartsWith("ERRO: ")) ?? T.G("failed")).Replace("ERRO: ", "").Trim());
                    return null;
                },
                Depois = () => RecarregarMetodo("winget")
            });
        }

        void Abrir(string url) { try { if (Exec.SouAdmin && url.StartsWith("http")) Process.Start(new ProcessStartInfo("explorer.exe", "\"" + url + "\"") { UseShellExecute = false }); else Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch (Exception ex) { Ui.Registrar("Abrir site: " + ex.Message); } }

        async void CliqueItem(object o, RoutedEventArgs e)
        {
            var b = e.OriginalSource as Button;
            var i = b == null ? null : b.DataContext as Item;
            if (i == null) return;
            if ((string)b.Tag == "remover")
            {
                bool loja = i.P.Id == "store" || i.P.Id.StartsWith("Microsoft.WindowsStore"), edge = Ger.EhEdge(i.P), risco = Ger.EhEssencial(i.P), forcar = i.Teimoso || edge;
                string t = T.G("q_remove", i.Nome), x = T.G("q_remove_t", i.Metodo), b2 = T.G("btn_uninstall");
                if (i.Teimoso && !edge) { t = T.G("q_force", i.Nome); b2 = T.G("btn_force"); }
                if (Opcoes.Riscos)
                {
                    if (loja) x = T.G("q_store_t");
                    else if (edge) x = T.G("q_edge_t") + (SoTemEdge() ? "\n\n" + T.G("q_edge_only") : "");
                    else if (i.Teimoso) x = T.G("q_force_t");
                    if (risco) x += "\n\n" + T.G("q_risk") + (forcar && Opcoes.Restauracao ? " " + T.G("q_restorept") : "");
                }
                if ((Opcoes.Confirmar || (Opcoes.Riscos && (risco || forcar))) && !await Perguntar(t, x, b2)) return;
                Enfileirar(forcar ? "forcar" : "remover", i.P);
            }
            else Enfileirar(i.Modo == "atualizar" ? "atualizar" : "instalar", i.P);
        }

        static bool SoTemEdge()
        {
            foreach (var h in new[] { Microsoft.Win32.Registry.LocalMachine, Microsoft.Win32.Registry.CurrentUser })
                using (var k = h.OpenSubKey(@"SOFTWARE\Clients\StartMenuInternet"))
                    if (k != null && k.GetSubKeyNames().Any(n => n.IndexOf("Edge", StringComparison.OrdinalIgnoreCase) < 0 && !n.Equals("IEXPLORE.EXE", StringComparison.OrdinalIgnoreCase))) return false;
            return true;
        }

        void Enfileirar(string acao, Pacote p)
        {
            var tipo = acao == "instalar" ? "install" : acao == "atualizar" ? "update" : "remove";
            var op = new Op { Titulo = T.G("op_" + tipo, p.Nome), Feito = T.G("ok_" + tipo, p.Nome), Chave = p.Chave };
            if (p.Id == "store")
            {
                if (acao == "instalar") op.Fazer = async l => { await Ger.InstalarGerenciador(Ger.Get("msstore"), l); return null; };
                else op.Fazer = async l => { var r = await Exec.Script("store-remover", false, l, 300); if (!r.Ok) throw new Falha(T.G("p_failrem", "Microsoft Store")); return null; };
                op.Depois = Redetectar;
            }
            else
            {
                if (acao == "forcar") op.Fazer = l => Ger.Forcar(p, l);
                else if (acao == "remover" && (p.Metodo == "winget" || p.Metodo == "msstore")) op.Fazer = async l =>
                {
                    try { return await Ger.Agir(acao, p, l); }
                    catch (Falha f)
                    {
                        if (Opcoes.ForcarSozinho) { l(f.Message); return await Ger.Forcar(p, l); }
                        teimosos.Add(p.Chave); throw new Falha(f.Message + " " + T.G("a_tryforce", T.G("btn_force")));
                    }
                };
                else op.Fazer = l => Ger.Agir(acao, p, l);
                op.Depois = async () =>
                {
                    teimosos.Remove(p.Chave);
                    if (acao == "atualizar") { updates = updates.Where(i => i.P.Chave != p.Chave).ToList(); E<ListBox>("ListaUp").ItemsSource = updates; TextoUpdates(); }
                    await RecarregarMetodo(p.Metodo);
                };
            }
            Por(op);
        }

        void Por(Op op)
        {
            if (!ocupados.Add(op.Chave)) return;
            fila.Enqueue(op);
            Estados(); BotaoFila();
            if (!rodando) Processar();
        }

        void BotaoFila()
        {
            var b = E<Button>("LimparFila");
            b.Visibility = fila.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            b.Content = T.G("btn_queue", fila.Count);
        }

        async void Processar()
        {
            rodando = true;
            E<Border>("Barra").Visibility = Visibility.Visible;
            E<Button>("FecharBarra").Visibility = Visibility.Collapsed;
            E<TextBox>("Log").Clear();
            if (Opcoes.Detalhes) E<TextBox>("Log").Visibility = Visibility.Visible;
            Ui.Trilho(E<Border>("Trilho"), true);
            var erros = new List<string>(); var avisos = new List<string>(); int certos = 0; string ultimo = "";
            while (fila.Count > 0)
            {
                var op = fila.Dequeue();
                atual = op.Chave; Estados(); MontarGer();
                BotaoFila();
                E<TextBlock>("OpTitulo").Text = op.Titulo;
                Linha("== " + op.Titulo);
                E<TextBlock>("OpLinha").Text = T.G("starting");
                try
                {
                    var aviso = await op.Fazer(t => w.Dispatcher.BeginInvoke(new Action(() => { Linha(t); E<TextBlock>("OpLinha").Text = t; })));
                    certos++; ultimo = op.Feito;
                    if (aviso != null) { avisos.Add(op.Feito + ": " + aviso); Linha(aviso); }
                    Linha("== " + op.Feito);
                    E<TextBlock>("OpLinha").Text = T.G("refreshing");
                    try { if (op.Depois != null) await op.Depois(); } catch (Exception ex) { Ui.Registrar("Depois: " + ex); }
                }
                catch (Falha f) { erros.Add(op.Titulo + ": " + f.Message); Linha("== " + T.G("failed") + ": " + f.Message); }
                catch (Exception ex) { erros.Add(op.Titulo + ": " + T.G("unexpected", ex.Message)); Linha("== " + ex); }
                ocupados.Remove(op.Chave); atual = null;
                Estados(); MontarGer();
            }
            rodando = false;
            await w.Dispatcher.BeginInvoke(new Action(() => { }), System.Windows.Threading.DispatcherPriority.ContextIdle);
            if (rodando) return;
            Ui.Trilho(E<Border>("Trilho"), false);
            E<TextBlock>("OpTitulo").Text = erros.Count == 0 && certos == 1 ? ultimo : certos == 0 && erros.Count == 1 ? T.G("failed") : T.G("tasks", certos, erros.Count);
            E<TextBlock>("OpLinha").Text = string.Join("\n", erros.Concat(avisos).DefaultIfEmpty(T.G("done")).ToArray());
            E<Button>("FecharBarra").Visibility = Visibility.Visible;
        }

        void Linha(string t)
        {
            var l = E<TextBox>("Log");
            l.AppendText(t + "\r\n"); l.ScrollToEnd();
            Ui.Registrar(t);
        }

        TaskCompletionSource<bool> resposta;
        Task<bool> Perguntar(string titulo, string texto, string sim)
        {
            if (resposta != null) return Task.FromResult(false);
            var tc = resposta = new TaskCompletionSource<bool>();
            E<TextBlock>("PgTitulo").Text = titulo; E<TextBlock>("PgTexto").Text = texto;
            Button bs = E<Button>("PgSim"), bn = E<Button>("PgNao");
            bs.Content = sim;
            E<Grid>("Veu").Visibility = Visibility.Visible;
            RoutedEventHandler s = null, n = null; KeyEventHandler k = null;
            Action<bool> fim = v => { bs.Click -= s; bn.Click -= n; w.PreviewKeyDown -= k; E<Grid>("Veu").Visibility = Visibility.Collapsed; resposta = null; tc.TrySetResult(v); };
            s = (o, e) => fim(true); n = (o, e) => fim(false);
            k = (o, e) => { if (e.Key == Key.Escape) { e.Handled = true; fim(false); } };
            bs.Click += s; bn.Click += n; w.PreviewKeyDown += k;
            bn.Focus();
            return tc.Task;
        }

        async void AoFechar(object o, CancelEventArgs e)
        {
            if (!rodando || fechar) return;
            e.Cancel = true;
            if (await Perguntar(T.G("q_exit"), T.G("q_exit_t"), T.G("btn_close"))) { fechar = true; w.Close(); }
        }
    }

    public static class Programa
    {
        [STAThread]
        public static int Main(string[] a)
        {
            if (a.Length == 2 && a[0] == "/elevado") return Exec.ModoElevado(a[1]);
            if (Elevar.Passar(Elevar.Loja, ref a, "/opcoes")) return 0;
            var app = new Application();
            app.DispatcherUnhandledException += (o, e) => { Ui.Registrar("ERROR: " + e.Exception); MessageBox.Show(T.G("unexpected", e.Exception.Message), "Universal Store"); e.Handled = true; };
            Opcoes.Carregar();
            Ui.Iniciar(app);
            var w = Ui.Janela("Janela.xaml");
            new Loja(w, a.Length == 1 && a[0] == "/opcoes" ? "mOpcoes" : "mInicio");
            Elevar.Frente(w); app.Run(w);
            return 0;
        }
    }
}
