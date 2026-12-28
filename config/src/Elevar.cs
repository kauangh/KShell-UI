using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;

// Abre o programa como administrador sem perguntar, pela tarefa que o instalador criou. Sem a tarefa, pede do jeito comum.
static class Elevar {
  public const string Loja = "Interface Loja", Config = "Interface Configuracoes", Sinal = "/tarefa";
  [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int p);
  static string Pedido(string t) { var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Interface"); Directory.CreateDirectory(d); return Path.Combine(d, t.Replace(" ", "") + ".txt"); }
  static bool Admin { get {
#if TESTE
    if (File.Exists(@"C:\comum.txt")) return false;
#endif
    using (var i = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(i).IsInRole(WindowsBuiltInRole.Administrator); } }
  static int Tarefa(string t) {
#if TESTE
    if (File.Exists(@"C:\comum.txt")) { Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetEntryAssembly().Location, Sinal) { UseShellExecute = false }); return 0; }
#endif
    using (var p = Process.Start(new ProcessStartInfo("schtasks.exe", "/run /tn \"" + t + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true })) { if (!p.WaitForExit(8000)) return -1; return p.ExitCode; }
  }
  // Devolve true quando outro processo assumiu e este deve terminar. O pedido vem de um arquivo comum, por isso só passa o que casa com o formato aceito.
  public static bool Passar(string t, ref string[] a, string aceito) {
    string f = Pedido(t), linha = string.Join(" ", a);
    if (a.Length > 0 && a[0] == Sinal) { string s = ""; try { s = File.ReadAllText(f).Trim(); File.Delete(f); } catch { } a = Regex.IsMatch(s, "^(?:" + aceito + ")$") ? s.Split(' ') : new string[0]; return false; }
    if (Admin) return false; if (linha != "" && !Regex.IsMatch(linha, "^(?:" + aceito + ")$")) { a = new string[0]; linha = ""; }
    try { File.WriteAllText(f, linha); AllowSetForegroundWindow(-1); if (Tarefa(t) == 0) for (int i = 0; i < 80; i++) { if (!File.Exists(f)) return true; Thread.Sleep(100); } } catch { }
    try { File.Delete(f); } catch { }
    try { Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetEntryAssembly().Location, linha) { UseShellExecute = true, Verb = "runas" }); } catch { } return true;
  }
  // Quem abre por tarefa nasce atrás das outras janelas.
  public static void Frente(Window w) { w.Loaded += (o, e) => { bool t = w.Topmost; w.Topmost = true; w.Activate(); w.Topmost = t; }; }
}
