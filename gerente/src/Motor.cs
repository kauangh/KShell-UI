using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Config {
  // Dados do arquivo do programa: não mudam enquanto o processo vive.
  class Ficha { public string Caminho = "", Desc = "", Editor = "", Usuario = "", Arq = ""; public ImageSource Icone; public bool Critico, Elevado, Pronta; }
  class Proc {
    public int Pid, Pai, Sessao, Threads, Handles; public string Nome; public long Criado, Tempo, Mem, Ws, Pico, Commit, Pag, NPag, Lido, Escrito; public double Cpu, Disco, Rede, Gpu; public string Motor = ""; public long GpuMem;
    public bool Suspenso, Travado, Eficiente; public Ficha F; public List<Nt.Janela> Jans; public List<Servico> Servs; public string Chave;
    public string Titulo { get { return Pid == 0 ? Tx.G("Processo ocioso do sistema") : Pid == 4 ? Tx.G("Sistema") : Nome == "Registry" ? Tx.G("Registro") : Nome == /*~*/"Memory Compression" ? Tx.G("Compactação de memória") : F != null && F.Desc != "" ? F.Desc : Nome; } }
    public string Estado { get { return Travado ? Tx.G("Não está respondendo") : Suspenso ? Tx.G("Suspenso") : Eficiente ? Tx.G("Modo de eficiência") : ""; } }
  }
  class Disco { public string Id, Letras, Modelo = "", Tipo = ""; public long Tamanho; public double Ativo, Le, Grava, Resp; public bool Sistema, Paginacao; }
  class Adaptador { public string Id, Nome, Modelo, Ipv4 = "", Ipv6 = "", Dns = ""; public bool SemFio; public long Veloc; public double Envia, Recebe; }
  class Placa { public string Luid, Nome, Versao = "", Data = ""; public long MemTotal, SharedTotal, Mem, Shared; public double Uso; public Dictionary<string, double> Motores = new Dictionary<string, double>(); }
  class Foto {
    public List<Proc> Procs = new List<Proc>(); public Dictionary<int, Proc> Por = new Dictionary<int, Proc>(); public double Cpu, Kernel, Mhz, MemPct, DiscoPct, RedePct, GpuPct; public double[] Nucleos = new double[0];
    public long MemTotal, MemUso, MemLivre, Commit, CommitMax, Cache, KPag, KNPag, Modificada, Comprimida; public int NProcs, NThreads, NHandles; public TimeSpan Ligado; public List<Disco> Discos = new List<Disco>(); public List<Adaptador> Redes = new List<Adaptador>(); public List<Placa> Placas = new List<Placa>();
  }

  static class Motor {
    public static event Action<Foto> Leu; public static Foto Ultima; public static int Intervalo = 1000; public static bool Dormindo; static readonly AutoResetEvent acorda = new AutoResetEvent(false); static bool fim;
    public static int NCpu = Math.Max(1, Environment.ProcessorCount);
    public static void Iniciar() {
      try { Process.EnterDebugMode(); } catch { } Etw.Iniciar();
      new Thread(() => {
        while (!fim) {
          if (!Dormindo && Intervalo > 0 || Ultima == null || pedido) { pedido = false; try { var f = Ler(); Ultima = f; Mandar(f); } catch (Exception e) { Dados.Erro(e); } }
          acorda.WaitOne(Intervalo > 0 ? Intervalo : 1000);
        }
      }) { IsBackground = true, Priority = ThreadPriority.AboveNormal }.Start();
      new Thread(Fichas) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();
    }
    static bool pedido; static void Mandar(Foto f) { Application.Current.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, (Action)(() => { if (Leu != null) Leu(f); })); }
    public static void Agora() { pedido = true; acorda.Set(); } public static void Parar() { fim = true; acorda.Set(); Etw.Parar(); }

    // ---- fichas: nome, editor, ícone e dono, lidos fora do caminho para a lista abrir na hora
    static readonly Dictionary<string, Ficha> fichas = new Dictionary<string, Ficha>(); static readonly Queue<KeyValuePair<int, Ficha>> fila = new Queue<KeyValuePair<int, Ficha>>(); static readonly AutoResetEvent temFila = new AutoResetEvent(false);
    class Arq { public string Desc = "", Editor = ""; public ImageSource Icone; } static readonly Dictionary<string, Arq> arqs = new Dictionary<string, Arq>(StringComparer.OrdinalIgnoreCase);
    static Ficha FichaDe(Proc p) { Ficha f; lock (fichas) { if (fichas.TryGetValue(p.Chave, out f)) return f; f = new Ficha(); fichas[p.Chave] = f; } lock (fila) fila.Enqueue(new KeyValuePair<int, Ficha>(p.Pid, f)); temFila.Set(); return f; }
    static void Fichas() {
      int n = 0; while (!fim) {
        KeyValuePair<int, Ficha> k; lock (fila) k = fila.Count > 0 ? fila.Dequeue() : default(KeyValuePair<int, Ficha>); if (k.Value == null) { if (n > 0) { n = 0; if (Ultima != null) Mandar(Ultima); } temFila.WaitOne(2000); continue; }
        try { Completar(k.Key, k.Value); } catch { } k.Value.Pronta = true; if (++n % 60 == 0 && Ultima != null) Mandar(Ultima);
      }
    }
    static void Completar(int pid, Ficha f) {
      if (pid <= 4) { f.Usuario = "SYSTEM"; return; } var h = Nt.OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return;
      try { f.Arq = Nt.Arquitetura(h); f.Critico = Nt.Critico(h); Nt.Dono(h, out f.Usuario, out f.Elevado); f.Caminho = Nt.Caminho(h); } finally { Nt.CloseHandle(h); }
      if (f.Caminho == "") return; var a = Arquivo(f.Caminho); f.Desc = a.Desc; f.Editor = a.Editor; f.Icone = a.Icone;
    }
    static Arq Arquivo(string c) { Arq a; lock (arqs) if (arqs.TryGetValue(c, out a)) return a; a = new Arq(); try { var v = FileVersionInfo.GetVersionInfo(c); a.Desc = (v.FileDescription ?? "").Trim(); a.Editor = (v.CompanyName ?? "").Trim(); } catch { } a.Icone = Icone(c); lock (arqs) arqs[c] = a; return a; }
    public static void Sobre(string c, out string desc, out string editor, out ImageSource ic) { var a = Arquivo(c); desc = a.Desc; editor = a.Editor; ic = a.Icone; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct INFO { public IntPtr h; public int i, a; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string n; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string t; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SHGetFileInfoW(string p, int a, ref INFO i, int t, int f); [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int PrivateExtractIconsW(string f, int i, int w, int h, out IntPtr ic, out int id, int n, int op);
    static ImageSource Icone(string c) {
      IntPtr h = IntPtr.Zero; try { int id; if (PrivateExtractIconsW(c, 0, 32, 32, out h, out id, 1, 0) != 1 || h == IntPtr.Zero) { var i = new INFO(); SHGetFileInfoW(c, 0, ref i, Marshal.SizeOf(typeof(INFO)), 0x101); h = i.h; } if (h == IntPtr.Zero) return null; var s = Imaging.CreateBitmapSourceFromHIcon(h, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); s.Freeze(); return s; } catch { return null; } finally { if (h != IntPtr.Zero) DestroyIcon(h); }
    }

    // ---- processos: uma chamada só traz todos
    static readonly bool adm = Casca.Admin; static IntPtr buf; static int tam = 1 << 20; static bool completo = Environment.OSVersion.Version.Major >= 10 && IntPtr.Size == 8; static Dictionary<string, long[]> antes = new Dictionary<string, long[]>(); static long tAntes; static readonly Stopwatch rel = Stopwatch.StartNew();
    static int Consulta(int classe) { int r = 0, n; for (int k = 0; k < 8; k++) { if (buf == IntPtr.Zero) buf = Marshal.AllocHGlobal(tam); r = Nt.NtQuerySystemInformation(classe, buf, tam, out n); if (r != unchecked((int)0xC0000004)) return r; Marshal.FreeHGlobal(buf); buf = IntPtr.Zero; tam = Math.Max(tam * 2, n + (1 << 18)); } return r; }
    static unsafe void Processos(Foto f, double seg, bool base0) {
      // A leitura completa traz o disco de verdade de cada processo, mas só para administrador. Sem ela, usa toda a leitura e gravação do programa.
      bool ext = completo && adm; if (ext && Consulta(148) != 0) { completo = false; ext = false; } if (!ext) { int r = Consulta(5); if (r != 0) throw new Exception(/*~*/"processos: 0x" + r.ToString("X8")); }
      byte* p = (byte*)buf, max = p + tam; int eu = Process.GetCurrentProcess().Id; bool conferiu = false; var agora = new Dictionary<string, long[]>();
      while (true) {
        int prox = *(int*)p, nt = *(int*)(p + 4); var x = new Proc { Threads = nt, Mem = *(long*)(p + 8), Criado = *(long*)(p + 0x20), Tempo = *(long*)(p + 0x28) + *(long*)(p + 0x30), Pid = (int)*(long*)(p + 0x50), Pai = (int)*(long*)(p + 0x58), Handles = *(int*)(p + 0x60), Sessao = *(int*)(p + 0x64), Pico = *(long*)(p + 0x88), Ws = *(long*)(p + 0x90), Pag = *(long*)(p + 0xA0), NPag = *(long*)(p + 0xB0), Commit = *(long*)(p + 0xB8), Lido = *(long*)(p + 0xE8), Escrito = *(long*)(p + 0xF0) };
        int ln = *(ushort*)(p + 0x38); char* nm = *(char**)(p + 0x40); x.Nome = ln > 0 && nm != null ? new string(nm, 0, ln / 2) : x.Pid == 0 ? "Idle" : "System"; if (x.Mem <= 0) x.Mem = x.Ws; x.Chave = x.Pid + "/" + x.Criado;
        int passo = ext ? 0x88 : 0x50; byte* t = p + 0x100; bool sus = nt > 0 && x.Pid > 4; for (int i = 0; sus && i < nt; i++) if (*(int*)(t + i * passo + 0x44) != 5 || *(int*)(t + i * passo + 0x48) != 5) sus = false; x.Suspenso = sus;
        if (ext) { byte* e = t + nt * passo; if (e + 60 < max && (prox == 0 || e + 60 <= p + prox)) { x.Lido = *(long*)e; x.Escrito = *(long*)(e + 8); if (x.Pid == eu) { int o = *(int*)(e + 52); conferiu = o > 0 && prox > 0 && (p + prox > e + o && e[o] == 1 && e[o + 7] == 5 || o < prox && p[o] == 1 && p[o + 7] == 5) || prox == 0; } } }
        long[] a; antes.TryGetValue(x.Chave, out a); if (a != null && seg > 0) { x.Cpu = Math.Max(0, (x.Tempo - a[0]) / 1e7 / seg / NCpu * 100); x.Disco = Math.Max(0, (x.Lido - a[1] + x.Escrito - a[2]) / seg); if (x.Cpu > 100) x.Cpu = 100; } agora[x.Chave] = new[] { x.Tempo, x.Lido, x.Escrito };
        x.F = FichaDe(x); f.Procs.Add(x); f.Por[x.Pid] = x; f.NThreads += nt; f.NHandles += x.Handles; if (prox == 0) break; p += prox;
      }
      if (ext && !conferiu) { completo = false; Dados.Erro(new Exception(/*~*/"processos: leitura completa em formato desconhecido; usando a comum")); f.Procs.Clear(); f.Por.Clear(); f.NThreads = f.NHandles = 0; antes.Clear(); Processos(f, 0, base0); return; }
      antes = agora; f.NProcs = f.Procs.Count; if (fichas.Count > f.Procs.Count + 400) lock (fichas) foreach (var k in new List<string>(fichas.Keys)) if (!agora.ContainsKey(k)) fichas.Remove(k);
    }

    static long[] nAntes; static long kAntes, uAntes, iAntes;
    static void Cpus(Foto f) {
      int t = 48 * 256, n; var b = Marshal.AllocHGlobal(t); try {
        if (Nt.NtQuerySystemInformation(8, b, t, out n) != 0) return; int q = n / 48; var v = new long[q * 3]; long so = 0, si = 0, sk = 0; f.Nucleos = new double[q];
        for (int i = 0; i < q; i++) { long id = Marshal.ReadInt64(b, i * 48), k = Marshal.ReadInt64(b, i * 48 + 8), u = Marshal.ReadInt64(b, i * 48 + 16); v[i * 3] = id; v[i * 3 + 1] = k; v[i * 3 + 2] = u; if (nAntes == null || nAntes.Length != v.Length) continue; long di = id - nAntes[i * 3], dk = k - nAntes[i * 3 + 1], du = u - nAntes[i * 3 + 2], d = dk + du; if (d <= 0) continue; f.Nucleos[i] = Lim((d - di) * 100.0 / d); so += d; si += di; sk += dk - di; }
        if (so > 0) { f.Cpu = Lim((so - si) * 100.0 / so); f.Kernel = Lim(sk * 100.0 / so); } nAntes = v; NCpu = Math.Max(1, q);
      } finally { Marshal.FreeHGlobal(b); }
    }
    static double Lim(double v) { return v < 0 || double.IsNaN(v) ? 0 : v > 100 ? 100 : v; }

    const string CPerf = @"\Processor Information(_Total)\% Processor Performance", DIdle = @"\PhysicalDisk(*)\% Idle Time", DLe = @"\PhysicalDisk(*)\Disk Read Bytes/sec", DGr = @"\PhysicalDisk(*)\Disk Write Bytes/sec", DRe = @"\PhysicalDisk(*)\Avg. Disk sec/Transfer", MMod = @"\Memory\Modified Page List Bytes", MNor = @"\Memory\Standby Cache Normal Priority Bytes", MRes = @"\Memory\Standby Cache Reserve Bytes", MCor = @"\Memory\Standby Cache Core Bytes";
    const string GEng = @"\GPU Engine(*)\Utilization Percentage", GMem = @"\GPU Process Memory(*)\Dedicated Usage", GAd = @"\GPU Adapter Memory(*)\Dedicated Usage", GSh = @"\GPU Adapter Memory(*)\Shared Usage";
    static Pdh geral, gpu; static double mhzBase = -1;
    public static double MhzBase { get { if (mhzBase < 0) mhzBase = Reg.Num(@"HKLM\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "~MHz", 0); return mhzBase; } }

    static int volta; static Dictionary<int, List<Servico>> servs = new Dictionary<int, List<Servico>>();
    static Foto Ler() {
      var f = new Foto(); long t = rel.ElapsedTicks; double seg = tAntes == 0 ? 0 : (t - tAntes) / (double)Stopwatch.Frequency; if (geral == null) { geral = new Pdh(CPerf, DIdle, DLe, DGr, DRe, MMod, MNor, MRes, MCor); gpu = new Pdh(GEng, GMem, GAd, GSh); }
      Cpus(f); Processos(f, seg, false); tAntes = t; geral.Ler(); gpu.Ler(); f.Mhz = MhzBase * geral.Um(CPerf, 100) / 100; f.Ligado = TimeSpan.FromMilliseconds(Nt.GetTickCount64());
      Nt.PERF m; if (Nt.GetPerformanceInfo(out m, Marshal.SizeOf(typeof(Nt.PERF)))) { long pg = (long)m.Pagina; f.MemTotal = (long)m.Total * pg; f.MemLivre = (long)m.Livre * pg; f.MemUso = f.MemTotal - f.MemLivre; f.MemPct = f.MemTotal > 0 ? f.MemUso * 100.0 / f.MemTotal : 0; f.Commit = (long)m.Commit * pg; f.CommitMax = (long)m.Limite * pg; f.KPag = (long)m.KPag * pg; f.KNPag = (long)m.KNPag * pg; }
      f.Modificada = (long)geral.Um(MMod); f.Cache = f.Modificada + (long)(geral.Um(MNor) + geral.Um(MRes) + geral.Um(MCor)); foreach (var p in f.Procs) if (p.Nome == /*~*/"Memory Compression") f.Comprimida = p.Ws;
      if (volta % 5 == 0) try { var d = new Dictionary<int, List<Servico>>(); foreach (var s in Servico.Listar()) if (s.Pid > 0) { List<Servico> l; if (!d.TryGetValue(s.Pid, out l)) d[s.Pid] = l = new List<Servico>(); l.Add(s); } servs = d; } catch (Exception e) { if (volta == 0) Dados.Erro(e); }
      foreach (var p in f.Procs) { List<Servico> l; if (servs.TryGetValue(p.Pid, out l)) p.Servs = l; }
      foreach (var j in Nt.Janelas()) { Proc p; if (!f.Por.TryGetValue(j.Pid, out p)) continue; if (p.Jans == null) p.Jans = new List<Nt.Janela>(); p.Jans.Add(j); if (j.Travada) p.Travado = true; }
      foreach (var p in f.Procs) if (p.Pid > 4) { var h = Nt.OpenProcess(0x1000, false, p.Pid); if (h == IntPtr.Zero) continue; p.Eficiente = Nt.Eficiente(h); Nt.CloseHandle(h); }
      Discos(f); Redes(f, seg); Placas(f); if (Etw.Ativo && seg > 0) foreach (var x in Etw.Pegar()) { Proc p; if (f.Por.TryGetValue(x.Key, out p)) p.Rede = x.Value * 8 / seg; }
#if TESTE
      Falso.Completar(f, volta);
#endif
      volta++; Hist.Somar(f); return f;
    }

    // ---- discos
    static Dictionary<string, Disco> modelos;
    static void Modelos() {
      modelos = new Dictionary<string, Disco>(); var tp = new Dictionary<string, string>(); try { foreach (var d in Wmi.Ler("SELECT DeviceId, MediaType, BusType FROM MSFT_PhysicalDisk", @"root\Microsoft\Windows\Storage")) { string mt = Wmi.S(d, "MediaType"), bt = Wmi.S(d, "BusType"); tp[Wmi.S(d, "DeviceId")] = mt == "4" ? bt == "17" ? /*~*/"SSD (NVMe)" : bt == "11" ? /*~*/"SSD (SATA)" : "SSD" : mt == "3" ? "HDD" : bt == "7" ? "USB" : ""; } } catch { }
      try { foreach (var d in Wmi.Ler("SELECT Index, Model, Size FROM Win32_DiskDrive")) { long n; long.TryParse(Wmi.S(d, "Size"), out n); string i = Wmi.S(d, "Index"), t; tp.TryGetValue(i, out t); modelos[i] = new Disco { Modelo = Wmi.S(d, "Model"), Tamanho = n, Tipo = t ?? "" }; } } catch { }
    }
    static void Discos(Foto f) {
      if (modelos == null) { modelos = new Dictionary<string, Disco>(); ThreadPool.QueueUserWorkItem(_ => Modelos()); }
      var por = new Dictionary<string, Disco>(); foreach (var x in geral.Todos(DIdle)) { if (x.Key == "_Total" || por.ContainsKey(x.Key)) continue; int e = x.Key.IndexOf(' '); var d = new Disco { Id = e < 0 ? x.Key : x.Key.Substring(0, e), Letras = e < 0 ? "" : x.Key.Substring(e + 1), Ativo = Lim(100 - x.Value) }; Disco m; if (modelos.TryGetValue(d.Id, out m)) { d.Modelo = m.Modelo; d.Tipo = m.Tipo; d.Tamanho = m.Tamanho; } d.Sistema = (" " + d.Letras).IndexOf(" " + Environment.GetFolderPath(Environment.SpecialFolder.Windows).Substring(0, 2), StringComparison.OrdinalIgnoreCase) >= 0; por[x.Key] = d; f.Discos.Add(d); f.DiscoPct = Math.Max(f.DiscoPct, d.Ativo); }
      Disco y; foreach (var x in geral.Todos(DLe)) if (por.TryGetValue(x.Key, out y)) y.Le = x.Value; foreach (var x in geral.Todos(DGr)) if (por.TryGetValue(x.Key, out y)) y.Grava = x.Value; foreach (var x in geral.Todos(DRe)) if (por.TryGetValue(x.Key, out y)) y.Resp = x.Value * 1000; f.Discos.Sort((a, b) => string.CompareOrdinal(a.Id.PadLeft(4), b.Id.PadLeft(4)));
    }

    // ---- redes
    class Lig { public NetworkInterface N; public Adaptador A; public long E, R; public bool Tem; } static List<Lig> ligs = new List<Lig>();
    static void Redes(Foto f, double seg) {
      if (volta % 10 == 0) try {
        var l = new List<Lig>(); foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) {
          if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback || n.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue; var a = new Adaptador { Id = n.Id, Nome = n.Name, Modelo = n.Description, SemFio = n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211, Veloc = n.Speed };
          try { var ip = n.GetIPProperties(); a.Dns = ip.DnsSuffix; foreach (var u in ip.UnicastAddresses) if (u.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) { if (a.Ipv4 == "") a.Ipv4 = u.Address.ToString(); } else if (a.Ipv6 == "") a.Ipv6 = u.Address.ToString(); } catch { } if (a.Ipv4 == "" && a.Ipv6 == "") continue;
          var v = ligs.Find(x => x.A.Id == n.Id); l.Add(new Lig { N = n, A = a, E = v == null ? 0 : v.E, R = v == null ? 0 : v.R, Tem = v != null }); } ligs = l;
      } catch (Exception e) { if (volta == 0) Dados.Erro(e); }
      foreach (var g in ligs) try { var s = g.N.GetIPStatistics(); long e = s.BytesSent, r = s.BytesReceived; var b = g.A; var a = new Adaptador { Id = b.Id, Nome = b.Nome, Modelo = b.Modelo, Ipv4 = b.Ipv4, Ipv6 = b.Ipv6, Dns = b.Dns, SemFio = b.SemFio, Veloc = b.Veloc }; if (g.Tem && seg > 0) { a.Envia = Math.Max(0, e - g.E) * 8 / seg; a.Recebe = Math.Max(0, r - g.R) * 8 / seg; } g.E = e; g.R = r; g.Tem = true; f.Redes.Add(a); if (a.Veloc > 0) f.RedePct = Math.Max(f.RedePct, Lim(Math.Max(a.Envia, a.Recebe) * 100 / a.Veloc)); } catch { }
    }

    // ---- placas de vídeo
    static List<Placa> placas;
    [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid g, out IntPtr f); delegate int Enumera(IntPtr f, int i, out IntPtr a); delegate int Descreve(IntPtr a, IntPtr d);
    static T Metodo<T>(IntPtr o, int i) where T : class { return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), i * IntPtr.Size), typeof(T)) as T; }
    static void AcharPlacas() {
      placas = new List<Placa>(); try {
        var g = new Guid("770aae78-f26f-4dba-a829-253c83d1b387"); IntPtr fab; if (CreateDXGIFactory1(ref g, out fab) != 0) return; var en = Metodo<Enumera>(fab, 12); var b = Marshal.AllocHGlobal(400);
        for (int i = 0; i < 16; i++) { IntPtr a; if (en(fab, i, out a) != 0) break; for (int k = 0; k < 400; k += 4) Marshal.WriteInt32(b, k, 0); if (Metodo<Descreve>(a, 10)(a, b) == 0) { int o = 272; var p = new Placa { Nome = Marshal.PtrToStringUni(b), MemTotal = (long)Marshal.ReadIntPtr(b, o), SharedTotal = (long)Marshal.ReadIntPtr(b, o + IntPtr.Size * 2) }; uint baixo = (uint)Marshal.ReadInt32(b, o + IntPtr.Size * 3); int alto = Marshal.ReadInt32(b, o + IntPtr.Size * 3 + 4), fl = Marshal.ReadInt32(b, o + IntPtr.Size * 3 + 8); p.Luid = "0x" + alto.ToString("X8") + "_0x" + baixo.ToString("X8"); if ((fl & 2) == 0 && !placas.Exists(x => x.Luid == p.Luid)) placas.Add(p); } Marshal.Release(a); } Marshal.FreeHGlobal(b); Marshal.Release(fab);
        const string kc = @"HKLM\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"; foreach (var s in Reg.Subs(kc)) { string n = Reg.Texto(kc + "\\" + s, "DriverDesc"); foreach (var p in placas) if (p.Nome == n) { p.Versao = Reg.Texto(kc + "\\" + s, "DriverVersion"); p.Data = Reg.Texto(kc + "\\" + s, "DriverDate"); } }
      } catch (Exception e) { Dados.Erro(e); }
    }
    static string Parte(string s, string a, string b) { int i = s.IndexOf(a, StringComparison.Ordinal); if (i < 0) return ""; i += a.Length; int j = b == null ? s.Length : s.IndexOf(b, i, StringComparison.Ordinal); return j < 0 ? s.Substring(i) : s.Substring(i, j - i); }
    static void Placas(Foto f) {
      if (placas == null) AcharPlacas(); foreach (var p in placas) f.Placas.Add(new Placa { Luid = p.Luid, Nome = p.Nome, Versao = p.Versao, Data = p.Data, MemTotal = p.MemTotal, SharedTotal = p.SharedTotal }); if (f.Placas.Count == 0) return;
      var eng = new Dictionary<string, double>(); foreach (var x in gpu.Todos(GEng)) {
        string luid = Parte(x.Key, "luid_", "_phys"), en = Parte(x.Key, "_eng_", "_engtype"), tipo = Parte(x.Key, "engtype_", null); int pid; int.TryParse(Parte(x.Key, "pid_", "_"), out pid); int g = f.Placas.FindIndex(q => q.Luid.Equals(luid, StringComparison.OrdinalIgnoreCase)); if (g < 0) continue; string k = g + "|" + tipo + "|" + en; double v; eng.TryGetValue(k, out v); eng[k] = v + x.Value;
        Proc p; if (x.Value > 0 && f.Por.TryGetValue(pid, out p) && x.Value > p.Gpu) { p.Gpu = Lim(x.Value); p.Motor = "GPU " + g + " - " + tipo; } }
      foreach (var x in eng) { var q = x.Key.Split('|'); var pl = f.Placas[int.Parse(q[0])]; double v; pl.Motores.TryGetValue(q[1], out v); pl.Motores[q[1]] = Lim(Math.Max(v, x.Value)); pl.Uso = Lim(Math.Max(pl.Uso, x.Value)); } foreach (var p in f.Placas) f.GpuPct = Math.Max(f.GpuPct, p.Uso);
      foreach (var x in gpu.Todos(GMem)) { int pid; Proc p; if (int.TryParse(Parte(x.Key, "pid_", "_"), out pid) && f.Por.TryGetValue(pid, out p)) p.GpuMem += (long)x.Value; }
      foreach (var x in gpu.Todos(GAd)) { var p = f.Placas.Find(q => q.Luid.Equals(Parte(x.Key, "luid_", "_phys"), StringComparison.OrdinalIgnoreCase)); if (p != null) p.Mem += (long)x.Value; } foreach (var x in gpu.Todos(GSh)) { var p = f.Placas.Find(q => q.Luid.Equals(Parte(x.Key, "luid_", "_phys"), StringComparison.OrdinalIgnoreCase)); if (p != null) p.Shared += (long)x.Value; }
    }
  }

  static class Fmt {
    static CultureInfo C { get { return CultureInfo.CurrentCulture; } }
    public static string Pct(double v) { return v < .05 ? "0%" : v.ToString(v >= 99.95 ? "0" : "0.0", C) + "%"; } public static string Pct0(double v) { return Math.Round(v).ToString("0", C) + "%"; }
    public static string MB(long b) { return (b / 1048576.0).ToString("#,0.0", C) + " MB"; } public static string KB(long b) { return (b / 1024).ToString("#,0", C) + " K"; }
    public static string GB(long b, string f = "0.0") { return (b / 1073741824.0).ToString(f, C) + " GB"; }
    public static string Tam(long b) { return b >= 1099511627776L ? (b / 1099511627776.0).ToString("0.0", C) + " TB" : b >= 1073741824 ? GB(b) : b >= 1048576 ? (b / 1048576.0).ToString("0", C) + " MB" : (b / 1024.0).ToString("0", C) + " KB"; }
    public static string MBs(double v) { v /= 1048576; return v < .05 ? /*~*/"0 MB/s" : v.ToString("#,0.0", C) + " MB/s"; } public static string Bs(double v) { return v >= 1073741824 ? (v / 1073741824).ToString("0.0", C) + " GB/s" : v >= 1048576 ? (v / 1048576).ToString("0.0", C) + " MB/s" : (v / 1024).ToString("0", C) + " KB/s"; }
    public static string Mbps(double v) { v /= 1e6; return v < .05 ? /*~*/"0 Mbps" : v.ToString("#,0.0", C) + " Mbps"; } public static string Bits(double v) { return v >= 1e9 ? (v / 1e9).ToString("0.0", C) + " Gbps" : v >= 1e6 ? (v / 1e6).ToString("0.0", C) + " Mbps" : (v / 1e3).ToString("0", C) + " Kbps"; }
    public static string Horas(TimeSpan t) { return ((int)t.TotalHours) + t.ToString(@"\:mm\:ss"); } public static string Dias(TimeSpan t) { return t.Days + ":" + t.ToString(@"hh\:mm\:ss"); }
  }
}
