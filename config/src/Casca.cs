using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace Config {
  // Ligação entre a interface, o app Configurações e o instalador: onde ficam, opções, início com o Windows e bloqueio dos originais.
  static class Casca {
    public const string Tarefa = "Interface", Run = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", Wl = @"HKCU\Software\Microsoft\Windows NT\CurrentVersion\Winlogon";
    const string Ifeo = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\"; public static readonly string[] Originais = { "StartMenuExperienceHost", "SearchHost", "SearchApp" };
    public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Interface"); } }
    public static string DirAntigo { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Interface"); } }
    public static string Exe(string n) { var p = Path.Combine(Dir, n); return File.Exists(p) ? p : Path.Combine(DirAntigo, n); }
    public static bool Existe { get { return File.Exists(Exe("Interface.exe")); } }
    // As janelas de Arquivos usam o mesmo programa, por isso quem conta é a trava do vigia.
    public const string MarcaBarra = "InterfaceKauanBarra"; static bool Marca(string n) { try { Mutex.OpenExisting(n).Close(); return true; } catch (UnauthorizedAccessException) { return true; } catch { return false; } }
    // A área de trabalho só pode fechar quando não há mais vigia nem barra.
    public static bool AlgumaParte { get { return Rodando || Marca(MarcaBarra); } }
    public static bool Rodando { get { try { Mutex.OpenExisting("InterfaceKauanVigia").Close(); return true; } catch (UnauthorizedAccessException) { return true; } catch { return false; } } }
    public static bool Admin { get { try { return new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator); } catch { return false; } } }

    // ---- opções, no mesmo arquivo que a interface lê
    static string Pasta { get { var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Interface"); Directory.CreateDirectory(d); return d; } }
    static List<string> Linhas() { try { return new List<string>(File.ReadAllLines(Path.Combine(Pasta, "opcoes.txt"))); } catch { return new List<string>(); } }
    public static string Op(string k, string p) { foreach (var x in Linhas()) if (x.StartsWith(k + "=")) return x.Substring(k.Length + 1); return p; }
    public static void Por(string k, object v) { var l = Linhas(); l.RemoveAll(x => x.StartsWith(k + "=")); l.Add(k + "=" + v); File.WriteAllLines(Path.Combine(Pasta, "opcoes.txt"), l); }
    // 77 reabre a interface com as opções novas; 78 devolve a do Windows.
    public static void Sinal(int c) { File.WriteAllText(Path.Combine(Pasta, "sinal.txt"), c + " " + DateTime.Now.Ticks); }
    // Abre sem herdar a permissão de administrador de quem chamou.
    public static void AbrirComum(string f) { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + f + "\"") { UseShellExecute = false }); }

    // ---- início com o Windows
    static int Sch(string a) { try { return Exec.Rodar("schtasks.exe", a).Codigo; } catch { return -1; } }
    // A tarefa abre a interface como administrador sem perguntar. Existe sempre; o que liga e desliga é o disparo na entrada.
    public static bool TemTarefa { get { return Sch("/query /tn " + Tarefa) == 0; } }
    // Só vale se a interface subir mesmo: a tarefa pode aceitar o pedido e falhar depois.
    public static bool RodarTarefa(int seg = 6) { if (Sch("/run /tn " + Tarefa) != 0) return false; for (int i = 0; i < seg * 7; i++) { if (Rodando) return true; Thread.Sleep(150); } return false; }
    public static bool ComWindows {
      get { if (Reg.Texto(Run, "Interface") != "") return true; try { var r = Exec.Rodar("schtasks.exe", "/query /tn " + Tarefa + " /xml"); return r.Codigo == 0 && r.Texto.IndexOf("<LogonTrigger>", StringComparison.Ordinal) >= 0; } catch { return false; } }
      set { Reg.Apagar(Run, "Interface"); if (!Criar(Tarefa, "Interface.exe", "/entrada", true, value) && value) Reg.Gravar(Run, "Interface", "\"" + Exe("Interface.exe") + "\""); Criar(Ajudante, "InterfaceShell.exe", "/ajudante", false, false); TarefasDosApps(); }
    }
    // Loja e Configurações abrem como administrador sem perguntar, venha o atalho de onde vier.
    static void TarefasDosApps() { foreach (var x in new[] { new[] { Elevar.Loja, "UniversalStore.exe" }, new[] { Elevar.Config, "Configuracoes.exe" } }) if (File.Exists(Exe(x[1]))) Criar(x[0], x[1], Elevar.Sinal, true, false); }
    // Universal Store instalada sozinha, sem o resto.
    public static string SoLoja { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Universal Store"); } }
    public static void TarefaDaLoja(string exe) { Criar(Elevar.Loja, exe, Elevar.Sinal, true, false); }
    public static void ApagarTarefaDaLoja() { Sch("/delete /tn \"" + Elevar.Loja + "\" /f"); }
    public const string Ajudante = "Interface Ajudante";
    static bool Criar(string nome, string prog, string args, bool admin, bool aoEntrar) {
      string sid = Conta.Sid, f = Path.Combine(Path.GetTempPath(), "interface-" + Guid.NewGuid().ToString("N") + ".xml");
      try {
        File.WriteAllText(f, "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><RegistrationInfo><Description>KShell UI</Description></RegistrationInfo><Triggers>" + (aoEntrar ? "<LogonTrigger><Enabled>true</Enabled><UserId>" + sid + "</UserId></LogonTrigger>" : "") + "</Triggers><Principals><Principal id=\"Author\"><UserId>" + sid + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>" + (admin ? "HighestAvailable" : "LeastPrivilege") + "</RunLevel></Principal></Principals><Settings><MultipleInstancesPolicy>Parallel</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><AllowHardTerminate>false</AllowHardTerminate><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>4</Priority><IdleSettings><StopOnIdleEnd>false</StopOnIdleEnd><RestartOnIdle>false</RestartOnIdle></IdleSettings></Settings><Actions Context=\"Author\"><Exec><Command>" + System.Security.SecurityElement.Escape(Exe(prog)) + "</Command><Arguments>" + args + "</Arguments></Exec></Actions></Task>", Encoding.Unicode);
        return Sch("/create /tn \"" + nome + "\" /xml \"" + f + "\" /f") == 0 && Sch("/query /tn \"" + nome + "\"") == 0;
      } catch { return false; } finally { try { File.Delete(f); } catch { } }
    }
    // Roda uma vez um programa desta pasta na conta do sistema. O pedido fica na pasta do programa, onde só administrador escreve.
    const string NoSistema = "KShell Redes";
    public static bool RodarNoSistema(string prog, string args) {
#if TESTE
      Process.Start(new ProcessStartInfo(Exe(prog), args) { UseShellExecute = false }); return true;
#else
      string f = Path.Combine(Dir, "redes.xml"); try {
        File.WriteAllText(f, "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><RegistrationInfo><Description>KShell UI</Description></RegistrationInfo><Triggers /><Principals><Principal id=\"Author\"><UserId>S-1-5-18</UserId><RunLevel>HighestAvailable</RunLevel></Principal></Principals><Settings><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT1M</ExecutionTimeLimit><Priority>4</Priority></Settings><Actions Context=\"Author\"><Exec><Command>" + System.Security.SecurityElement.Escape(Exe(prog)) + "</Command><Arguments>" + args + "</Arguments></Exec></Actions></Task>", Encoding.Unicode);
        return Sch("/create /tn \"" + NoSistema + "\" /xml \"" + f + "\" /f") == 0 && Sch("/run /tn \"" + NoSistema + "\"") == 0;
      } catch { return false; } finally { try { File.Delete(f); } catch { } }
#endif
    }
    public static void ApagarNoSistema() { Sch("/delete /tn \"" + NoSistema + "\" /f"); }
    public static void ApagarTarefa() { Reg.Apagar(Run, "Interface"); Sch("/delete /tn " + Tarefa + " /f"); foreach (var t in new[] { Ajudante, NoSistema, Elevar.Loja, Elevar.Config }) Sch("/delete /tn \"" + t + "\" /f"); }
    // "Executar como administrador" marcado em Compatibilidade impede a entrada automática e faz até abrir pasta pedir permissão.
    // Os atalhos acompanham a troca de idioma.
    public static void RenomearAtalhos() { foreach (var k in new[] { /*~*/"Arquivos", /*~*/"Configurações do KShell UI", /*~*/"Voltar ao Windows original" }) { string novo = Tx.G(k); foreach (var d in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.DesktopDirectory }) { string p = Environment.GetFolderPath(d), alvo = Path.Combine(p, novo + ".lnk"); foreach (var t in Tx.Todas(k)) { var v = Path.Combine(p, t + ".lnk"); if (t != novo && File.Exists(v)) try { if (File.Exists(alvo)) File.Delete(alvo); File.Move(v, alvo); } catch { } } } } }
    // A loja guarda o idioma no arquivo dela.
    public static void IdiomaDaLoja(string id) { try { var f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"UniversalStore\opcoes.json"); string s = File.Exists(f) ? File.ReadAllText(f) : "{}"; var r = new System.Text.RegularExpressions.Regex("\"idioma\"\\s*:\\s*\"[^\"]*\""); string n = "\"idioma\":\"" + id + "\""; if (r.IsMatch(s)) s = r.Replace(s, n); else s = s.Trim().Length > 2 ? "{" + n + "," + s.Trim().Substring(1) : "{" + n + "}"; Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllText(f, s, new System.Text.UTF8Encoding(false)); } catch { } }
    public static int LimparCompat() { int c = 0; const string k = @"HKCU\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers"; foreach (var n in new[] { "Interface.exe", "Configuracoes.exe", "UniversalStore.exe" }) { string p = Path.Combine(Dir, n), v = Reg.Texto(k, p); if (v.IndexOf("RUNASADMIN", StringComparison.OrdinalIgnoreCase) < 0) continue; v = v.Replace("RUNASADMIN", "").Trim(); if (v == "" || v == "~") Reg.Apagar(k, p); else Reg.Gravar(k, p, v); c++; } return c; }
// O programa que entra no lugar do Explorer tem nome próprio: assim, marcar compatibilidade na Interface não impede a entrada no Windows.
    public static bool Substitui { get { var v = Reg.Texto(Wl, "Shell"); return v.IndexOf("InterfaceShell.exe", StringComparison.OrdinalIgnoreCase) >= 0 || v.IndexOf("Interface.exe", StringComparison.OrdinalIgnoreCase) >= 0; } set { if (value) { var f = Exe("InterfaceShell.exe"); if (!File.Exists(f)) f = Exe("Interface.exe"); Reg.Gravar(Wl, "Shell", "\"" + f + "\" /casca"); } else if (Substitui) Reg.Apagar(Wl, "Shell"); } }
    public static void ChamarAjudante() { Sch("/run /tn \"" + Ajudante + "\""); }

    // ---- menu Iniciar e Pesquisar originais. Uma regra "negar execução" no arquivo; tudo o mais fica como o Windows deixou, e desfazer é tirar só essa regra.
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateFile(string f, int a, int s, IntPtr q, int c, int g, IntPtr t);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool GetKernelObjectSecurity(IntPtr h, int i, byte[] b, int n, out int p);
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool SetKernelObjectSecurity(IntPtr h, int i, byte[] b);
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr p, int a, out IntPtr t);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern bool LookupPrivilegeValue(string s, string n, out long l);
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct PRIV { public int n; public long luid; public int at; }
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool AdjustTokenPrivileges(IntPtr t, bool d, ref PRIV p, int n, IntPtr a, IntPtr b);
    const int Negar = 0x20; // só execução; leitura continua liberada
    static bool Privilegio() { IntPtr t; if (!OpenProcessToken(Process.GetCurrentProcess().Handle, 0x28, out t)) return false; try { bool ok = true; foreach (var n in new[] { "SeBackupPrivilege", "SeRestorePrivilege" }) { var p = new PRIV { n = 1, at = 2 }; if (!LookupPrivilegeValue(null, n, out p.luid) || !AdjustTokenPrivileges(t, false, ref p, 0, IntPtr.Zero, IntPtr.Zero) || Marshal.GetLastWin32Error() != 0) ok = false; } return ok; } finally { CloseHandle(t); } }
    static List<string> Arquivos() { var l = new List<string>(); string b = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "SystemApps"); try { foreach (var d in Directory.GetDirectories(b)) foreach (var n in Originais) { var f = Path.Combine(d, n + ".exe"); if (File.Exists(f)) l.Add(f); } } catch { } return l; }
    static bool Nossa(GenericAce a) { var c = a as CommonAce; return c != null && c.AceQualifier == AceQualifier.AccessDenied && c.AccessMask == Negar && !c.IsInherited && c.SecurityIdentifier.Value == "S-1-1-0"; }
    static RawSecurityDescriptor LerSd(IntPtr h) { int n; GetKernelObjectSecurity(h, 4, null, 0, out n); if (n <= 0) return null; var b = new byte[n]; return GetKernelObjectSecurity(h, 4, b, n, out n) ? new RawSecurityDescriptor(b, 0) : null; }
    static bool Negado(string f) { var h = CreateFile(f, 0x20000, 7, IntPtr.Zero, 3, 0x2000000, IntPtr.Zero); if (h == (IntPtr)(-1)) return false; try { var s = LerSd(h); if (s == null || s.DiscretionaryAcl == null) return false; foreach (var a in s.DiscretionaryAcl) if (Nossa(a)) return true; return false; } finally { CloseHandle(h); } }
    static bool Regra(string f, bool on) {
      var h = CreateFile(f, 0x60000, 7, IntPtr.Zero, 3, 0x2000000, IntPtr.Zero); if (h == (IntPtr)(-1)) return false;
      try {
        var s = LerSd(h); if (s == null || s.DiscretionaryAcl == null) return false; var acl = s.DiscretionaryAcl; int tem = 0; for (int i = acl.Count - 1; i >= 0; i--) if (Nossa(acl[i])) { tem++; if (!on) acl.RemoveAce(i); }
        if (on ? tem > 0 : tem == 0) return true; if (on) acl.InsertAce(0, new CommonAce(AceFlags.None, AceQualifier.AccessDenied, Negar, new System.Security.Principal.SecurityIdentifier("S-1-1-0"), false, null));
        var b = new byte[s.BinaryLength]; s.GetBinaryForm(b, 0); return SetKernelObjectSecurity(h, 4, b);
      } finally { CloseHandle(h); }
    }
    public static bool Bloqueado { get { var l = Arquivos(); foreach (var f in l) if (!Negado(f)) return false; return l.Count > 0; } }
    static bool AlgumNegado { get { foreach (var f in Arquivos()) if (Negado(f)) return true; return false; } }
    // Precisa de administrador nos dois sentidos.
    public static bool Bloquear(bool on) { if (!on && !AlgumNegado) return true; if (!Admin || !Privilegio()) return false; bool ok = true; var l = Arquivos(); foreach (var f in l) if (!Regra(f, on)) ok = false; return ok && (l.Count > 0 || !on); }
    // O método anterior (chaves "Debugger") não tinha efeito neste Windows; some com o que ele deixou.
    public static void LimparAntigo() { foreach (var n in Originais) try { using (var k = Registry.LocalMachine.OpenSubKey(Ifeo + n + ".exe", true)) { if (k == null) continue; if ((k.GetValue("Debugger") as string ?? "").EndsWith("systray.exe", StringComparison.OrdinalIgnoreCase)) k.DeleteValue("Debugger", false); if (k.ValueCount + k.SubKeyCount > 0) continue; } Registry.LocalMachine.DeleteSubKey(Ifeo + n + ".exe", false); } catch { } }
    // ---- gerenciador de tarefas. O Windows abre o programa registrado aqui sempre que alguém pede o Taskmgr.exe; o arquivo original não é tocado.
    // Se já havia outro substituto registrado, ele fica guardado e volta quando o nosso sai.
    public const string ExeTarefas = "KShellTaskmgr.exe"; const string AntesTarefas = "KShellAntes";
    public static bool Tarefas {
      get { return Reg.Texto(@"HKLM\" + Ifeo + "taskmgr.exe", "Debugger").IndexOf(ExeTarefas, StringComparison.OrdinalIgnoreCase) >= 0; }
      set {
        if (value == Tarefas && !value) return; if (value && !Environment.Is64BitOperatingSystem) throw new Falha("O Gerenciador de Tarefas do KShell UI precisa do Windows de 64 bits."); if (!Admin) throw new Falha("É preciso ser administrador para trocar o Gerenciador de Tarefas."); string f = Path.Combine(Dir, ExeTarefas);
        if (value) { if (!File.Exists(f)) throw new Falha("O Gerenciador de Tarefas do KShell UI não está instalado."); using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default)) using (var k = b.CreateSubKey(Ifeo + "taskmgr.exe")) { var a = k.GetValue("Debugger") as string; if (!string.IsNullOrEmpty(a) && a.IndexOf(ExeTarefas, StringComparison.OrdinalIgnoreCase) < 0) k.SetValue(AntesTarefas, a); k.SetValue("Debugger", "\"" + f + "\""); } return; }
        using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default)) { using (var k = b.OpenSubKey(Ifeo + "taskmgr.exe", true)) { if (k == null) return; var a = k.GetValue(AntesTarefas) as string; k.DeleteValue(AntesTarefas, false); if (!string.IsNullOrEmpty(a)) { k.SetValue("Debugger", a); return; } k.DeleteValue("Debugger", false); if (k.ValueCount + k.SubKeyCount > 0) return; } b.DeleteSubKey(Ifeo + "taskmgr.exe", false); }
      }
    }
    public static int Encerrar() { int c = 0; foreach (var n in Originais) foreach (var p in Process.GetProcessesByName(n)) try { p.Kill(); c++; } catch { } return c; }
    public static bool OriginaisAbertos { get { foreach (var n in Originais) if (Process.GetProcessesByName(n).Length > 0) return true; return false; } }

    // ---- pastas abrem no explorador da interface
    const string Verbo = "abrirInterface"; static readonly string[] Classes = { "Directory", "Drive" };
    // Janelas de abrir e salvar dos outros programas. Vale só para esta conta e some ao desligar.
    static readonly string[] Dialogos = { "{DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7}", "{C0B4E2F3-BA21-4773-8DBA-335EC946EB8B}" };
    static IEnumerable<string[]> ChavesDialogo() { foreach (var d in Dialogos) { yield return new[] { @"Software\Classes\CLSID\" + d, "Dialogo64.dll" }; yield return new[] { @"Software\Classes\WOW6432Node\CLSID\" + d, "Dialogo32.dll" }; } }
    public static bool Dialogo {
      get { return Reg.Texto(@"HKCU\Software\Classes\CLSID\" + Dialogos[0] + @"\InprocServer32", "").EndsWith("Dialogo64.dll", StringComparison.OrdinalIgnoreCase); }
      set { foreach (var c in ChavesDialogo()) { string k = c[0] + @"\InprocServer32"; if (value) { string dll = Path.Combine(Dir, c[1]); if (!File.Exists(dll)) continue; using (var r = Registry.CurrentUser.CreateSubKey(k)) { r.SetValue("", dll); r.SetValue("ThreadingModel", "Apartment"); } } else { bool nossa; using (var r = Registry.CurrentUser.OpenSubKey(k)) nossa = r != null && (r.GetValue("") as string ?? "").EndsWith(c[1], StringComparison.OrdinalIgnoreCase); if (nossa) Registry.CurrentUser.DeleteSubKeyTree(c[0], false); } } }
    }
    public static bool Pastas {
      get { return Reg.Texto(@"HKCU\Software\Classes\Directory\shell", "") == Verbo; }
      set {
        foreach (var c in Classes) { string k = @"Software\Classes\" + c + @"\shell"; if (value) { using (var r = Registry.CurrentUser.CreateSubKey(k)) r.SetValue("", Verbo); using (var r = Registry.CurrentUser.CreateSubKey(k + "\\" + Verbo)) r.SetValue("", "Abrir em Arquivos"); using (var r = Registry.CurrentUser.CreateSubKey(k + "\\" + Verbo + "\\command")) r.SetValue("", "\"" + Exe("Interface.exe") + "\" /pasta \"%1\""); } else { using (var r = Registry.CurrentUser.OpenSubKey(k, true)) if (r != null) { if ((r.GetValue("") as string) == Verbo) r.DeleteValue("", false); r.DeleteSubKeyTree(Verbo, false); } } }
        // "Mostrar na pasta" e vários programas pedem estes dois verbos pelo nome. DelegateExecute vazio anula o do Explorer.
        foreach (var v in new[] { "open", "explore" }) { string k = @"Software\Classes\Folder\shell\" + v, c = k + "\\command"; if (value) using (var r = Registry.CurrentUser.CreateSubKey(c)) { r.SetValue("", "\"" + Exe("Interface.exe") + "\" /pasta \"%1\""); r.SetValue("DelegateExecute", ""); } else { bool nossa; using (var r = Registry.CurrentUser.OpenSubKey(c)) nossa = r != null && (r.GetValue("") as string ?? "").IndexOf("Interface.exe\" /pasta", StringComparison.OrdinalIgnoreCase) >= 0; if (nossa) Registry.CurrentUser.DeleteSubKeyTree(k, false); } }
        Win.SHChangeNotify(0x8000000, 0, IntPtr.Zero, IntPtr.Zero);
      }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr d, string c, string t);
    public static void MostrarBarraOriginal() { IntPtr h = IntPtr.Zero; while ((h = FindWindowEx(IntPtr.Zero, h, "Shell_TrayWnd", null)) != IntPtr.Zero) Win.ShowWindow(h, 5); }
    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)] static extern int NetUserGetInfo(string s, string u, int n, out IntPtr b);
    [DllImport("netapi32.dll")] static extern int NetApiBufferFree(IntPtr b);
    // Nome completo da conta, como o menu Iniciar mostra.
    public static string NomeCompleto() { IntPtr b = IntPtr.Zero; try { if (NetUserGetInfo(null, Environment.UserName, 10, out b) != 0) return ""; return (Marshal.PtrToStringUni(Marshal.ReadIntPtr(b, IntPtr.Size * 3)) ?? "").Trim(); } catch { return ""; } finally { if (b != IntPtr.Zero) try { NetApiBufferFree(b); } catch { } } }
  }
}
