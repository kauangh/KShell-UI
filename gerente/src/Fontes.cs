using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Windows.Media;

namespace Config {
  // O que as partes emprestadas da interface esperam encontrar.
  static class Dados {
    static string Arq(string n) { var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Interface"); Directory.CreateDirectory(d); return Path.Combine(d, n); }
    public static List<string> Ler(string n) { try { return new List<string>(File.ReadAllLines(Arq(n + ".txt"))); } catch { return null; } }
    public static void Gravar(string n, IEnumerable<string> l) { try { File.WriteAllLines(Arq(n + ".txt"), l); } catch { } }
    static readonly HashSet<string> ja = new HashSet<string>();
    public static void Erro(Exception e) { lock (ja) if (!ja.Add(e.Message)) return; try { File.AppendAllText(Arq("erros.log"), DateTime.Now + " [gerenciador]\r\n" + e + "\r\n\r\n"); } catch { } }
  }
  static class Sh {
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool SHObjectProperties(IntPtr h, int t, string n, string p);
    public static void Abrir(string arq, string args = null, string verbo = null, string dir = null) { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(arq, args ?? "") { UseShellExecute = true, Verb = verbo ?? "", WorkingDirectory = dir ?? "" }); } catch (System.ComponentModel.Win32Exception e) { if (e.NativeErrorCode == 1223) return; throw new Falha(e.NativeErrorCode == 2 || e.NativeErrorCode == 3 ? Tx.G("O arquivo ou o atalho não foi encontrado.") : e.Message); } }
    // Sem herdar a permissão de administrador do gerenciador. Se a interface e o Explorer estiverem fora do ar, abre mesmo assim: pode ser justamente para trazê-los de volta.
    public static void Comum_(string arq, string args = null, string dir = null) { bool ok = false; try { ok = Comum.Abrir(arq, args, dir); } catch (Falha) { throw; } catch (Exception e) { Dados.Erro(e); } if (!ok) Abrir(arq, args, null, dir); }
    // Mesmo caminho que os outros programas usam para mostrar um arquivo na pasta.
    public static void Mostrar(string f) { if (Casca.Pastas) Comum_(Casca.Exe("Interface.exe"), "/arquivos \"" + Path.GetDirectoryName(f) + "\" \"" + Path.GetFileName(f) + "\""); else System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + f + "\""); }
    public static void Propriedades(string f) { SHObjectProperties(IntPtr.Zero, 2, f, null); }
  }

  class Servico {
    public string Nome, Titulo, Grupo = "", Desc = ""; public int Pid, Estado; public bool Para;
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr OpenSCManagerW(string m, string d, int a);
    [DllImport("advapi32.dll")] static extern bool CloseServiceHandle(IntPtr h);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool EnumServicesStatusExW(IntPtr h, int i, int t, int s, IntPtr b, int n, out int p, out int q, ref int r, string g);
    public string EstadoTexto { get { return Estado == 1 ? Tx.G("Parado") : Estado == 2 ? Tx.G("Iniciando") : Estado == 3 ? Tx.G("Parando") : Estado == 4 ? Tx.G("Em execução") : Tx.G("Em pausa"); } }
    public static List<Servico> Listar() {
      var l = new List<Servico>(); var h = OpenSCManagerW(null, null, 4); if (h == IntPtr.Zero) throw Nt.Erro(); IntPtr b = IntPtr.Zero;
      try { int n = 0, q, r = 0; EnumServicesStatusExW(h, 0, 0x30, 3, IntPtr.Zero, 0, out n, out q, ref r, null); int t = n + 16384; b = Marshal.AllocHGlobal(t); r = 0; if (!EnumServicesStatusExW(h, 0, 0x30, 3, b, t, out n, out q, ref r, null)) throw Nt.Erro(); int z = IntPtr.Size == 8 ? 56 : 44, o = IntPtr.Size * 2;
        for (int i = 0; i < q; i++) { var p = IntPtr.Add(b, i * z); l.Add(new Servico { Nome = Marshal.PtrToStringUni(Marshal.ReadIntPtr(p)), Titulo = Marshal.PtrToStringUni(Marshal.ReadIntPtr(p, IntPtr.Size)), Estado = Marshal.ReadInt32(p, o + 4), Para = (Marshal.ReadInt32(p, o + 8) & 1) != 0, Pid = Marshal.ReadInt32(p, o + 28) }); }
      } finally { if (b != IntPtr.Zero) Marshal.FreeHGlobal(b); CloseServiceHandle(h); } return l;
    }
    static readonly Dictionary<string, string> grupos = new Dictionary<string, string>();
    public void ComGrupo() { lock (grupos) if (!grupos.TryGetValue(Nome, out Grupo)) { string c = Reg.Texto(@"HKLM\SYSTEM\CurrentControlSet\Services\" + Nome, "ImagePath"); int i = c.IndexOf("svchost.exe -k ", StringComparison.OrdinalIgnoreCase); Grupo = i < 0 ? "" : c.Substring(i + 15).Split(' ')[0]; grupos[Nome] = Grupo; } }
    static void Esperar(ServiceController s, ServiceControllerStatus e) { try { s.WaitForStatus(e, TimeSpan.FromSeconds(30)); } catch (System.ServiceProcess.TimeoutException) { throw new Falha("O serviço demorou demais para responder."); } }
    static void Controlar(Action a) { try { a(); } catch (InvalidOperationException e) { throw new Falha(e.InnerException != null ? e.InnerException.Message : e.Message); } }
    public void Iniciar() { Controlar(() => { using (var s = new ServiceController(Nome)) { s.Start(); Esperar(s, ServiceControllerStatus.Running); } }); }
    public void Parar() { Controlar(() => { using (var s = new ServiceController(Nome)) { s.Stop(); Esperar(s, ServiceControllerStatus.Stopped); } }); }
  }

  // Histórico de uso: soma o tempo de processador e a rede de cada programa. O tempo de quem já estava aberto entra inteiro.
  static class Hist {
    public class App { public string Nome = "", Caminho = ""; public double Cpu, Rede; } public static readonly Dictionary<string, App> Apps = new Dictionary<string, App>(StringComparer.OrdinalIgnoreCase); static Dictionary<string, long> vistos = new Dictionary<string, long>(); public static DateTime Desde = DateTime.Now; static bool leu; static DateTime gravou = DateTime.Now; static long tAnt;
    static void Carregar() { leu = true; foreach (var x in Dados.Ler("gerenciador-uso") ?? new List<string>()) try { var p = x.Split('|'); if (p[0] == "D") Desde = new DateTime(long.Parse(p[1])); else if (p[0] == "P") vistos[p[1]] = long.Parse(p[2]); else if (p[0] == "A") Apps[p[1]] = new App { Caminho = p[1], Nome = p[2], Cpu = long.Parse(p[3]), Rede = long.Parse(p[4]) }; } catch { } }
    public static void Somar(Foto f) {
      lock (Apps) {
        if (!leu) Carregar(); var n = new Dictionary<string, long>(); long t = DateTime.Now.Ticks; double seg = tAnt == 0 ? 0 : (t - tAnt) / 1e7; tAnt = t;
        foreach (var p in f.Procs) { if (p.Pid <= 4) continue; if (p.F == null || p.F.Caminho == "") { long v0; if (vistos.TryGetValue(p.Chave, out v0)) n[p.Chave] = v0; continue; } long v; vistos.TryGetValue(p.Chave, out v); App a; if (!Apps.TryGetValue(p.F.Caminho, out a)) Apps[p.F.Caminho] = a = new App { Caminho = p.F.Caminho }; a.Nome = p.Titulo; a.Cpu += Math.Max(0, p.Tempo - v); a.Rede += p.Rede / 8 * seg; n[p.Chave] = p.Tempo; } vistos = n; if ((DateTime.Now - gravou).TotalSeconds > 120) Gravar();
      }
    }
    public static void Gravar() { lock (Apps) { if (!leu) return; gravou = DateTime.Now; var l = new List<string> { "D|" + Desde.Ticks }; foreach (var a in Apps.Values) l.Add("A|" + a.Caminho + "|" + a.Nome.Replace("|", " ") + "|" + (long)a.Cpu + "|" + (long)a.Rede); foreach (var v in vistos) l.Add("P|" + v.Key + "|" + v.Value); Dados.Gravar("gerenciador-uso", l); } }
    public static void Limpar() { lock (Apps) { Apps.Clear(); Desde = DateTime.Now; Gravar(); } }
  }

  class Inicio {
    public string Nome, Editor = "", Cmd = "", Exe = "", Tipo = "", Ap, Val, Pacote; public bool On; public int Impacto = -1; public ImageSource Icone;
    public string ImpactoTexto { get { return !On ? Tx.G("Nenhum") : Impacto == 2 ? Tx.G("Alto") : Impacto == 1 ? Tx.G("Médio") : Impacto == 0 ? Tx.G("Baixo") : Tx.G("Não medido"); } }
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int SHLoadIndirectString(string s, StringBuilder o, int n, IntPtr r);
    static string Alvo(string lnk) { try { dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); return (string)s.CreateShortcut(lnk).TargetPath; } catch { return ""; } }
    public static List<Inicio> Listar() {
      var l = new List<Inicio>(); foreach (var r in new[] { "HKCU", "HKLM" }) {
        string ap = r + @"\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\"; foreach (var t in new[] { new[] { @"\Software\Microsoft\Windows\CurrentVersion\Run", "Run" }, new[] { @"\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "Run32" } }) { if (r == "HKCU" && t[1] == "Run32") continue; foreach (var n in Reg.Nomes(r + t[0])) if (n != "") { var x = new Inicio { Nome = n, Cmd = Reg.Texto(r + t[0], n), Ap = ap + t[1], Val = n, Tipo = Tx.G("Registro") }; string e, a; try { Exec.Separar(x.Cmd, out e, out a); x.Exe = e; } catch { } l.Add(x); } }
        string pasta = Environment.GetFolderPath(r == "HKCU" ? Environment.SpecialFolder.Startup : Environment.SpecialFolder.CommonStartup); if (Directory.Exists(pasta)) foreach (var f in Directory.GetFiles(pasta)) if (!f.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)) l.Add(new Inicio { Nome = Path.GetFileNameWithoutExtension(f), Cmd = f, Ap = ap + "StartupFolder", Val = Path.GetFileName(f), Tipo = Tx.G("Pasta"), Exe = f.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? Alvo(f) : f }); }
      foreach (var x in l) { var b = Reg.Ler(x.Ap, x.Val) as byte[]; x.On = b == null || b.Length == 0 || (b[0] & 1) == 0; if (x.Exe != "" && File.Exists(x.Exe)) { string d; Motor.Sobre(x.Exe, out d, out x.Editor, out x.Icone); if (d != "") x.Nome = d; } }
      Store(l); Impactos(l); l.Sort((a, b) => string.Compare(a.Nome, b.Nome, StringComparison.CurrentCultureIgnoreCase)); return l;
    }
    const string Sad = @"HKCU\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData", Rep = @"HKCU\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";
    static void Store(List<Inicio> l) {
      try { string[] reps = null; foreach (var fam in Reg.Subs(Sad)) foreach (var t in Reg.Subs(Sad + "\\" + fam)) { var v = Reg.Ler(Sad + "\\" + fam + "\\" + t, "State"); if (!(v is int)) continue; int i = fam.LastIndexOf('_'); if (i < 0) continue; string nome = fam.Substring(0, i), fim = "_" + fam.Substring(i + 1); if (reps == null) reps = Reg.Subs(Rep); var rp = Array.Find(reps, z => z.StartsWith(nome + "_", StringComparison.OrdinalIgnoreCase) && z.EndsWith(fim, StringComparison.OrdinalIgnoreCase)); if (rp == null) continue; string dn = Reg.Texto(Rep + "\\" + rp, "DisplayName"); if (dn.StartsWith("@")) { var s = new StringBuilder(512); dn = SHLoadIndirectString(dn, s, 512, IntPtr.Zero) == 0 ? s.ToString() : ""; } int e = (int)v; l.Add(new Inicio { Nome = dn == "" ? nome : dn, On = e == 2 || e == 4, Ap = Sad + "\\" + fam + "\\" + t, Pacote = fam, Cmd = fam, Tipo = /*~*/"Microsoft Store" }); } } catch (Exception e) { Dados.Erro(e); }
    }
    // O Windows mede cada entrada e guarda o resultado. Mesmos limites do gerenciador original.
    static void Impactos(List<Inicio> l) {
      try {
        string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"wdi\LogFiles\StartupInfo"); if (!Directory.Exists(d)) return; string arq = null; DateTime t = DateTime.MinValue; foreach (var f in Directory.GetFiles(d, Conta.Sid + "_*.xml")) { var w = File.GetLastWriteTime(f); if (w > t) { t = w; arq = f; } } if (arq == null) return;
        var x = new System.Xml.XmlDocument(); x.Load(arq); var m = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); foreach (System.Xml.XmlNode n in x.GetElementsByTagName("Process")) { long disco = 0, cpu = 0; foreach (System.Xml.XmlNode c in n.ChildNodes) { long v; if (!long.TryParse(c.InnerText.Trim(), out v)) continue; if (c.Name == "DiskUsage") disco = v; else if (c.Name == "CpuUsage") cpu = v; } var a = n.Attributes["Name"]; if (a == null) continue; int k = cpu > 1000000 || disco > 3145728 ? 2 : cpu > 300000 || disco > 307200 ? 1 : 0; string nome = Path.GetFileName(a.Value); int ant; if (!m.TryGetValue(nome, out ant) || k > ant) m[nome] = k; }
        foreach (var i in l) { int k; if (i.Exe != "" && m.TryGetValue(Path.GetFileName(i.Exe), out k)) i.Impacto = k; }
      } catch (Exception e) { Dados.Erro(e); }
    }
    public void Ligar(bool v) { if (Pacote != null) { Reg.Gravar(Ap, "State", v ? 2 : 1); On = v; return; } var b = new byte[12]; b[0] = (byte)(v ? 2 : 3); if (!v) BitConverter.GetBytes(DateTime.Now.ToFileTime()).CopyTo(b, 4); Reg.Gravar(Ap, Val, b); On = v; }
  }

  static class Sessoes {
    [DllImport("wtsapi32.dll", CharSet = CharSet.Unicode)] static extern bool WTSEnumerateSessionsW(IntPtr s, int r, int v, out IntPtr b, out int n);
    [DllImport("wtsapi32.dll", CharSet = CharSet.Unicode)] static extern bool WTSQuerySessionInformationW(IntPtr s, int id, int c, out IntPtr b, out int n);
    [DllImport("wtsapi32.dll")] static extern void WTSFreeMemory(IntPtr p);
    [DllImport("wtsapi32.dll", SetLastError = true)] static extern bool WTSDisconnectSession(IntPtr s, int id, bool w); [DllImport("wtsapi32.dll", SetLastError = true)] static extern bool WTSLogoffSession(IntPtr s, int id, bool w);
    public class S { public int Id, Estado; public string Nome; }
    public static List<S> Listar() { var l = new List<S>(); IntPtr b; int n; try { if (!WTSEnumerateSessionsW(IntPtr.Zero, 0, 1, out b, out n)) return l; int z = IntPtr.Size == 8 ? 24 : 12; for (int i = 0; i < n; i++) { var p = IntPtr.Add(b, i * z); int id = Marshal.ReadInt32(p), e = Marshal.ReadInt32(p, IntPtr.Size * 2), t; IntPtr u; string nome = ""; if (WTSQuerySessionInformationW(IntPtr.Zero, id, 5, out u, out t)) { nome = Marshal.PtrToStringUni(u); WTSFreeMemory(u); } if (!string.IsNullOrEmpty(nome)) l.Add(new S { Id = id, Estado = e, Nome = nome }); } WTSFreeMemory(b); } catch (Exception e) { Dados.Erro(e); } return l; }
    public static void Desconectar(int id) { if (!WTSDisconnectSession(IntPtr.Zero, id, false)) throw Nt.Erro(); } public static void Sair(int id) { if (!WTSLogoffSession(IntPtr.Zero, id, false)) throw Nt.Erro(); }
  }
}
