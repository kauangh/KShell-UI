using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace Config {
  static class Prog {
    public const string Arq = "arquivos:", IdArq = "Kauan.Interface.Arquivos"; public static bool Saindo, Completo; const string Wl = @"HKCU\Software\Microsoft\Windows NT\CurrentVersion\Winlogon", Run = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run";
    [DllImport("user32.dll")] static extern bool LockWorkStation();
    [DllImport("user32.dll")] static extern bool ExitWindowsEx(int f, int r);
    [DllImport("powrprof.dll")] static extern bool SetSuspendState(bool h, bool f, bool d);
    [DllImport("user32.dll")] static extern void keybd_event(byte v, byte s, int f, IntPtr e);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")] static extern bool SetShellWindow(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr OpenEvent(int a, bool i, string n);
    [DllImport("kernel32.dll")] static extern bool SetEvent(IntPtr h);
    public static string Exe { get { return System.Reflection.Assembly.GetExecutingAssembly().Location; } }

    [STAThread]
    static int Main(string[] a) {
      AppDomain.CurrentDomain.UnhandledException += (o, e) => Dados.Erro(e.ExceptionObject as Exception ?? new Exception("erro")); string m = a.Length > 0 ? a[0].ToLower() : "";
      if (m == "/redes") return a.Length > 2 ? Wifi.Entregar(a[1], a[2]) : 2; if (m == "/restaurar") return Restaurar(); if (m == "/versao") try { return Atualiza.Rodar(a.Length > 1 && a[1] == "agora"); } catch (Exception e) { Dados.Erro(e); return 3; }
#if TESTE
      if (m == "/moldura") { File.WriteAllText(@"C:\moldura.txt", Sh.ProvaMoldura()); return 0; }
#endif
#if TESTE
      if (m == "/provas") { Novo(); Mais.Provas(a[1]); return 0; }
#endif
      if (m == "/escolher") { try { return a.Length > 2 ? Janela.Escolher(a[1], a[2]) : 2; } catch (Exception e) { Dados.Erro(e); return 2; } } if (m == "/pasta") return Pasta(a.Length > 1 ? a[1] : null); if (m == "/arquivos") System.Threading.ThreadPool.QueueUserWorkItem(_ => Zips.Limpar()); if (m == "/arquivos") return Janela.Rodar(a.Length > 1 ? a[1] : null, a.Length > 2 ? a[2] : null, false); if (m == "/barra") { Completo = a.Length > 1 && a[1] == "completo"; return Interface(); } if (m == "/mesa") return Mesa.Rodar(); if (m == "/casca" || m == "/ajudante") return Ajudar(m == "/casca");
      // Aberta sem administrador: passa a vez para a tarefa, que já tem a permissão e não pergunta.
      if (!Casca.Admin && !Casca.Rodando && Casca.TemTarefa && Casca.RodarTarefa()) return 0; return Vigiar(SemExplorer);
    }
    // O modo completo só vale quando o Explorer não está cuidando da área de trabalho.
    static bool SemExplorer { get { return Casca.Substitui && Jans.BarraOriginal() == IntPtr.Zero; } }

    // Entra no lugar do Explorer como usuário comum, chama a interface com administrador e passa a abrir os programas para ela.
    static int Ajudar(bool entrada) {
      bool novo; var mx = new Mutex(true, "InterfaceKauanAjudante", out novo); if (!novo) return 0;
      if (entrada) {
        foreach (var n in new[] { "msgina: ShellReadyEvent", "ShellDesktopSwitchEvent" }) { var h = OpenEvent(2, false, n); if (h != IntPtr.Zero) SetEvent(h); }
        if ((GetAsyncKeyState(0x10) & 0x8000) != 0) { Casca.Substitui = false; Process.Start(Environment.ExpandEnvironmentVariables(@"%WINDIR%\explorer.exe")); if (Casca.Bloqueado) { Thread.Sleep(4000); Restaurar(); } return 0; }
        // Se a tarefa não subir, abre assim mesmo, sem administrador, para nunca sobrar uma tela vazia.
        var t = new Thread(() => { try { if (!Casca.Rodando && !Casca.RodarTarefa(25)) Vigiar(true); } catch (Exception e) { Dados.Erro(e); } }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start();
      }
      Comum.Servir(); GC.KeepAlive(mx); return 0;
    }

    static int Restaurar() {
      Casca.Substitui = false; if (Casca.Rodando) { Casca.Sinal(78); for (int i = 0; i < 60 && Casca.Rodando; i++) Thread.Sleep(200); }
      if (!Casca.Bloquear(false)) { if (Casca.Admin) return 1; try { Process.Start(new ProcessStartInfo(Exe, "/restaurar") { UseShellExecute = true, Verb = "runas" }); } catch { } } Barra.Original(true); return 0;
    }

    // Processo leve que acompanha a interface. Se ela cair, abre de novo; se cair demais, devolve o Windows original.
    // Campos, e não variáveis: numa variável o .NET pode descartar a marca numa limpeza de memória, com o programa ainda aberto.
    static Mutex marcaVigia, marcaBarra;
    static int Vigiar(bool completo) {
      bool novo; marcaVigia = new Mutex(true, "InterfaceKauanVigia", out novo); if (!novo) return 0; try { if (Casca.Admin) Casca.LimparCompat(); } catch (Exception e) { Dados.Erro(e); }
      System.Threading.ThreadPool.QueueUserWorkItem(_ => Localizacao.DevolverSobra()); Atualiza.Vigiar(); var quedas = new List<DateTime>(); while (true) {
        Process p; try { p = Process.Start(new ProcessStartInfo(Exe, "/barra" + (completo ? " completo" : "")) { UseShellExecute = false }); } catch (Exception e) { Dados.Erro(e); Devolver(completo); return 1; } p.WaitForExit(); int c = p.ExitCode; if (c == 77) continue; if (c == 79) return 0; if (c == 0 || c == 78) { Devolver(completo && c == 78); return 0; }
        quedas.Add(DateTime.Now); quedas.RemoveAll(x => (DateTime.Now - x).TotalSeconds > 60); if (quedas.Count >= 3) { Devolver(completo); return 1; } Thread.Sleep(400);
      }
    }
    public static void Casa(IntPtr h) { try { SetShellWindow(h); } catch { } }
    static void Devolver(bool completo) { Completo = false; Mesa.Encerrar(); try { Casca.Bloquear(false); } catch (Exception e) { Dados.Erro(e); } if (completo) { try { Reg.Apagar(Wl, "Shell"); } catch { } if (!Comum.Explorer()) Process.Start(Environment.ExpandEnvironmentVariables(@"%WINDIR%\explorer.exe")); } else Barra.Original(true); }

    // O app Configurações deixa um recado neste arquivo quando uma opção muda. Consultar a data é barato e não depende de avisos do sistema de arquivos.
    static DateTime visto; static string Recado_ { get { return Path.Combine(Dados.Pasta, "sinal.txt"); } }
    public static void Marcar() { visto = File.GetLastWriteTimeUtc(Recado_); Completo = true; }
    public static void Escutar() { if (Saindo) return; var d = File.GetLastWriteTimeUtc(Recado_); if (d == visto) return; string s; try { s = File.ReadAllText(Recado_); } catch { return; } if (s == "") return; visto = d; if (s.StartsWith("77")) Sair(77); else if (s.StartsWith("78")) Sair(78); }

    static int Interface() {
      bool nb; marcaBarra = new Mutex(false, Casca.MarcaBarra, out nb);
      visto = File.GetLastWriteTimeUtc(Recado_); Telas.Iniciar(); if (!Completo) { for (int i = 0; i < 400 && Jans.BarraOriginal() == IntPtr.Zero && !Teste; i++) Thread.Sleep(100); Barra.Original(false); }
      if (Dados.Op("bloquear", "0") == "1") try { Casca.Bloquear(true); Casca.Encerrar(); } catch (Exception e) { Dados.Erro(e); }
      Jans.SetCurrentProcessExplicitAppUserModelID("Kauan.Interface"); if (Reg.Num(@"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 1) != Reg.Num(@"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1)) { }
      Ui.ChaveModo = "SystemUsesLightTheme"; var app = Novo(); Ui.AoRecado = s => Balao.Mostrar(null, s); app.ShutdownMode = ShutdownMode.OnExplicitShutdown; new Iniciar(); new Rapido(); new Avisos(); if (Completo) { Jans.Esconder(); Mesa.Chamar(); Bandeja.Aviso = Balao.Mostrar; } var b = new Barra(); b.Show(); Teclas.Iniciar(); Apps.Atualizar(); if (Completo && Primeira()) Partida(); app.SessionEnding += (o, e) => { Saindo = true; Environment.ExitCode = 79; app.Shutdown(79); };
      if (Dados.Op("ola", "") == "") { Dados.Por("ola", 1); Balao.Mostrar("Sua interface está ativa", "Clique com o botão direito em um espaço vazio da barra para mudar a aparência ou voltar para a barra do Windows."); } try { Environment.ExitCode = 0; return app.Run(); } finally { Teclas.Parar(); Bandeja.Parar(); if (!Completo) Barra.Original(true); }
    }
    public static Application Novo() {
      var app = new Application(); app.DispatcherUnhandledException += (o, e) => { e.Handled = true; Dados.Erro(e.Exception); Ui.Recado("Algo deu errado: " + Ui.Msg(e.Exception)); }; Ui.AplicarTema(); foreach (var r in new[] { "Tema.xaml", "Tema2.xaml" }) app.Resources.MergedDictionaries.Add((ResourceDictionary)Ui.Recurso(r)); return app;
    }
    public static void Sair(int c) { Saindo = true; Application.Current.Shutdown(c); }
    public static void VoltarOriginal() { if (Completo && !Caixa.Perguntar(null, "Voltar para a interface do Windows?", "O Explorer original volta agora e também nas próximas vezes que você entrar.", "Voltar")) return; Sair(78); }

#if TESTE
    const bool Teste = true;
#else
    const bool Teste = false;
#endif
    // Sem o Explorer, é a casca que abre os programas da inicialização.
    // A chave volátil some ao sair da conta: reabrir a barra não abre de novo os programas da inicialização.
    static bool Primeira() { try { using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\InterfaceSessao", Microsoft.Win32.RegistryKeyPermissionCheck.ReadWriteSubTree, Microsoft.Win32.RegistryOptions.Volatile)) { if (k.GetValue("partida") != null) return false; k.SetValue("partida", 1); return true; } } catch (Exception e) { Dados.Erro(e); return true; } }
    static void Partida() {
      Ui.Fundo(() => { Thread.Sleep(2500); foreach (var r in new[] { "HKLM", "HKCU" }) { string ap = r + @"\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\"; Func<string, string, bool> ok = (c, n) => { var b = Reg.Ler(ap + c, n) as byte[]; return b == null || b.Length == 0 || (b[0] & 1) == 0; }; foreach (var k in new[] { new[] { @"\Software\Microsoft\Windows\CurrentVersion\Run", "Run" }, new[] { @"\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "Run32" } }) { if (r == "HKCU" && k[1] == "Run32") continue; foreach (var n in Reg.Nomes(r + k[0])) { if (n == "" || !ok(k[1], n)) continue; try { string f, x; Exec.Separar(Reg.Texto(r + k[0], n), out f, out x); Sh.Abrir(f, x); } catch (Exception e) { Dados.Erro(e); } } } string d = Environment.GetFolderPath(r == "HKCU" ? Environment.SpecialFolder.Startup : Environment.SpecialFolder.CommonStartup); if (Directory.Exists(d)) foreach (var f in Directory.GetFiles(d)) { if (f.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase) || !ok("StartupFolder", Path.GetFileName(f))) continue; try { Sh.Abrir(f); } catch (Exception e) { Dados.Erro(e); } } } return 0; }, _ => { });
    }

    // Pasta aberta por outro programa. O Painel de Controle não é uma pasta de arquivos: continua no Explorer.
    static int Pasta(string p) {
      if (p != null && System.Text.RegularExpressions.Regex.IsMatch(p, @"^(shell:)?::\{(26EE0668-A00A-44D7-9371-BEB064C98683|21EC2020-3AEA-1069-A2DD-08002B30309D|5399E694-6CE5-4D6C-8FCE-1D8870FDCBA0)\}", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) try {
        // Se o Explorer devolver o mesmo pedido, não fica indo e voltando.
        string f = Path.Combine(Dados.Pasta, "painel.txt"); bool volta = File.Exists(f) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalSeconds < 6 && File.ReadAllText(f) == p; if (!volta) { File.WriteAllText(f, p); Process.Start(new ProcessStartInfo(Environment.ExpandEnvironmentVariables(@"%WINDIR%\explorer.exe"), "\"" + (p.StartsWith("::") ? "shell:" : "") + p + "\"") { UseShellExecute = false }); return 0; }
      } catch (Exception e) { Dados.Erro(e); }
      return Janela.Rodar(p, null, true);
    }
    public static void Arquivos(string p, string sel = null) { string a = "/arquivos" + (p == null ? "" : " \"" + p.TrimEnd('\\') + (p.EndsWith(":\\") ? "\\\\" : "") + "\"") + (p == null || sel == null ? "" : " \"" + sel + "\""); if (Casca.Admin && Comum.Abrir(Exe, a, null)) return; Process.Start(new ProcessStartInfo(Exe, a) { UseShellExecute = false }); }
    static void Tecla(params byte[] k) { Teclas.Pausa = true; foreach (var x in k) keybd_event(x, 0, 0, IntPtr.Zero); for (int i = k.Length - 1; i >= 0; i--) keybd_event(k[i], 0, 2, IntPtr.Zero); Application.Current.Dispatcher.BeginInvoke((Action)(() => Teclas.Pausa = false), System.Windows.Threading.DispatcherPriority.ApplicationIdle); }
    static List<IntPtr> baixas; public static void AreaTrabalho() { Painel.FecharTodos(); if (!Completo) { Tecla(0x5B, 0x44); return; } if (baixas != null && baixas.Exists(x => Jans.IsWindow(x) && Jans.IsIconic(x))) { baixas.Reverse(); foreach (var h in baixas) if (Jans.IsWindow(h)) Jans.ShowWindowAsync(h, 9); baixas = null; return; } baixas = new List<IntPtr>(); foreach (var j in Jans.Listar()) if (!Jans.IsIconic(j.H)) { baixas.Add(j.H); Jans.Minimizar(j.H); } }
    public static void VisaoTarefas() { Painel.FecharTodos(); if (Completo) keybd_event(0x12, 0, 0, IntPtr.Zero); if (Completo) { keybd_event(0x11, 0, 0, IntPtr.Zero); keybd_event(9, 0, 0, IntPtr.Zero); keybd_event(9, 0, 2, IntPtr.Zero); keybd_event(0x11, 0, 2, IntPtr.Zero); keybd_event(0x12, 0, 2, IntPtr.Zero); } else Tecla(0x5B, 9); }
    public static void DialogoExecutar() { Painel.FecharTodos(); Config.Executar.Mostrar(); }
    public static void Executar(string q, bool admin = false) {
      string f, a = "", dir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), verbo = admin ? "runas" : null; q = Environment.ExpandEnvironmentVariables(q.Trim()); string limpo = q.Trim('"'); if (Directory.Exists(limpo)) { Arquivos(limpo); return; } if (File.Exists(limpo)) { Sh.Abrir(limpo, null, verbo, Path.GetDirectoryName(Path.GetFullPath(limpo))); return; }
      if (q.StartsWith("\"")) Exec.Separar(q, out f, out a); else {
        // Caminho com espaços sem aspas: vale o começo que for um arquivo de verdade.
        f = null; for (int k = q.IndexOf(' '); k > 0 && f == null; k = q.IndexOf(' ', k + 1)) foreach (var x in new[] { "", ".exe" }) { string p = q.Substring(0, k); if (p.IndexOf('\\') >= 0 && File.Exists(p + x)) { f = p + x; a = q.Substring(k + 1); break; } } int i = q.IndexOf(' '); if (f == null) { f = i < 0 || q.StartsWith("shell:", StringComparison.OrdinalIgnoreCase) ? q : q.Substring(0, i); a = f == q ? "" : q.Substring(i + 1); } }
      Sh.Abrir(f, a, verbo, dir);
    }
    public static void Comando(string c) {
      if (c.StartsWith("config:")) { Dados.Config(c.Substring(7)); return; } if (c.StartsWith("terminal")) { bool ad = c.EndsWith("admin"); string wt = Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\Microsoft\WindowsApps\wt.exe"); Sh.Abrir(File.Exists(wt) ? wt : "powershell.exe", null, ad ? "runas" : null, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)); return; }
      if (c == "arq") Arquivos(null); else if (c == "executar") DialogoExecutar(); else if (c == "bloquear") LockWorkStation(); else if (c == "sair") ExitWindowsEx(0, 0); else if (c == "suspender") SetSuspendState(false, false, false); else if (c == "desligar") Exec.Rodar("shutdown.exe", "/s /hybrid /t 0"); else if (c == "reiniciar") Exec.Rodar("shutdown.exe", "/r /t 0"); else Sh.Abrir(c);
    }
    public static void MenuEnergia(ItemsControl m) { foreach (var x in new[] { "Bloquear|bloquear|E72E", "Sair|sair|F3B1", "Suspender|suspender|E708", "Desligar|desligar|E7E8", "Reiniciar|reiniciar|E777" }) { var p = x.Split('|'); Mn.Item(m, p[0], p[2], () => { Painel.FecharTodos(); Comando(p[1]); }); } }
  }

  // Tecla Windows e atalhos. Só o toque isolado e os atalhos daqui são tratados; o resto segue para o Windows.
  static class Teclas {
    delegate IntPtr Gancho(int c, IntPtr w, IntPtr l);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int t, Gancho g, IntPtr m, int th);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int c, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern void keybd_event(byte v, byte s, int f, IntPtr e);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string s);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    static Gancho g; static IntPtr h; static bool win, usada; static int engolida; public static bool Pausa;
    public static void Iniciar() { g = Tratar; h = SetWindowsHookEx(13, g, GetModuleHandle(null), 0); } public static void Parar() { if (h != IntPtr.Zero) UnhookWindowsHookEx(h); h = IntPtr.Zero; }
    static IntPtr Tratar(int c, IntPtr w, IntPtr l) {
      if (c < 0 || Pausa) return CallNextHookEx(h, c, w, l); int k = Marshal.ReadInt32(l), f = Marshal.ReadInt32(l, 8); if ((f & 0x10) != 0) return CallNextHookEx(h, c, w, l); bool desce = (int)w == 0x100 || (int)w == 0x104;
      if (k == 0x5B || k == 0x5C) { if (desce) { if (!win) { win = true; usada = false; } } else { win = false; if (!usada) { keybd_event(0xE8, 0, 0, IntPtr.Zero); keybd_event(0xE8, 0, 2, IntPtr.Zero); Fazer(() => { if (Config.Iniciar.Eu.IsVisible) Config.Iniciar.Eu.Fechar(); else Config.Iniciar.Eu.Abrir(); }); } } return CallNextHookEx(h, c, w, l); }
      if (!desce && k == engolida) { engolida = 0; return (IntPtr)1; } if (!win || !desce) return CallNextHookEx(h, c, w, l); usada = true; if ((GetAsyncKeyState(0x10) | GetAsyncKeyState(0x11) | GetAsyncKeyState(0x12)) < 0) return CallNextHookEx(h, c, w, l); Action a = null;
      switch (k) { case 0x45: a = () => Prog.Arquivos(null); break; case 0x41: a = () => Rapido.Eu.Alternar(); break; case 0x4E: a = () => Avisos.Eu.Alternar(); break; case 0x53: case 0x51: a = () => { if (!Config.Iniciar.Eu.IsVisible) Config.Iniciar.Eu.Abrir(); }; break; case 0x49: a = () => Dados.Config("inicio"); break; case 0x44: if (Prog.Completo) a = Prog.AreaTrabalho; break; case 0x52: a = Prog.DialogoExecutar; break; case 9: if (Prog.Completo) a = Prog.VisaoTarefas; break; default: if (k >= 0x31 && k <= 0x39) a = () => Barra.Eu.Numero(k - 0x31); break; }
      if (a == null) return CallNextHookEx(h, c, w, l); engolida = k; keybd_event(0xE8, 0, 0, IntPtr.Zero); keybd_event(0xE8, 0, 2, IntPtr.Zero); Fazer(a); return (IntPtr)1;
    }
    static void Fazer(Action a) { Application.Current.Dispatcher.BeginInvoke((Action)(() => Ui.Tentar(a))); }
  }
}
