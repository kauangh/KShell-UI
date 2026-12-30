using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Config {
  // Chamadas do Windows usadas pelo gerenciador.
  static class Nt {
    [DllImport("ntdll.dll")] public static extern int NtQuerySystemInformation(int c, IntPtr b, int n, out int p);
    [DllImport("ntdll.dll")] public static extern int NtQueryInformationProcess(IntPtr h, int c, IntPtr b, int n, out int p);
    [DllImport("ntdll.dll")] public static extern int NtSuspendProcess(IntPtr h);
    [DllImport("ntdll.dll")] public static extern int NtResumeProcess(IntPtr h);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern IntPtr OpenProcess(int a, bool i, int p);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern bool TerminateProcess(IntPtr h, int c);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder s, ref int n);
    [DllImport("kernel32.dll")] static extern bool IsWow64Process2(IntPtr h, out ushort p, out ushort n);
    [DllImport("kernel32.dll")] static extern bool IsProcessCritical(IntPtr h, out bool c);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetProcessInformation(IntPtr h, int c, ref ENERGIA e, int n);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetProcessInformation(IntPtr h, int c, ref ENERGIA e, int n);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern bool SetPriorityClass(IntPtr h, int c);
    [DllImport("kernel32.dll")] public static extern int GetPriorityClass(IntPtr h);
    [DllImport("kernel32.dll")] public static extern bool GetProcessAffinityMask(IntPtr h, out IntPtr p, out IntPtr s);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern bool SetProcessAffinityMask(IntPtr h, IntPtr p);
    [DllImport("kernel32.dll")] public static extern bool GetPhysicallyInstalledSystemMemory(out long kb);
    [DllImport("kernel32.dll")] public static extern bool GetLogicalProcessorInformation(IntPtr b, ref int n);
    [DllImport("kernel32.dll")] public static extern ulong GetTickCount64();
    [DllImport("psapi.dll")] public static extern bool GetPerformanceInfo(out PERF p, int n);
    [DllImport("advapi32.dll", SetLastError = true)] public static extern bool OpenProcessToken(IntPtr p, int a, out IntPtr t);
    [DllImport("advapi32.dll", SetLastError = true)] public static extern bool GetTokenInformation(IntPtr t, int c, IntPtr b, int n, out int p);
    [DllImport("dbghelp.dll", SetLastError = true)] public static extern bool MiniDumpWriteDump(IntPtr p, int id, Microsoft.Win32.SafeHandles.SafeFileHandle f, int t, IntPtr a, IntPtr b, IntPtr c);
    [DllImport("user32.dll")] public static extern int GetGuiResources(IntPtr h, int f);
    [StructLayout(LayoutKind.Sequential)] struct ENERGIA { public int v, controle, estado; }
    [StructLayout(LayoutKind.Sequential)] public struct PERF { public int cb; public IntPtr Commit, Limite, Pico, Total, Livre, Cache, KTotal, KPag, KNPag, Pagina; public int Handles, Procs, Threads; }

    public static string Caminho(IntPtr h) { var s = new StringBuilder(1024); int n = 1024; return QueryFullProcessImageName(h, 0, s, ref n) ? s.ToString() : ""; }
    public static string Arquitetura(IntPtr h) { try { ushort p, n; if (!IsWow64Process2(h, out p, out n)) return ""; int m = p != 0 ? p : n; return m == 0x14c ? "x86" : m == 0x8664 ? "x64" : m == 0xAA64 ? "ARM64" : ""; } catch { return ""; } }
    public static bool Critico(IntPtr h) { try { bool c; return IsProcessCritical(h, out c) && c; } catch { return false; } }
    // Modo de eficiência: prioridade baixa e processador em ritmo econômico, igual ao gerenciador original.
    public static bool Eficiente(IntPtr h) { try { var e = new ENERGIA { v = 1 }; return GetProcessInformation(h, 4, ref e, 12) && (e.controle & 1) != 0 && (e.estado & 1) != 0 && GetPriorityClass(h) == 0x40; } catch { return false; } }
    public static void Eficiencia(int pid, bool v) { Com(pid, 0x1200, h => { var e = new ENERGIA { v = 1, controle = v ? 1 : 0, estado = v ? 1 : 0 }; if (!SetProcessInformation(h, 4, ref e, 12)) throw Erro(); if (!SetPriorityClass(h, v ? 0x40 : 0x20)) throw Erro(); }); }
    public static Exception Erro() { int c = Marshal.GetLastWin32Error(); return new Falha(c == 5 ? Tx.G("Acesso negado. O Windows protege este processo.") : new System.ComponentModel.Win32Exception(c).Message); }
    public static void Com(int pid, int acesso, Action<IntPtr> a) { var h = OpenProcess(acesso, false, pid); if (h == IntPtr.Zero) throw Erro(); try { a(h); } finally { CloseHandle(h); } }
    public static void Finalizar(int pid) { var h = OpenProcess(1, false, pid); if (h == IntPtr.Zero) { if (Marshal.GetLastWin32Error() == 87) return; throw Erro(); } try { if (!TerminateProcess(h, 1)) { int c = Marshal.GetLastWin32Error(); if (c != 0) throw Erro(); } } finally { CloseHandle(h); } }
    public static string Linha(int pid) {
      var h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return ""; IntPtr b = Marshal.AllocHGlobal(70000);
      try { int n; if (NtQueryInformationProcess(h, 60, b, 70000, out n) != 0) return ""; int t = Marshal.ReadInt16(b) & 0xffff; var p = Marshal.ReadIntPtr(b, IntPtr.Size); return p == IntPtr.Zero || t == 0 ? "" : Marshal.PtrToStringUni(p, t / 2); } catch { return ""; } finally { Marshal.FreeHGlobal(b); CloseHandle(h); }
    }
    static readonly Dictionary<string, string> nomes = new Dictionary<string, string>();
    public static void Dono(IntPtr h, out string usuario, out bool elevado) {
      usuario = ""; elevado = false; IntPtr t; if (!OpenProcessToken(h, 8, out t)) return; IntPtr b = Marshal.AllocHGlobal(512);
      try {
        int n; if (GetTokenInformation(t, 1, b, 512, out n)) { var sid = new System.Security.Principal.SecurityIdentifier(Marshal.ReadIntPtr(b)); string k = sid.Value; lock (nomes) if (!nomes.TryGetValue(k, out usuario)) { try { usuario = sid.Translate(typeof(System.Security.Principal.NTAccount)).Value; usuario = usuario.Substring(usuario.LastIndexOf('\\') + 1); } catch { usuario = k; } nomes[k] = usuario; } }
        if (GetTokenInformation(t, 20, b, 4, out n)) elevado = Marshal.ReadInt32(b) != 0;
      } catch { } finally { Marshal.FreeHGlobal(b); CloseHandle(t); }
    }

    // ---- janelas abertas
    public class Janela { public IntPtr H; public string Titulo; public bool Travada; public int Pid; }
    delegate bool EnumP(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumP p, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, int c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int InternalGetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int p);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int t);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern void SwitchToThisWindow(IntPtr h, bool a);
    [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    public static List<Janela> Janelas() {
      var l = new List<Janela>(); EnumWindows((h, z) => {
        if (!IsWindowVisible(h)) return true; int ex = Win.GetWindowLong(h, -20); if ((ex & 0x40000) == 0 && ((ex & 0x80) != 0 || (ex & 0x8000000) != 0 || GetWindow(h, 4) != IntPtr.Zero)) return true;
        int c; try { if (DwmGetWindowAttribute(h, 14, out c, 4) == 0 && c != 0) return true; } catch { } var s = new StringBuilder(300); if (InternalGetWindowText(h, s, 300) == 0) return true; var k = new StringBuilder(80); GetClassName(h, k, 80); string cl = k.ToString(); if (cl == "Progman" || cl == "WorkerW" || cl == "Shell_TrayWnd" || cl == "Windows.UI.Core.CoreWindow") return true;
        var j = new Janela { H = h, Titulo = s.ToString(), Travada = IsHungAppWindow(h) }; IntPtr dona = h; if (cl == "ApplicationFrameWindow") { var f = FindWindowEx(h, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null); if (f != IntPtr.Zero) dona = f; } GetWindowThreadProcessId(dona, out j.Pid); l.Add(j); return true;
      }, IntPtr.Zero); return l;
    }
    public static void Ativar(IntPtr h) {
      // Um pedido só. Restaurar duas vezes fazia o segundo chegar com o jogo já em tela cheia e devolvê-lo ao tamanho pequeno.
      bool m = IsIconic(h); SwitchToThisWindow(h, true); if (!m) { SetForegroundWindow(h); return; }
      var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) }; t.Tick += (o, e) => { t.Stop(); if (IsIconic(h)) ShowWindowAsync(h, 9); else { int a, b; GetWindowThreadProcessId(h, out a); GetWindowThreadProcessId(GetForegroundWindow(), out b); if (a != b) SetForegroundWindow(h); } }; t.Start();
    }

    // ---- o gerenciador original. Com esta opção de depuração o Windows abre o arquivo dele, e não o que está registrado no lugar.
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct INI { public int cb; public string a, b, c; public int d, e, f, g, h, i, j, k; public short l, m; public IntPtr n, o, p, q; }
    [StructLayout(LayoutKind.Sequential)] struct FEITO { public IntPtr p, t; public int pid, tid; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CreateProcess(string a, StringBuilder c, IntPtr p, IntPtr t, bool h, int f, IntPtr e, string d, ref INI i, out FEITO o);
    [DllImport("kernel32.dll")] static extern bool DebugSetProcessKillOnExit(bool k);
    [DllImport("kernel32.dll")] static extern bool DebugActiveProcessStop(int p);
    public static void AbrirOriginal() {
      string f = System.IO.Path.Combine(Environment.SystemDirectory, "Taskmgr.exe"); var i = new INI(); i.cb = Marshal.SizeOf(typeof(INI)); FEITO o;
      if (!CreateProcess(f, new StringBuilder("\"" + f + "\""), IntPtr.Zero, IntPtr.Zero, false, 2, IntPtr.Zero, null, ref i, out o)) throw Erro(); DebugSetProcessKillOnExit(false); DebugActiveProcessStop(o.pid); CloseHandle(o.p); CloseHandle(o.t);
    }
  }

  // Contadores de desempenho do Windows, sempre pelo nome em inglês para valer em qualquer idioma.
  class Pdh : IDisposable {
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhOpenQueryW(string s, IntPtr u, out IntPtr q);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhAddEnglishCounterW(IntPtr q, string c, IntPtr u, out IntPtr h);
    [DllImport("pdh.dll")] static extern int PdhCollectQueryData(IntPtr q);
    [DllImport("pdh.dll")] static extern int PdhCloseQuery(IntPtr q);
    [DllImport("pdh.dll")] static extern int PdhGetFormattedCounterValue(IntPtr h, int f, IntPtr t, out VALOR v);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhGetFormattedCounterArrayW(IntPtr h, int f, ref int n, ref int q, IntPtr b);
    [StructLayout(LayoutKind.Explicit, Size = 16)] struct VALOR { [FieldOffset(0)] public int st; [FieldOffset(8)] public double v; }
    IntPtr q; readonly Dictionary<string, IntPtr> hs = new Dictionary<string, IntPtr>(); public bool Vale;
    public Pdh(params string[] cs) { try { if (PdhOpenQueryW(null, IntPtr.Zero, out q) != 0) return; foreach (var c in cs) { IntPtr h; if (PdhAddEnglishCounterW(q, c, IntPtr.Zero, out h) == 0) hs[c] = h; } Vale = hs.Count > 0; } catch { } }
    public void Ler() { if (Vale) try { PdhCollectQueryData(q); } catch { } }
    public double Um(string c, double padrao = 0) { IntPtr h; VALOR v; try { return Vale && hs.TryGetValue(c, out h) && PdhGetFormattedCounterValue(h, 0x8200, IntPtr.Zero, out v) == 0 && v.st <= 1 ? v.v : padrao; } catch { return padrao; } }
    IntPtr buf; int tam;
    public List<KeyValuePair<string, double>> Todos(string c) {
      var l = new List<KeyValuePair<string, double>>(); IntPtr h; if (!Vale || !hs.TryGetValue(c, out h)) return l;
      try {
        for (int k = 0; k < 4; k++) { int n = tam, qt = 0, r = PdhGetFormattedCounterArrayW(h, 0x8200, ref n, ref qt, buf); if (r == unchecked((int)0x800007D2)) { if (buf != IntPtr.Zero) Marshal.FreeHGlobal(buf); tam = n + 8192; buf = Marshal.AllocHGlobal(tam); continue; } if (r != 0) return l;
          for (int i = 0; i < qt; i++) { var p = IntPtr.Add(buf, i * 24); if (Marshal.ReadInt32(p, 8) > 1) continue; l.Add(new KeyValuePair<string, double>(Marshal.PtrToStringUni(Marshal.ReadIntPtr(p)), BitConverter.Int64BitsToDouble(Marshal.ReadInt64(p, 16)))); } return l; }
      } catch { } return l;
    }
    public void Dispose() { if (q != IntPtr.Zero) PdhCloseQuery(q); q = IntPtr.Zero; Vale = false; }
  }

  // Rede por programa: o próprio Windows avisa cada envio e recebimento, com o número do processo. Precisa de administrador.
  static class Etw {
    const string Nome = "KShellTaskRede"; static readonly Guid Prov = new Guid("7DD42A49-5329-4832-8DFD-43D979153A88");
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int StartTraceW(out long h, string n, IntPtr p);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int ControlTraceW(long h, string n, IntPtr p, int c);
    [DllImport("advapi32.dll")] static extern int EnableTraceEx2(long h, ref Guid g, int c, byte n, long um, long todos, int t, IntPtr p);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern long OpenTraceW(IntPtr l);
    [DllImport("advapi32.dll")] static extern int ProcessTrace(ref long h, int n, IntPtr a, IntPtr b);
    [DllImport("advapi32.dll")] static extern int CloseTrace(long h);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate void Evento(IntPtr r);
    static readonly Evento ev = Chegou; static readonly Dictionary<int, long> soma = new Dictionary<int, long>(); static long sessao, leitura = -1; public static bool Ativo;
    static IntPtr Props() { int t = 120 + 256; var p = Marshal.AllocHGlobal(t); for (int i = 0; i < t; i += 4) Marshal.WriteInt32(p, i, 0); Marshal.WriteInt32(p, 0, t); Marshal.WriteInt32(p, 40, 1); Marshal.WriteInt32(p, 44, 0x20000); Marshal.WriteInt32(p, 48, 64); Marshal.WriteInt32(p, 64, 0x100); Marshal.WriteInt32(p, 68, 1); Marshal.WriteInt32(p, 116, 120); return p; }
    static void Encerrar() { var p = Props(); try { ControlTraceW(0, Nome, p, 1); } finally { Marshal.FreeHGlobal(p); } }
    public static void Iniciar() {
      if (Ativo || IntPtr.Size != 8 || !Casca.Admin) return; IntPtr p = IntPtr.Zero;
      try {
        Encerrar(); p = Props(); int r = StartTraceW(out sessao, Nome, p); if (r != 0) throw new Exception(/*~*/"rede: StartTrace " + r); var g = Prov; r = EnableTraceEx2(sessao, ref g, 1, 4, 0x30, 0, 0, IntPtr.Zero); if (r != 0) { Encerrar(); throw new Exception(/*~*/"rede: EnableTrace " + r); }
        var t = new System.Threading.Thread(() => {
          var l = Marshal.AllocHGlobal(448); var n = Marshal.StringToHGlobalUni(Nome); try { for (int i = 0; i < 448; i += 4) Marshal.WriteInt32(l, i, 0); Marshal.WriteIntPtr(l, 8, n); Marshal.WriteInt32(l, 28, 0x10000100); Marshal.WriteIntPtr(l, 424, Marshal.GetFunctionPointerForDelegate(ev)); leitura = OpenTraceW(l); if (leitura == -1) { Dados.Erro(new Exception(/*~*/"rede: OpenTrace " + Marshal.GetLastWin32Error())); return; } Ativo = true; ProcessTrace(ref leitura, 1, IntPtr.Zero, IntPtr.Zero); } catch (Exception e) { Dados.Erro(e); } finally { Ativo = false; Marshal.FreeHGlobal(l); Marshal.FreeHGlobal(n); }
        }) { IsBackground = true }; t.Start();
      } catch (Exception e) { Dados.Erro(e); } finally { if (p != IntPtr.Zero) Marshal.FreeHGlobal(p); }
    }
    static void Chegou(IntPtr r) {
      try { int id = Marshal.ReadInt16(r, 40) & 0xffff; if (id != 10 && id != 11 && id != 26 && id != 27 && id != 42 && id != 43 && id != 58 && id != 59) return; if ((Marshal.ReadInt16(r, 86) & 0xffff) < 8) return; var d = Marshal.ReadIntPtr(r, 96); int pid = Marshal.ReadInt32(d); uint n = (uint)Marshal.ReadInt32(d, 4); lock (soma) { long v; soma.TryGetValue(pid, out v); soma[pid] = v + n; } } catch { }
    }
    public static Dictionary<int, long> Pegar() { lock (soma) { var c = new Dictionary<int, long>(soma); soma.Clear(); return c; } }
    public static void Parar() { if (sessao == 0) return; sessao = 0; try { Encerrar(); if (leitura != -1) CloseTrace(leitura); } catch { } }
  }
}
