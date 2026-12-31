using System.Windows.Media;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

[assembly: AssemblyTitle("KShell UI Setup")]
[assembly: AssemblyVersion("3.1.5.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7.2")]

namespace Config {
  [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }
  [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
  interface IShellLinkW {
    void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int c, IntPtr d, uint fl); void GetIDList(out IntPtr p); void SetIDList(IntPtr p); void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder n, int c); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string n);
    void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder n, int c); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string n); void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder n, int c); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string n); void GetHotkey(out short k); void SetHotkey(short k); void GetShowCmd(out int s); void SetShowCmd(int s);
    void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder n, int c, out int i); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string n, int i); void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string n, uint r); void Resolve(IntPtr h, uint f); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string f);
  }

  class Escolhas { public bool Interface, Store, Iniciar, Inteiro, Bloquear, Pastas, Mesa, Tarefas; }

  // Tudo o que mexe no computador. Cada passo desfaz o mesmo que faz.
  static class Local {
#if SOLOJA
    public const string Uni = UniLoja; static readonly string[] Procs = { "UniversalStore" };
    // Se a loja já veio com o KShell UI, só atualiza a que está lá.
    static bool Junto { get { return File.Exists(Path.Combine(Casca.Dir, "UniversalStore.exe")); } }
    static string Dir { get { return Junto ? Casca.Dir : Casca.SoLoja; } } public static string Loja { get { return Path.Combine(Dir, "UniversalStore.exe"); } }
#else
    public const string Uni = UniKShell; static readonly string[] Procs = { "Interface", "Configuracoes", "UniversalStore", "KShellTaskmgr" };
    static string Dir { get { return Casca.Dir; } } static bool TemSoLoja { get { return File.Exists(Path.Combine(Casca.SoLoja, "UniversalStore.exe")); } }
#endif
    const string UniKShell = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\InterfaceKauan", UniLoja = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\UniversalStoreKauan", Autor = "@kauan_prog Lightweight Solutions"; static string Tirar { get { return Path.Combine(Dir, "Desinstalar.exe"); } }
    static string StoreAntiga { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Universal Store"); } }
    static string Menu { get { return Environment.GetFolderPath(Environment.SpecialFolder.Programs); } } static string Mesa { get { return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); } }
    // nome do atalho | programa | argumentos | também na área de trabalho
    static readonly string[] Atalhos = { "KShell UI|Interface.exe||", /*~*/"Arquivos|Interface.exe|/arquivos|", /*~*/"Configurações do KShell UI|Configuracoes.exe||1", /*~*/"Universal Store|UniversalStore.exe||1", /*~*/"Voltar ao Windows original|Interface.exe|/restaurar|1" }; static readonly string[] Nomes_Antigos = { /*~*/"Interface|", /*~*/"Configurações da Interface|" };
    public static bool Instalado { get { return Reg.Texto(@"HKLM\" + Uni, "DisplayName") != ""; } }

    public static void Fechar() { for (int v = 0; v < 5; v++) { int n = 0; foreach (var x in Procs) foreach (var p in Process.GetProcessesByName(x)) try { n++; p.Kill(); p.WaitForExit(3000); } catch { } if (n == 0) return; Thread.Sleep(300); } }
    // A peça pode estar em uso por um programa aberto: sai no próximo reinício.
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool MoveFileEx(string de, string para, int op); static void AoReiniciar(string c) { MoveFileEx(c, null, 4); }
    static void Extrair(string n, string nome = null) {
      Directory.CreateDirectory(Dir); string d = Path.Combine(Dir, nome ?? n); foreach (var v in Directory.GetFiles(Dir, "*.velho")) Apagar(v); if (nome != null && File.Exists(d)) try { File.Move(d, d + DateTime.Now.Ticks + ".velho"); } catch { } for (int i = 0; ; i++) try { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(n)) using (var f = File.Create(d)) s.CopyTo(f); return; } catch (IOException) { if (i >= 8) throw new Falha("O arquivo " + n + " está em uso. Feche o programa e tente de novo."); Thread.Sleep(400); }
    }
    static void Apagar(params string[] fs) { foreach (var f in fs) try { if (File.Exists(f)) File.Delete(f); } catch { } }
    static void PastaVazia(string d) { try { if (Directory.Exists(d) && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); } catch { } }
    static void Atalho(string pasta, string[] p) { var l = (IShellLinkW)new ShellLink(); string exe = Path.Combine(Dir, p[1]); l.SetPath(exe); l.SetWorkingDirectory(Dir); if (p[2] != "") l.SetArguments(p[2]); l.SetDescription(p[0]); l.SetIconLocation(exe, 0); ((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Save(Path.Combine(pasta, p[0] + ".lnk"), true); }

#if SOLOJA
    public static void Arquivos() { Extrair("UniversalStore.exe"); if (Junto) return; var eu = Assembly.GetExecutingAssembly().Location; if (!string.Equals(eu, Tirar, StringComparison.OrdinalIgnoreCase)) File.Copy(eu, Tirar, true); Migrar(); }
#else
    public static void Arquivos(Escolhas e) {
      if (e.Interface) { Extrair("Interface.exe"); Extrair("Interface.exe", "InterfaceShell.exe"); foreach (var d in new[] { "Dialogo64.dll", "Dialogo32.dll" }) Extrair(d, d); } Extrair("Configuracoes.exe"); Extrair(Casca.ExeTarefas); if (e.Store) Extrair("UniversalStore.exe");
      var eu = Assembly.GetExecutingAssembly().Location; if (!string.Equals(eu, Tirar, StringComparison.OrdinalIgnoreCase)) File.Copy(eu, Tirar, true);
      foreach (var n in new[] { "Interface.exe", "Configuracoes.exe" }) Apagar(Path.Combine(Casca.DirAntigo, n)); PastaVazia(Casca.DirAntigo);
      if (!e.Store) return; foreach (var n in new[] { "UniversalStore.exe", "catalogo.json", "Desinstalar.exe" }) Apagar(Path.Combine(Casca.SoLoja, n)); PastaVazia(Casca.SoLoja); try { Registry.LocalMachine.DeleteSubKeyTree(UniLoja, false); } catch { }
      Migrar(); }
#endif
    static void Migrar() {
      string cat = Path.Combine(StoreAntiga, "catalogo.json"); try { if (File.Exists(cat)) { string novo; using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("catalogo.json"))) novo = r.ReadToEnd(); if (File.ReadAllText(cat).Replace("\r", "").Trim() != novo.Replace("\r", "").Trim()) File.Copy(cat, Path.Combine(Dir, "catalogo.json"), true); } } catch { }
      Apagar(cat, Path.Combine(StoreAntiga, "UniversalStore.exe"), Path.Combine(StoreAntiga, "Desinstalar.exe")); PastaVazia(StoreAntiga); Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\UniversalStore", false);
    }
#if SOLOJA
    public static void CriarAtalhos(bool mesa) {
      if (Junto) return; var p = new[] { "Universal Store", "UniversalStore.exe", "" }; Atalho(Menu, p); if (mesa) Atalho(Mesa, p); else Apagar(Path.Combine(Mesa, "Universal Store.lnk")); string k = @"HKLM\" + Uni; Reg.Gravar(k, "DisplayName", "Universal Store"); Reg.Gravar(k, "DisplayVersion", "3.1.5"); Reg.Gravar(k, "Publisher", Autor); Reg.Gravar(k, "DisplayIcon", Loja); Reg.Gravar(k, "InstallLocation", Dir); Reg.Gravar(k, "UninstallString", "\"" + Tirar + "\" /desinstalar"); Reg.Gravar(k, "NoModify", 1); Reg.Gravar(k, "NoRepair", 1); Reg.Gravar(k, "EstimatedSize", (int)((new FileInfo(Loja).Length + new FileInfo(Tirar).Length) / 1024));
    }
#else
    // Os atalhos podem ter sido criados em outro idioma.
    static void TirarAtalhos() { var l = new List<string>(Atalhos); l.AddRange(Nomes_Antigos); foreach (var a in l) if (!TemSoLoja || !a.StartsWith("Universal Store")) foreach (var t in new List<string>(Tx.Todas(a.Split('|')[0]))) Apagar(Path.Combine(Menu, t + ".lnk"), Path.Combine(Mesa, t + ".lnk")); }
    public static void CriarAtalhos(Escolhas e) {
      TirarAtalhos(); foreach (var a in Atalhos) { var p = a.Split('|'); p[0] = Tx.G(p[0]); bool tem = p[1] == "Interface.exe" ? e.Interface : p[1] != "UniversalStore.exe" || e.Store; if (!tem) continue; Atalho(Menu, p); if (e.Mesa && p[3] == "1") Atalho(Mesa, p); }
      Reg.Gravar(@"HKLM\" + Uni, "DisplayName", "KShell UI"); foreach (var x in new[] { "DisplayVersion|3.1.5", "Publisher|" + Autor, "DisplayIcon|" + Path.Combine(Dir, "Interface.exe"), "InstallLocation|" + Dir, "UninstallString|\"" + Tirar + "\" /desinstalar" }) { var p = x.Split(new[] { '|' }, 2); Reg.Gravar(@"HKLM\" + Uni, p[0], p[1]); } long t = 0; foreach (var f in Directory.GetFiles(Dir)) t += new FileInfo(f).Length; foreach (var x in new[] { "NoModify", "NoRepair" }) Reg.Gravar(@"HKLM\" + Uni, x, 1); Reg.Gravar(@"HKLM\" + Uni, "EstimatedSize", (int)(t / 1024));
    }
#endif
#if SOLOJA
#else
    public static void Entrada(Escolhas e) {
      Casca.ComWindows = e.Interface && e.Iniciar; Casca.Substitui = e.Interface && e.Inteiro; if (e.Interface) Casca.Por("inteiro", e.Inteiro ? 1 : 0); Casca.Pastas = e.Interface && (e.Pastas || e.Inteiro); Casca.Dialogo = Casca.Pastas; bool b = e.Interface && e.Bloquear; Casca.Por("bloquear", b ? 1 : 0); Casca.Tarefas = e.Tarefas; Casca.LimparAntigo(); Casca.LimparCompat(); if (!b) Casca.Bloquear(false);
    }
#endif
    // Certificado de quem fez, só para assinar programas. Entra nas autoridades confiáveis na instalação e sai na desinstalação.
    [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CertOpenStore(IntPtr p, int e, IntPtr c, int f, string n);
    [DllImport("crypt32.dll")] static extern bool CertCloseStore(IntPtr h, int f);
    [DllImport("crypt32.dll", SetLastError = true)] static extern bool CertAddEncodedCertificateToStore(IntPtr h, int e, byte[] c, int n, int modo, IntPtr x);
    [DllImport("crypt32.dll")] static extern IntPtr CertCreateCertificateContext(int e, byte[] c, int n);
    [DllImport("crypt32.dll")] static extern bool CertFreeCertificateContext(IntPtr c);
    [DllImport("crypt32.dll")] static extern IntPtr CertFindCertificateInStore(IntPtr h, int e, int f, int t, IntPtr x, IntPtr a);
    [DllImport("crypt32.dll")] static extern bool CertDeleteCertificateFromStore(IntPtr c);
    static string Digital() { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("cert.cer")) using (var h = System.Security.Cryptography.SHA1.Create()) return BitConverter.ToString(h.ComputeHash(s)).Replace("-", ""); }
    // acao: 0 consulta, 1 põe, 2 tira
    static bool Cert(int acao) {
      byte[] b; using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("cert.cer")) using (var m = new MemoryStream()) { s.CopyTo(m); b = m.ToArray(); }
      IntPtr h = CertOpenStore((IntPtr)10, 0, IntPtr.Zero, 0x20000 | (acao == 0 ? 0x8000 : 0), "Root"); if (h == IntPtr.Zero) return false; IntPtr c = CertCreateCertificateContext(1, b, b.Length);
      try { if (acao == 1) return CertAddEncodedCertificateToStore(h, 1, b, b.Length, 3, IntPtr.Zero); var x = CertFindCertificateInStore(h, 1, 0, 0xD0000, c, IntPtr.Zero); if (x == IntPtr.Zero) return acao == 2; if (acao == 2) return CertDeleteCertificateFromStore(x); CertFreeCertificateContext(x); return true; } finally { if (c != IntPtr.Zero) CertFreeCertificateContext(c); CertCloseStore(h, 0); }
    }
    public static bool Confia { get { try { return Cert(0); } catch { return false; } } }
    public static bool Recusou; public static void Confiar(bool v) { Recusou = false; try { if (v != Confia) Cert(v ? 1 : 2); if (!v && Confia) using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\SystemCertificates\ROOT\Certificates", true)) if (k != null) k.DeleteSubKeyTree(Digital(), false); } catch { } Recusou = v != Confia; }
#if SOLOJA
    public static void Remover() { Fechar(); if (Junto) return; Casca.ApagarTarefaDaLoja(); if (!File.Exists(Path.Combine(Casca.Dir, "Interface.exe"))) Confiar(false); Apagar(Path.Combine(Menu, "Universal Store.lnk"), Path.Combine(Mesa, "Universal Store.lnk"), Loja, Path.Combine(Dir, "catalogo.json")); foreach (var v in Directory.GetFiles(Dir, "*.velho")) Apagar(v); try { Registry.LocalMachine.DeleteSubKeyTree(Uni, false); } catch { } Removido = true; }
#else
    public static bool Tem(string n) { return File.Exists(Path.Combine(Dir, n)); }
    public static bool TemNaMesa { get { foreach (var a in Atalhos) { var p = a.Split('|'); if (p[3] == "1") foreach (var t in Tx.Todas(p[0])) if (File.Exists(Path.Combine(Mesa, t + ".lnk"))) return true; } return false; } }
    public static void Abrir() { var f = Path.Combine(Dir, "Interface.exe"); if (!Casca.RodarTarefa()) Process.Start(f); }

    public static void Remover() {
      Casca.Tarefas = false; try { var at = Path.Combine(Dir, "Atualizacao"); if (Directory.Exists(at)) Directory.Delete(at, true); } catch { } Casca.ApagarTarefa(); Casca.LimparCompat(); Casca.LimparAntigo(); Casca.Substitui = false; Casca.Pastas = false; if (TemSoLoja) Casca.TarefaDaLoja(Path.Combine(Casca.SoLoja, "UniversalStore.exe")); else Confiar(false); Casca.Por("bloquear", 0); Fechar(); Casca.Bloquear(false); Casca.MostrarBarraOriginal();
      TirarAtalhos();
      foreach (var p in Process.GetProcessesByName("InterfaceShell")) try { p.Kill(); p.WaitForExit(2000); } catch { } foreach (var n in new[] { "Interface.exe", "InterfaceShell.exe", "Configuracoes.exe", Casca.ExeTarefas, "UniversalStore.exe", "catalogo.json" }) Apagar(Path.Combine(Dir, n)); Casca.Dialogo = false; foreach (var n in new[] { "Dialogo64.dll", "Dialogo32.dll" }) { var c = Path.Combine(Dir, n); if (File.Exists(c)) try { File.Delete(c); } catch { AoReiniciar(c); } } foreach (var v in Directory.GetFiles(Dir, "*.velho")) Apagar(v); if (Process.GetProcessesByName("explorer").Length == 0) Process.Start("explorer.exe"); try { Registry.LocalMachine.DeleteSubKeyTree(Uni, false); } catch { }
Removido = true;
    }
#endif
    public static bool Removido; public static void Limpar() {
      Process.Start(new ProcessStartInfo("cmd.exe", "/d /c ping -n 4 127.0.0.1 >nul & del \"" + Tirar + "\" & rmdir \"" + Dir + "\"") { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
    }
  }

  static class Setup {
    static Window w; static StackPanel corpo; static readonly Dictionary<string, CheckBox> cx = new Dictionary<string, CheckBox>(); static bool ocupado; static Action aoOk, aoNao, tela, antes;
    static Window nomes; static T F<T>(string n) where T : class { return nomes.FindName(n) as T; }
    static System.Windows.Controls.Primitives.UniformGrid grade; static void Sec(string t) { corpo.Children.Add(Ui.Secao(t)); grade = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = new Thickness(-3, 0, -3, 0) }; corpo.Children.Add(grade); }
    static void Um(FrameworkElement e) { grade.Children.Add(new Border { Padding = new Thickness(3, 0, 3, 0), Child = e }); }

    [STAThread]
    static void Main(string[] a) {
      bool novo; var mx = new Mutex(true, "InterfaceKauanSetup", out novo); if (!novo) return;
      var app = new Application(); app.DispatcherUnhandledException += (o, e) => { e.Handled = true; MessageBox.Show(e.Exception.Message, "KShell UI"); }; app.ShutdownMode = ShutdownMode.OnMainWindowClose; Montar(a.Length > 0 && a[0] == "/desinstalar" ? (Action)Perguntar :
#if !SOLOJA
        a.Length > 0 && a[0] == "/atualizar" && Local.Instalado ? (Action)Sozinho :
#endif
        Idioma); app.Run(); if (Local.Removido) Local.Limpar(); GC.KeepAlive(mx);
    }
    // O conteúdo é refeito quando o idioma muda, para textos, fontes e direção valerem em tudo. A janela é sempre a mesma.
    static void Montar(Action qual) {
      tela = qual;
      var app = Application.Current; bool primeira = w == null; app.Resources.MergedDictionaries.Clear(); Ui.AplicarTema(); app.Resources.MergedDictionaries.Add((ResourceDictionary)Ui.Recurso("Tema.xaml")); nomes = (Window)Ui.Recurso("Janela.xaml"); corpo = F<StackPanel>("Corpo"); var ic = F<Image>("Icone");
      if (primeira) { w = nomes; w.Height = Math.Min(w.Height, SystemParameters.WorkArea.Height - 16); w.Width = Math.Min(w.Width, SystemParameters.WorkArea.Width - 16); w.SourceInitialized += (o, e) => Ui.Vidro(w, 2, true); w.Closing += (o, e) => { if (ocupado) e.Cancel = true; }; } else { var c = nomes.Content; nomes.Content = null; w.FlowDirection = nomes.FlowDirection; w.FontFamily = nomes.FontFamily; w.Content = c; }
      #if SOLOJA
      w.Title = F<TextBlock>("Nome").Text = "Universal Store";
#endif
      using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("icone.png")) w.Icon = ic.Source = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
      F<Button>("Min").Click += (o, e) => w.WindowState = WindowState.Minimized; F<Button>("Fecha").Click += (o, e) => w.Close(); F<Button>("Nao").Click += (o, e) => { if (aoNao != null) aoNao(); else w.Close(); }; F<Button>("Ok").Click += (o, e) => { if (aoOk != null) aoOk(); }; F<Button>("Tirar").Click += (o, e) => { antes = tela; Montar(Perguntar); };
      tela(); if (primeira) { app.MainWindow = w; Lugar.SempreCaber(w); w.Show(); } else { w.UpdateLayout(); F<Button>("Ok").Focus(); }
    }
    static void Cab(string t, string s) { F<TextBlock>("Titulo").Text = t; F<TextBlock>("Sub").Text = s; F<TextBlock>("Sub").Visibility = s == "" ? Visibility.Collapsed : Visibility.Visible; corpo.Children.Clear(); corpo.LayoutTransform = Transform.Identity; }
    // As opções aparecem todas de uma vez: se não couberem na altura da janela, encolhem um pouco em vez de ficarem cortadas.
    static void Caber() {
      var v = corpo.Parent as ScrollViewer; if (v == null) return; w.UpdateLayout(); for (double z = .98; z >= .74 && v.ScrollableHeight > 0; z -= .02) { corpo.LayoutTransform = new ScaleTransform(z, z); w.UpdateLayout(); }
    }
    static void Botoes(string ok, Action a, string nao, bool tirar) { aoOk = a; aoNao = null; var b = F<Button>("Ok"); b.Style = Ui.E(/*~*/"BotaoAzul"); b.Content = ok; b.Visibility = ok == null ? Visibility.Collapsed : Visibility.Visible; b.IsDefault = true; var n = F<Button>("Nao"); n.IsDefault = false; n.Content = nao; n.Visibility = nao == null ? Visibility.Collapsed : Visibility.Visible; F<Button>("Tirar").Visibility = tirar ? Visibility.Visible : Visibility.Collapsed; }
    // Apagar pede um clique de propósito: o botão fica vermelho, o Enter cai em Cancelar, e Cancelar volta para a tela de antes.
    static void Confirmar() { var b = F<Button>("Ok"); b.Style = Ui.E(/*~*/"BotaoVermelho"); b.IsDefault = false; F<Button>("Nao").IsDefault = true; if (antes != null) aoNao = () => { var t = antes; antes = null; Montar(t); }; w.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, (Action)(() => F<Button>("Nao").Focus())); }
    static void Op(string k, string ic, string t, string s, bool v) { var c = new CheckBox { IsChecked = v, VerticalAlignment = VerticalAlignment.Center }; Ui.AutomationNome(c, t); cx[k] = c; c.Click += (o, e) => Depender(); Um(Ui.Cartao(ic, t, s, c)); }
#if SOLOJA
    static bool V(string k) { return cx[k].IsChecked == true; } static void Depender() { }
#else
    static bool V(string k) { return cx[k].IsEnabled && cx[k].IsChecked == true; }
    static void Depender() { bool i = cx["interface"].IsChecked == true; foreach (var k in new[] { "iniciar", "bloquear", "pastas" }) cx[k].IsEnabled = i; if (cx["iniciar"].IsChecked == true) { cx["pastas"].IsChecked = true; cx["pastas"].IsEnabled = false; } }

#endif
    static void Idioma() {
      string op = Casca.Op("idioma", ""); if (op == "") op = Tx.DoWindows; Action<string> usar = id => { Tx.Usar(id); F<TextBlock>("Titulo").Text = "Escolha o idioma"; F<Button>("Ok").Content = "Avançar"; F<Button>("Nao").Content = "Cancelar"; F<Button>("Tirar").Content = "Desinstalar"; };
      Cab("Escolha o idioma", ""); Botoes("Avançar", () => { Casca.Por("idioma", Tx.Id); Montar(Escolher); }, "Cancelar", Local.Instalado);
      grade = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 }; corpo.Children.Add(grade); foreach (var x0 in Tx.Idiomas) { var x = x0; var b = new RadioButton { Content = x[1], GroupName = "idioma", Style = Ui.E("Idioma"), IsChecked = x[0] == op }; b.Checked += (o, e) => usar(x[0]); Um(b); } usar(op);
    }
#if SOLOJA
    static void Escolher() {
      bool tem = Local.Instalado; Cab(tem ? "Atualizar a Universal Store" : "Instalar a Universal Store", "Procura, instala, atualiza e remove programas do Winget, Chocolatey, Scoop e outros em um lugar só."); Sec("O que instalar"); Op("mesa", "E8FC", "Atalho na área de trabalho", null, true); Botoes(tem ? "Atualizar agora" : "Instalar", Instalar, "Cancelar", tem);
    }
#else
    // Mostra qual Windows foi encontrado. Os próprios programas usam os ajustes de cada versão.
    static string Sistema() { return Win.Edicao + " " + Reg.Texto(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "DisplayVersion") + " (" + Win.Compilacao + "): " + (Win.Onze ? Tx.G("ajustes do Windows 11") : Tx.G("ajustes do Windows 10")); }
    static void Escolher() {
      if (Win.Build > 0 && Win.Build < 17763) { Cab("Este Windows é antigo demais", "O KShell UI precisa do Windows 10 versão 1809 ou mais novo."); Botoes(null, null, "Fechar", Local.Instalado); return; }
      bool tem = Local.Instalado; Cab(tem ? "Atualizar o KShell UI" : "Instalar o KShell UI", Tx.G("Barra de tarefas, menu Iniciar, explorador de arquivos, Configurações e Universal Store. Nada do Windows é apagado.") + "\n" + Sistema());
      Sec("O que instalar"); Op("interface", "E737", "Barra de tarefas, Iniciar e Arquivos", "Ficam no lugar dos originais", true); Op("store", "E719", "Universal Store", "Novo visual, abre como administrador", true); Op("tarefas", "E9D9", "Gerenciador de Tarefas", "Abre no Ctrl + Alt + Del e no Ctrl + Shift + Esc. O do Windows continua guardado e volta ao desinstalar", Environment.Is64BitOperatingSystem && (!tem || !File.Exists(Path.Combine(Casca.Dir, Casca.ExeTarefas)) || Casca.Tarefas)); Op("mesa", "E8FC", "Atalhos na área de trabalho", "Configurações, Universal Store e Voltar ao Windows original", true);
      Sec("Ao entrar no Windows"); Op("iniciar", "E7B5", "Abrir no lugar da barra e do Iniciar do Windows", "Começa sozinha em cada entrada", true); Op("bloquear", "E72E", "Impedir que o Iniciar e o Pesquisar originais abram", "Voltam se você voltar ao original ou desinstalar", !tem || Casca.Op("bloquear", "1") == "1"); Op("pastas", "E838", "Abrir pastas no novo explorador", "Ao abrir uma pasta ou unidade por outros programas", !tem || Casca.Pastas);
       Depender(); Botoes(tem ? "Atualizar agora" : "Instalar", Instalar, "Cancelar", tem); w.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, (Action)Caber);
    }
#endif
    static void Passos(string tit, List<KeyValuePair<string, Action>> l, Action fim) {
      Cab(tit, "Feche as Configurações e a Universal Store se estiverem abertas."); F<TextBlock>("Sub").Visibility = Visibility.Collapsed; Botoes(null, null, null, false); ocupado = true; var est = new List<ContentControl>();
      foreach (var p in l) { var c = new ContentControl { Focusable = false, VerticalAlignment = VerticalAlignment.Center, Content = Ui.Texto("Aguardando", 12, "Tinta2") }; est.Add(c); corpo.Children.Add(Ui.Cartao(null, p.Key, null, c)); }
      var t = new Thread(() => {
        string erro = null; for (int i = 0; i < l.Count; i++) { int k = i; w.Dispatcher.Invoke((Action)(() => est[k].Content = Ui.Girando("Em andamento"))); try { l[i].Value(); } catch (Exception e) { erro = Ui.Msg(e); } string m = erro; w.Dispatcher.Invoke((Action)(() => est[k].Content = m == null ? Ui.Icone("E73E", 16) : Ui.Icone("E711", 14))); if (erro != null) break; }
        w.Dispatcher.Invoke((Action)(() => { ocupado = false; if (erro != null) { F<TextBlock>("Titulo").Text = "Não deu certo"; F<TextBlock>("Sub").Text = erro; F<TextBlock>("Sub").Visibility = Visibility.Visible; Botoes("Tentar de novo", Escolher, "Fechar", false); } else fim(); }));
      }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    static KeyValuePair<string, Action> P(string n, Action a) { return new KeyValuePair<string, Action>(n, a); }
#if SOLOJA
    static void Instalar() {
      bool mesa = V("mesa"); Passos("Instalando", new List<KeyValuePair<string, Action>> { P("Fechar as versões abertas", Local.Fechar), P("Copiar os programas", Local.Arquivos), P("Criar os atalhos", () => Local.CriarAtalhos(mesa)), P("Abrir sempre como administrador", () => { Casca.TarefaDaLoja(Local.Loja); Casca.IdiomaDaLoja(Tx.Id); }), P("Confiar na assinatura destes programas", () => Local.Confiar(true)) },
        () => { F<TextBlock>("Titulo").Text = "Tudo pronto"; F<TextBlock>("Sub").Text = "Os programas estão no menu Iniciar."; F<TextBlock>("Sub").Visibility = Visibility.Visible; Botoes("Abrir", () => { Process.Start(new ProcessStartInfo(Local.Loja) { UseShellExecute = true }); w.Close(); }, "Fechar", false); });
    }
    static void Perguntar() { Cab("Desinstalar?", "Remove a Universal Store deste computador. Os programas que você instalou por ela continuam."); Botoes("Desinstalar", () => Passos("Desinstalando", new List<KeyValuePair<string, Action>> { P("Remover a Universal Store", Local.Remover) }, () => { F<TextBlock>("Titulo").Text = "Removido"; Botoes(null, null, "Fechar", false); }), "Cancelar", false); Confirmar(); }
#else
    // Atualização pedida pelo próprio KShell UI: mantém tudo como está neste computador e já começa.
    // Quem instala à mão sempre fica com a interface no lugar do Explorer inteiro; a atualização respeita quem voltou ao Explorer pelas Configurações.
    static bool sozinho; static void Sozinho() { sozinho = true; tela = Escolher; Escolher(); if (!cx.ContainsKey("mesa")) return; cx["interface"].IsChecked = Local.Tem("Interface.exe"); cx["store"].IsChecked = Local.Tem("UniversalStore.exe"); cx["mesa"].IsChecked = Local.TemNaMesa; cx["iniciar"].IsChecked = Casca.ComWindows || Casca.Substitui; Depender(); w.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, (Action)Instalar); }
    static void Instalar() {
      var e = new Escolhas { Interface = V("interface"), Store = V("store"), Iniciar = V("iniciar"), Inteiro = V("iniciar") && (!sozinho || Casca.Op("inteiro", "1") == "1"), Bloquear = V("bloquear"), Pastas = V("pastas"), Mesa = V("mesa"), Tarefas = V("tarefas") };
      var l = new List<KeyValuePair<string, Action>> { P("Fechar as versões abertas", () => { Local.Fechar(); Casca.MostrarBarraOriginal(); }), P("Copiar os programas", () => Local.Arquivos(e)), P("Criar os atalhos", () => Local.CriarAtalhos(e)), P("Ajustar a entrada no Windows", () => { Local.Entrada(e); Casca.IdiomaDaLoja(Tx.Id); }), P("Confiar na assinatura destes programas", () => Local.Confiar(true)) }; if (e.Interface) l.Add(P("Abrir a interface", Local.Abrir));
      Passos("Instalando", l, () => { F<TextBlock>("Titulo").Text = "Tudo pronto"; F<TextBlock>("Sub").Text = e.Interface ? (e.Inteiro ? "Saia da conta e entre de novo para ela ficar no lugar do Explorer inteiro. " : "") + "A interface já está aberta. Para voltar ao original, use o botão direito em um espaço vazio da barra ou o atalho Voltar ao Windows original." : "Os programas estão no menu Iniciar."; if (Local.Recusou) F<TextBlock>("Sub").Text += "\n\n" + Tx.G("Assinatura") + ": " + Tx.G("O Windows recusou a alteração."); F<TextBlock>("Sub").Visibility = Visibility.Visible; Botoes("Abrir Configurações", () => { Process.Start(new ProcessStartInfo(Casca.Exe("Configuracoes.exe"), e.Interface ? "/pagina interface" : "") { UseShellExecute = true }); w.Close(); }, "Fechar", false); });
    }
    static void Perguntar() { Cab("Desinstalar?", "Remove a interface, as Configurações e a Universal Store deste computador e devolve a barra, o Iniciar e o Pesquisar do Windows. Os programas que você instalou pela loja continuam."); Botoes("Desinstalar", () => Passos("Desinstalando", new List<KeyValuePair<string, Action>> { P("Devolver o Windows original e remover os programas", Local.Remover) }, () => { F<TextBlock>("Titulo").Text = "Removido"; F<TextBlock>("Sub").Text = "Se o Iniciar original não abrir na hora, saia da conta e entre de novo."; F<TextBlock>("Sub").Visibility = Visibility.Visible; Botoes(null, null, "Fechar", false); }), "Cancelar", false); Confirmar(); }
#endif
  }
}
