using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Config {

  class Falha : Exception { public Falha(string m) : base(m) { } }

  static class Reg {
    static RegistryKey Raiz(ref string c) {
      int i = c.IndexOf('\\'); string r = c.Substring(0, i); c = c.Substring(i + 1);
      var v = Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default;
      if (r == "HKLM") return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, v);
      if (r == "HKCR") return RegistryKey.OpenBaseKey(RegistryHive.ClassesRoot, v);
      return RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, v);
    }
    public static object Ler(string chave, string nome) {
      try { using (var r = Raiz(ref chave)) using (var k = r.OpenSubKey(chave)) return k == null ? null : k.GetValue(nome); } catch { return null; }
    }
    public static string Texto(string chave, string nome, string padrao = "") { var v = Ler(chave, nome); return v == null ? padrao : v.ToString(); }
    public static int Num(string chave, string nome, int padrao = 0) {
      var v = Ler(chave, nome); if (v == null) return padrao;
      if (v is int) return (int)v;
      int n; return int.TryParse(v.ToString(), out n) ? n : padrao;
    }
    public static string[] Subs(string chave) {
      try { using (var r = Raiz(ref chave)) using (var k = r.OpenSubKey(chave)) return k == null ? new string[0] : k.GetSubKeyNames(); } catch { return new string[0]; }
    }
    public static string[] Nomes(string chave) {
      try { using (var r = Raiz(ref chave)) using (var k = r.OpenSubKey(chave)) return k == null ? new string[0] : k.GetValueNames(); } catch { return new string[0]; }
    }
    public static void Gravar(string chave, string nome, object valor) {
      try {
        using (var r = Raiz(ref chave)) using (var k = r.CreateSubKey(chave)) {
          if (k == null) throw new Falha("O Windows não deixou gravar essa opção.");
          if (valor is int) k.SetValue(nome, valor, RegistryValueKind.DWord);
          else if (valor is byte[]) k.SetValue(nome, valor, RegistryValueKind.Binary);
          else k.SetValue(nome, valor.ToString(), RegistryValueKind.String);
        }
      } catch (UnauthorizedAccessException) { throw new Falha("O Windows protege essa opção contra alterações de outros programas."); }
    }
    public static void Apagar(string chave, string nome) {
      try { using (var r = Raiz(ref chave)) using (var k = r.OpenSubKey(chave, true)) if (k != null) k.DeleteValue(nome, false); }
      catch (UnauthorizedAccessException) { throw new Falha("O Windows protege essa opção contra alterações de outros programas."); }
    }
  }

  class Saida { public int Codigo; public string Texto = ""; }

  static class Exec {
    [DllImport("kernel32.dll")] static extern int GetOEMCP();
    public static Saida Rodar(string arq, string args, int ms = 30000, Encoding enc = null) {
      var s = new Saida();
      try {
        var i = new ProcessStartInfo(arq, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        if (enc == null) try { enc = Encoding.GetEncoding(GetOEMCP()); } catch { }
        if (enc != null) { i.StandardOutputEncoding = enc; i.StandardErrorEncoding = enc; }
        using (var p = Process.Start(i)) {
          var o = p.StandardOutput.ReadToEndAsync(); var e = p.StandardError.ReadToEndAsync();
          if (!p.WaitForExit(ms)) { try { p.Kill(); } catch { } s.Codigo = -2; s.Texto = "O comando demorou demais."; return s; }
          Task.WaitAll(new Task[] { o, e }, 3000);
          s.Codigo = p.ExitCode; s.Texto = (o.Result + e.Result).Trim();
        }
      } catch (Exception ex) { s.Codigo = -1; s.Texto = ex.Message; }
      return s;
    }
    public static void Exigir(string arq, string args, int ms = 30000) {
      var s = Rodar(arq, args, ms); if (s.Codigo != 0) throw new Falha(s.Texto.Length > 0 ? s.Texto : "O comando terminou com o código " + s.Codigo + ".");
    }
    public static string PowerShell(string script, int ms = 60000) {
      string b = Convert.ToBase64String(Encoding.Unicode.GetBytes("$ProgressPreference='SilentlyContinue';[Console]::OutputEncoding=[Text.Encoding]::UTF8;" + script));
      return Rodar("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + b, ms, new UTF8Encoding(false)).Texto;
    }
    public static void Abrir(string arq, string args = "") {
      try { Process.Start(new ProcessStartInfo(arq, args) { UseShellExecute = true }); }
      catch (Exception e) { throw new Falha("Não foi possível abrir: " + e.Message); }
    }
    public static void Separar(string linha, out string arq, out string args) {
      linha = Environment.ExpandEnvironmentVariables(linha.Trim());
      if (linha.StartsWith("\"")) { int f = linha.IndexOf('"', 1); if (f < 0) f = linha.Length; arq = linha.Substring(1, f - 1); args = f + 1 < linha.Length ? linha.Substring(f + 1).Trim() : ""; return; }
      int e = linha.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
      if (e > 0) { arq = linha.Substring(0, e + 4); args = linha.Substring(e + 4).Trim(); return; }
      int q = linha.IndexOf(' '); arq = q < 0 ? linha : linha.Substring(0, q); args = q < 0 ? "" : linha.Substring(q + 1);
    }
  }

  static class Wmi {
    public static List<Dictionary<string, object>> Ler(string consulta, string escopo = @"root\cimv2") {
      var l = new List<Dictionary<string, object>>();
      using (var b = new ManagementObjectSearcher(escopo, consulta)) foreach (ManagementObject o in b.Get()) {
          var d = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
          foreach (PropertyData p in o.Properties) d[p.Name] = p.Value;
          d["__PATH"] = o.Path.Path; l.Add(d); o.Dispose();
        }
      return l;
    }
    public static uint Chamar(string caminho, string metodo, params object[] args) {
      using (var o = new ManagementObject(caminho)) { var r = o.InvokeMethod(metodo, args); return r == null ? 0 : Convert.ToUInt32(r); }
    }
    public static string S(Dictionary<string, object> d, string n) { object v; return d.TryGetValue(n, out v) && v != null ? v.ToString() : ""; }
  }

  static class Win {
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern bool SystemParametersInfo(int a, int u, string p, int f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SystemParametersInfoW")] public static extern bool SpiPtr(int a, int u, IntPtr p, int f);
    [DllImport("user32.dll", SetLastError = true, EntryPoint = "SystemParametersInfoW")] public static extern bool SpiRef(int a, int u, ref int p, int f);
    [DllImport("user32.dll", SetLastError = true, EntryPoint = "SystemParametersInfoW")] public static extern bool SpiArr(int a, int u, [In, Out] int[] p, int f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, string l, int f, int t, out IntPtr r);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SwapMouseButton(bool t);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEMORIA m);
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int SHLoadIndirectString(string s, StringBuilder o, int n, IntPtr r);
    [DllImport("shell32.dll")] public static extern void SHChangeNotify(int e, int f, IntPtr a, IntPtr b);
    [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(int m, ref APPBAR d);
    [DllImport("winbrand.dll", CharSet = CharSet.Unicode)] static extern IntPtr BrandingFormatString(string f);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern bool SetComputerNameEx(int t, string n);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string n, IntPtr c, ref Guid i, [MarshalAs(UnmanagedType.Interface)] out IShellItem o);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] public static extern int AddFontResource(string f);

    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem { void BindToHandler(IntPtr p, ref Guid b, ref Guid r, out IntPtr o); void GetParent(out IShellItem p); void GetDisplayName(int s, [MarshalAs(UnmanagedType.LPWStr)] out string n); }
    [StructLayout(LayoutKind.Sequential)] struct MEMORIA { public uint t, carga; public ulong total, livre, a, b, c, d, e; }
    [StructLayout(LayoutKind.Sequential)] struct APPBAR { public int t; public IntPtr h; public int c, e, l, tp, r, b; public IntPtr p; }

    public static int Build { get { return Reg.Num(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", 0); } }
    // Tudo o que muda entre o Windows 10 e o 11 passa por aqui.
    static int onze = -1; public static bool Onze { get { if (onze < 0) onze = Build >= 22000 ? 1 : 0; return onze == 1; } }
    // Ícones que só existem na fonte do Windows 11, com o mais parecido da fonte do 10.
    static readonly string[] Glifos = { "F012", "E7B8", "E11C", "E753", "E782", "E770", "E7C2", "E8DE", "F27F", "E995" };
    public static string Glifo(string c) { if (Onze) return c; int i = Array.IndexOf(Glifos, c); return i >= 0 && i % 2 == 0 ? Glifos[i + 1] : c; }

    public static void Avisar(string area) { IntPtr r; SendMessageTimeout((IntPtr)0xffff, 0x1A, IntPtr.Zero, area, 2, 400, out r); }
    public static int Spi(int acao, int padrao) { int v = padrao; return SpiRef(acao, 0, ref v, 0) ? v : padrao; }
    public static void SpiGravar(int acao, int u, IntPtr p) { if (!SpiPtr(acao, u, p, 3)) throw new Falha("O Windows recusou a alteração."); }

    public static string Traduzir(string s) {
      if (string.IsNullOrEmpty(s) || s[0] != '@') return s;
      var b = new StringBuilder(1024);
      try { return SHLoadIndirectString(s, b, b.Capacity, IntPtr.Zero) == 0 ? b.ToString() : ""; } catch { return ""; }
    }
    public static string NomeApp(string aumid) {
      try { var g = typeof(IShellItem).GUID; IShellItem i; SHCreateItemFromParsingName("shell:AppsFolder\\" + aumid, IntPtr.Zero, ref g, out i); string n; i.GetDisplayName(0, out n); return n; } catch { return null; }
    }
    public static bool BarraOculta {
      get { var d = new APPBAR(); d.t = Marshal.SizeOf(d); return ((int)SHAppBarMessage(4, ref d) & 1) != 0; }
      set { var d = new APPBAR(); d.t = Marshal.SizeOf(d); d.p = (IntPtr)(value ? 1 : 0); SHAppBarMessage(10, ref d); }
    }
    public static double RamGB { get { var m = new MEMORIA(); m.t = (uint)Marshal.SizeOf(m); GlobalMemoryStatusEx(ref m); return m.total / 1073741824.0; } }
    public static string Edicao {
      get {
        try { var p = BrandingFormatString("%WINDOWS_LONG%"); if (p != IntPtr.Zero) { var s = Marshal.PtrToStringUni(p); if (!string.IsNullOrEmpty(s) && s.IndexOf('%') < 0) return s; } } catch { }
        var n = Reg.Texto(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "ProductName", "Windows");
        return Build >= 22000 ? n.Replace("Windows 10", "Windows 11") : n;
      }
    }
    public static string Compilacao { get { return Build + "." + Reg.Num(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "UBR", 0); } }
    public static string Tamanho(double b) {
      string[] u = { "bytes", "KB", "MB", "GB", "TB" }; int i = 0; while (b >= 1024 && i < 4) { b /= 1024; i++; }
      return b.ToString(i < 2 ? "0" : b < 100 ? "0.#" : "0") + " " + u[i];
    }
  }

  static class Conta {
    public static string Sid { get { try { return System.Security.Principal.WindowsIdentity.GetCurrent().User.Value; } catch { return ""; } } }
    public static string Email {
      get {
        foreach (var s in Reg.Subs(@"HKCU\Software\Microsoft\IdentityCRL\UserExtendedProperties")) if (s.Contains("@")) return s;
        return "";
      }
    }
    public static string Nome {
      get {
        const string k = @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\LogonUI";
        var n = Reg.Texto(k, "LastLoggedOnUserSID") == Sid ? Reg.Texto(k, "LastLoggedOnDisplayName") : "";
        if (n.Length == 0) n = Casca.NomeCompleto(); return n.Length > 0 ? n : Environment.UserName;
      }
    }
    public static string Foto {
      get {
        string k = @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\AccountPicture\Users\" + Sid;
        foreach (var t in new[] { "Image192", "Image240", "Image208", "Image96", "Image64" }) { var f = Reg.Texto(k, t); if (f.Length > 0 && File.Exists(f)) return f; }
        return null;
      }
    }
    public static bool Admin { get { try { return new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator); } catch { return false; } } }
  }

  // As classes WinRT são chamadas por reflexão para o app não depender do SDK do Windows.
  static class WinRt {
    static MethodInfo asTask;
    public static Type T(string nome, string conjunto) {
      var t = Type.GetType(nome + ", " + conjunto + ", ContentType=WindowsRuntime", false);
      if (t == null) throw new Falha("Este Windows não oferece esse recurso."); return t;
    }
    public static object Esperar(object op, Type res, int ms = 20000) {
      if (asTask == null) {
        var e = Assembly.Load("System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089").GetType("System.WindowsRuntimeSystemExtensions");
        foreach (var m in e.GetMethods()) if (m.Name == "AsTask" && m.IsGenericMethod && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.Name == "IAsyncOperation`1") { asTask = m; break; }
      }
      var t = (Task)asTask.MakeGenericMethod(res).Invoke(null, new[] { op });
      if (!t.Wait(ms)) throw new Falha("O Windows demorou demais para responder.");
      return t.GetType().GetProperty("Result").GetValue(t, null);
    }
    public static object P(Type t, object o, string n) { return t.GetProperty(n).GetValue(o, null); }

    static Type Radio { get { return T("Windows.Devices.Radios.Radio", "Windows.System.Devices"); } }
    static System.Collections.IEnumerable Radios() {
      var r = Radio; var op = r.GetMethod("GetRadiosAsync").Invoke(null, null);
      return (System.Collections.IEnumerable)Esperar(op, typeof(IReadOnlyList<>).MakeGenericType(r));
    }
    // tipo: 1 Wi-Fi, 2 celular, 3 Bluetooth. Volta null se o PC não tem o rádio.
    public static bool? RadioLigado(int tipo) {
      bool? v = null; foreach (var r in Radios()) if (Convert.ToInt32(P(Radio, r, "Kind")) == tipo) v = (v ?? false) || Convert.ToInt32(P(Radio, r, "State")) == 1; return v;
    }
    public static void LigarRadio(int tipo, bool ligar) {
      var est = T("Windows.Devices.Radios.RadioState", "Windows.System.Devices"); var ac = T("Windows.Devices.Radios.RadioAccessStatus", "Windows.System.Devices"); bool achou = false;
      foreach (var r in Radios()) {
        int k = Convert.ToInt32(P(Radio, r, "Kind")); if (tipo != 0 && k != tipo) continue; achou = true;
        var op = Radio.GetMethod("SetStateAsync").Invoke(r, new[] { Enum.ToObject(est, ligar ? 1 : 2) });
        if (Convert.ToInt32(Esperar(op, ac)) != 1) throw new Falha("O Windows não autorizou a mudança. Confira Privacidade e segurança > Rádios.");
      }
      if (!achou) throw new Falha("Nenhum adaptador foi encontrado.");
    }
    static object Hotspot(out Type tm) {
      var ni = T("Windows.Networking.Connectivity.NetworkInformation", "Windows.Networking.Connectivity");
      var pf = ni.GetMethod("GetInternetConnectionProfile").Invoke(null, null);
      if (pf == null) throw new Falha("Conecte o computador à internet antes de usar o hotspot.");
      tm = T("Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager", "Windows.Networking.NetworkOperators");
      MethodInfo m = null; foreach (var x in tm.GetMethods()) if (x.Name == "CreateFromConnectionProfile" && x.GetParameters().Length == 1) m = x;
      return m.Invoke(null, new[] { pf });
    }
    public static bool HotspotLigado(out string nome, out string senha) {
      Type tm; var h = Hotspot(out tm); var cf = tm.GetMethod("GetCurrentAccessPointConfiguration").Invoke(h, null);
      var tc = T("Windows.Networking.NetworkOperators.NetworkOperatorTetheringAccessPointConfiguration", "Windows.Networking.NetworkOperators");
      nome = P(tc, cf, "Ssid") as string; senha = P(tc, cf, "Passphrase") as string;
      return Convert.ToInt32(P(tm, h, "TetheringOperationalState")) == 1;
    }
    public static void LigarHotspot(bool ligar) {
      Type tm; var h = Hotspot(out tm); var tr = T("Windows.Networking.NetworkOperators.NetworkOperatorTetheringOperationResult", "Windows.Networking.NetworkOperators");
      var r = Esperar(tm.GetMethod(ligar ? "StartTetheringAsync" : "StopTetheringAsync").Invoke(h, null), tr, 40000);
      int s = Convert.ToInt32(P(tr, r, "Status")); if (s != 0) throw new Falha("O hotspot não pôde ser " + (ligar ? "ligado" : "desligado") + " (código " + s + ").");
    }
    public class Item { public string Id, Nome; public bool Conectado; }
    public static List<Item> BluetoothLE() {
      var le = T("Windows.Devices.Bluetooth.BluetoothLEDevice", "Windows.Devices.Bluetooth"); var di = T("Windows.Devices.Enumeration.DeviceInformation", "Windows.Devices.Enumeration");
      var cs = T("Windows.Devices.Bluetooth.BluetoothConnectionStatus", "Windows.Devices.Bluetooth"); var l = new List<Item>(); var con = new HashSet<string>();
      var find = di.GetMethod("FindAllAsync", new[] { typeof(string) }); var col = T("Windows.Devices.Enumeration.DeviceInformationCollection", "Windows.Devices.Enumeration");
      var selC = (string)le.GetMethod("GetDeviceSelectorFromConnectionStatus").Invoke(null, new[] { Enum.ToObject(cs, 1) });
      foreach (var d in (System.Collections.IEnumerable)Esperar(find.Invoke(null, new object[] { selC }), col)) con.Add((string)P(di, d, "Id"));
      var sel = (string)le.GetMethod("GetDeviceSelectorFromPairingState").Invoke(null, new object[] { true });
      foreach (var d in (System.Collections.IEnumerable)Esperar(find.Invoke(null, new object[] { sel }), col)) { var i = new Item { Id = (string)P(di, d, "Id"), Nome = (string)P(di, d, "Name") }; i.Conectado = con.Contains(i.Id); l.Add(i); }
      return l;
    }
    public static void DesparearLE(string id) {
      var di = T("Windows.Devices.Enumeration.DeviceInformation", "Windows.Devices.Enumeration"); var pr = T("Windows.Devices.Enumeration.DeviceInformationPairing", "Windows.Devices.Enumeration");
      var ur = T("Windows.Devices.Enumeration.DeviceUnpairingResult", "Windows.Devices.Enumeration");
      var d = Esperar(di.GetMethod("CreateFromIdAsync", new[] { typeof(string) }).Invoke(null, new object[] { id }), di);
      var r = Esperar(pr.GetMethod("UnpairAsync").Invoke(P(di, d, "Pairing"), null), ur);
      if (Convert.ToInt32(P(ur, r, "Status")) > 1) throw new Falha("O Windows não conseguiu remover o dispositivo.");
    }
    // Recebe o pedido do Windows durante o emparelhamento. O tipo certo do evento só é conhecido na hora.
    class Receptor {
      public Func<int, string, string> Responder; public Action<string> Nota;
      public void Ao<S, A>(S s, A a) {
        var t = typeof(A); object ad = null; var g = t.GetMethod("GetDeferral");
        try {
          ad = g.Invoke(a, null); int k = Convert.ToInt32(t.GetProperty("PairingKind").GetValue(a, null)); string pin = ""; try { pin = t.GetProperty("Pin").GetValue(a, null) as string ?? ""; } catch { } Nota("pedido tipo " + k); var r = Responder(k, pin); Nota(r == null ? "recusado" : "aceito");
          if (r != null) { if (k == 4) t.GetMethod("Accept", new[] { typeof(string) }).Invoke(a, new object[] { r }); else t.GetMethod("Accept", Type.EmptyTypes).Invoke(a, null); }
        } catch (Exception e) { Nota("pedido: " + (e.InnerException ?? e)); } finally { if (ad != null) try { g.ReturnType.GetMethod("Complete").Invoke(ad, null); } catch (Exception e) { Nota("fim: " + e.Message); } }
      }
    }
    // Emparelha pelo mesmo caminho do app Configurações do Windows, que também instala o áudio, o teclado e os outros serviços do aparelho.
    // tipos de pedido: 1 só confirmar, 2 mostrar código, 4 digitar código, 8 comparar códigos. Volta 0 ou 3 se deu certo; -1 se o aparelho não foi achado.
    public static int Parear(ulong end, Func<int, string, string> responder, Action<string> nota) {
      const string en = "Windows.Devices.Enumeration"; var bd = T("Windows.Devices.Bluetooth.BluetoothDevice", "Windows.Devices.Bluetooth"); var di = T(en + ".DeviceInformation", en); var pr = T(en + ".DeviceInformationPairing", en); var cp = T(en + ".DeviceInformationCustomPairing", en); var ar = T(en + ".DevicePairingRequestedEventArgs", en); var kd = T(en + ".DevicePairingKinds", en); var rs = T(en + ".DevicePairingResult", en); var ur = T(en + ".DeviceUnpairingResult", en);
      Func<object> achar = () => {
        object inf = null; try { var d = Esperar(bd.GetMethod("FromBluetoothAddressAsync", new[] { typeof(ulong) }).Invoke(null, new object[] { end }), bd); if (d != null) inf = P(bd, d, "DeviceInformation"); } catch (Exception e) { nota("achar: " + (e.InnerException ?? e).Message); }
        if (inf != null) return inf; var sel = (string)bd.GetMethod("GetDeviceSelectorFromBluetoothAddress", new[] { typeof(ulong) }).Invoke(null, new object[] { end }); var col = T(en + ".DeviceInformationCollection", en); foreach (var x in (System.Collections.IEnumerable)Esperar(di.GetMethod("FindAllAsync", new[] { typeof(string) }).Invoke(null, new object[] { sel }), col, 40000)) return x; return null;
      };
      var info = achar(); if (info == null) { nota("aparelho não encontrado"); return -1; } var par = P(di, info, "Pairing");
      // Um emparelhamento antigo, que só um dos lados ainda guarda, faz o novo falhar.
      if ((bool)P(pr, par, "IsPaired")) { nota("desfazendo o antigo"); Esperar(pr.GetMethod("UnpairAsync").Invoke(par, null), ur); System.Threading.Thread.Sleep(1200); info = achar(); if (info == null) return -1; par = P(di, info, "Pairing"); }
      nota("pode emparelhar: " + P(pr, par, "CanPair")); var cu = P(pr, par, "Custom"); var add = cp.GetMethod("add_PairingRequested"); var rec = new Receptor { Responder = responder, Nota = nota }; var ev = Delegate.CreateDelegate(add.GetParameters()[0].ParameterType, rec, typeof(Receptor).GetMethod("Ao").MakeGenericMethod(cp, ar)); var ficha = add.Invoke(cu, new object[] { ev });
      try { var r = Esperar(cp.GetMethod("PairAsync", new[] { kd }).Invoke(cu, new[] { Enum.ToObject(kd, 15) }), rs, 120000); int st = Convert.ToInt32(P(rs, r, "Status")); nota("resultado " + st); return st; }
      finally { try { cp.GetMethod("remove_PairingRequested").Invoke(cu, new[] { ficha }); } catch { } GC.KeepAlive(ev); GC.KeepAlive(rec); }
    }
    public static void LimparAreaTransferencia() { T("Windows.ApplicationModel.DataTransfer.Clipboard", "Windows.ApplicationModel.DataTransfer").GetMethod("ClearHistory").Invoke(null, null); }
  }
}
