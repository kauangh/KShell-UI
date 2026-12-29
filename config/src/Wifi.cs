using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading;

namespace Config {
  class Rede { public string Nome = "", Perfil = ""; public byte[] Ssid = new byte[0]; public int Sinal, Auth, Cifra; public bool Segura, Conectada, Salva; public bool Empresa { get { return Auth == 3 || Auth == 6 || Auth == 8 || Auth == 11; } } }

  // Permissão de localização. Desde o Windows 11 24H2 ela também decide quem vê as redes Wi-Fi, e gravar só no registro
  // não basta: quem liga de verdade é o comando do próprio Windows.
  static class Localizacao {
    const string Cs = @"\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\", Pol = @"HKLM\SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors";
    public static bool Bloqueada { get { return Reg.Num(Pol, "DisableLocation") == 1; } }
    public static void Desbloquear() { Reg.Apagar(Pol, "DisableLocation"); }
    // 0 = o sistema nega, 2 = a pessoa negou, 3 = o Windows vai perguntar, 4 = liberado. Esta consulta não mostra nenhum pedido.
    public static int Acesso() {
      try { var t = WinRt.T("Windows.Security.Authorization.AppCapabilityAccess.AppCapability", "Windows.Security"); var c = t.GetMethod("Create").Invoke(null, new object[] { "wiFiControl" }); return Convert.ToInt32(t.GetMethod("CheckAccess").Invoke(c, null)); } catch (Exception) { }
      foreach (var k in new[] { "HKLM" + Cs + "location", "HKCU" + Cs + "location", "HKCU" + Cs + @"location\NonPackaged" }) if (Reg.Texto(k, "Value", "Allow") != "Allow") return 0; return 4;
    }
    public static bool Ativa(string recurso) { return Reg.Texto("HKLM" + Cs + recurso, "Value", "Allow") == "Allow"; }
    public static void Mudar(string recurso, bool on) {
      string q = on ? "Allow" : "Deny", k = "HKLM" + Cs + recurso; Exec.Rodar(System.IO.Path.Combine(Environment.SystemDirectory, "SystemSettingsAdminFlows.exe"), "SetCamSystemGlobal " + recurso + (on ? " 1" : " 0"), 8000); if (Reg.Texto(k, "Value") != q) Reg.Gravar(k, "Value", q);
    }
    public static void Ligar() {
      if (Bloqueada) throw new Falha("A Localização está bloqueada por uma política deste computador."); if (Reg.Num(@"HKLM\SYSTEM\CurrentControlSet\Services\lfsvc", "Start", 3) == 4) Exec.Rodar("sc.exe", "config lfsvc start= demand");
      string u = "HKCU" + Cs + "location"; Mudar("location", true); Reg.Gravar(u, "Value", "Allow"); Reg.Gravar(u + @"\NonPackaged", "Value", "Allow"); foreach (var s in Reg.Subs(u + @"\NonPackaged")) if (s.IndexOf(@"#Program Files#Interface#", StringComparison.OrdinalIgnoreCase) >= 0 && Reg.Texto(u + @"\NonPackaged\" + s, "Value") == "Deny") Reg.Gravar(u + @"\NonPackaged\" + s, "Value", "Allow"); Exec.Rodar("sc.exe", "start lfsvc");
      // O serviço guarda as permissões na memória; reiniciar faz ele ler de novo.
      for (int i = 0; i < 12; i++) { int a = Acesso(); if (a == 4 || a == 3) return; if (i == 3) { Exec.Rodar("sc.exe", "stop camsvc"); Thread.Sleep(800); Exec.Rodar("sc.exe", "start camsvc"); } Thread.Sleep(400); }
      throw new Falha("O Windows não deixou ligar a Localização.");
    }
    public static void Desligar() { Mudar("location", false); Reg.Gravar("HKCU" + Cs + "location", "Value", "Deny"); }
  }

  static class Wifi {
    const string D = "wlanapi.dll";
    [DllImport(D)] static extern int WlanOpenHandle(int v, IntPtr r, out int n, out IntPtr h);
    [DllImport(D)] static extern int WlanCloseHandle(IntPtr h, IntPtr r);
    [DllImport(D)] static extern int WlanEnumInterfaces(IntPtr h, IntPtr r, out IntPtr l);
    [DllImport(D)] static extern int WlanScan(IntPtr h, ref Guid g, IntPtr s, IntPtr i, IntPtr r);
    [DllImport(D)] static extern int WlanGetAvailableNetworkList(IntPtr h, ref Guid g, int f, IntPtr r, out IntPtr l);
    [DllImport(D)] static extern int WlanConnect(IntPtr h, ref Guid g, ref PARAMS p, IntPtr r);
    [DllImport(D)] static extern int WlanDisconnect(IntPtr h, ref Guid g, IntPtr r);
    [DllImport(D)] static extern int WlanGetProfileList(IntPtr h, ref Guid g, IntPtr r, out IntPtr l);
    [DllImport(D, CharSet = CharSet.Unicode)] static extern int WlanDeleteProfile(IntPtr h, ref Guid g, string n, IntPtr r);
    [DllImport(D, CharSet = CharSet.Unicode)] static extern int WlanSetProfile(IntPtr h, ref Guid g, int f, string x, string s, bool o, IntPtr r, out int m);
    [DllImport(D, CharSet = CharSet.Unicode)] static extern int WlanGetProfile(IntPtr h, ref Guid g, string n, IntPtr r, out IntPtr x, ref int f, out int a);
    [DllImport(D)] static extern int WlanQueryInterface(IntPtr h, ref Guid g, int o, IntPtr r, out int t, out IntPtr d, IntPtr k);
    [DllImport(D)] static extern int WlanSetInterface(IntPtr h, ref Guid g, int o, int t, int[] d, IntPtr r);
    [DllImport(D)] static extern void WlanFreeMemory(IntPtr p);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct PARAMS { public int modo; [MarshalAs(UnmanagedType.LPWStr)] public string perfil; public IntPtr ssid, bss; public int tipo, flags; }

    public static string SemLocal { get { return "O Windows só mostra as redes Wi-Fi quando a Localização está ligada."; } }
    static void Ok(int r) {
      if (r == 0) return;
      if (r == 5) throw new Falha(SemLocal);
      if (r == 1062) throw new Falha("O serviço de Wi-Fi do Windows (WlanSvc) está parado.");
      throw new Falha(new System.ComponentModel.Win32Exception(r).Message);
    }
    // Falso quando pedir a lista faria o Windows negar ou mostrar o pedido de localização.
    public static bool PodeVer {
      get {
#if TESTE
        return !System.IO.File.Exists(@"C:\semlocal.txt");
#else
        return Reg.Num(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", 0) < 25977 || Localizacao.Acesso() == 4;
#endif
      }
    }
    // Nome da rede conectada pela Central de Rede, que não depende da localização.
    static string NomeNaCentral(Guid g) {
      try { dynamic m = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B"))); string so = null; int n = 0; foreach (dynamic c in m.GetNetworkConnections()) { string nome = c.GetNetwork().GetName(); n++; so = nome; try { if (new Guid(c.GetAdapterId().ToString()) == g) return nome; } catch (Exception) { } } return n == 1 ? so : null; } catch (Exception) { return null; }
    }
    // Redes já salvas, para conectar sem ver as que estão por perto.
    public static List<Rede> Salvas(Guid g) { string at = null;
#if TESTE
      at = "Casa_5G";
#else
      if (Ativa(g)) at = NomeNaCentral(g);
#endif
      var l = Perfis(g).ConvertAll(p => new Rede { Nome = p, Perfil = p, Salva = true, Segura = true, Sinal = 100, Conectada = p == at }); l.Sort((a, b) => a.Conectada != b.Conectada ? (a.Conectada ? -1 : 1) : string.Compare(a.Nome, b.Nome, StringComparison.CurrentCultureIgnoreCase)); return l; }
    static T Usar<T>(Func<IntPtr, T> f) { int v; IntPtr h; Ok(WlanOpenHandle(2, IntPtr.Zero, out v, out h)); try { return f(h); } finally { WlanCloseHandle(h, IntPtr.Zero); } }

    public static Guid? Placa(out string nome) {
      string n = ""; Guid? g;
#if TESTE
      nome = "Placa de teste"; return Guid.Empty;
#else
      try {
        g = Usar<Guid?>(h => {
          IntPtr l; Ok(WlanEnumInterfaces(h, IntPtr.Zero, out l));
          try { if (Marshal.ReadInt32(l) == 0) return null; n = Marshal.PtrToStringUni(l + 24); return (Guid)Marshal.PtrToStructure(l + 8, typeof(Guid)); } finally { WlanFreeMemory(l); }
        });
      } catch (DllNotFoundException) { g = null; }
      nome = n; return g;
#endif
    }
    public static bool Ligado(Guid g) {
#if TESTE
      return true;
#else
      return Usar(h => { int t; IntPtr d; if (WlanQueryInterface(h, ref g, 4, IntPtr.Zero, out t, out d, IntPtr.Zero) != 0) return true;
        try { int n = Marshal.ReadInt32(d); for (int i = 0; i < n && i < 64; i++) if (Marshal.ReadInt32(d, 4 + i * 12 + 4) == 2 || Marshal.ReadInt32(d, 4 + i * 12 + 8) == 2) return false; return true; } finally { WlanFreeMemory(d); } });
#endif
    }
    public static void Ligar(Guid g, bool on) {
      Usar(h => {
        int t; IntPtr d; var idx = new List<int>(); Ok(WlanQueryInterface(h, ref g, 4, IntPtr.Zero, out t, out d, IntPtr.Zero));
        try { int n = Marshal.ReadInt32(d); for (int i = 0; i < n && i < 64; i++) idx.Add(Marshal.ReadInt32(d, 4 + i * 12)); } finally { WlanFreeMemory(d); }
        foreach (int i in idx) Ok(WlanSetInterface(h, ref g, 4, 12, new[] { i, on ? 1 : 2, 0 }, IntPtr.Zero)); return 0;
      });
    }
    public static string Atual(Guid g, out int sinal, out int mbps) {
      int s = 0, m = 0; if (!PodeVer) { sinal = mbps = 0;
#if TESTE
        return "Casa_5G";
#else
        return Ativa(g) ? NomeNaCentral(g) : "";
#endif
      }
#if TESTE
      sinal = 82; mbps = 866; return "Casa_5G";
#else
      var nome = Usar(h => { int t; IntPtr d; int q = WlanQueryInterface(h, ref g, 7, IntPtr.Zero, out t, out d, IntPtr.Zero); if (q == 5) return null; if (q != 0) return "";
        try { if (Marshal.ReadInt32(d) != 1) return ""; s = Marshal.ReadInt32(d, 576); m = Marshal.ReadInt32(d, 580) / 1000; return Marshal.PtrToStringUni(d + 8); } finally { WlanFreeMemory(d); } });
      sinal = s; mbps = m; return nome;
#endif
    }
    // Estado da placa, que o Windows informa mesmo com a Localização desligada.
    static bool Ativa(Guid g) { return Usar(h => { IntPtr l; Ok(WlanEnumInterfaces(h, IntPtr.Zero, out l)); try { int n = Marshal.ReadInt32(l); for (int i = 0; i < n; i++) if ((Guid)Marshal.PtrToStructure(l + 8 + i * 532, typeof(Guid)) == g) return Marshal.ReadInt32(l, 8 + i * 532 + 528) == 1; return false; } finally { WlanFreeMemory(l); } }); }
    public static void Procurar(Guid g) {
#if !TESTE
      Usar(h => { WlanScan(h, ref g, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); return 0; });
#endif
    }
    public static List<Rede> Redes(Guid g) {
#if TESTE
      return new List<Rede> { new Rede { Nome = "Casa_5G", Sinal = 90, Segura = true, Conectada = true, Salva = true, Perfil = "Casa_5G", Auth = 7 }, new Rede { Nome = "Oficina", Sinal = 62, Segura = true, Auth = 7, Salva = true, Perfil = "Oficina" }, new Rede { Nome = "Visitantes", Sinal = 40, Auth = 1 }, new Rede { Nome = "Vizinho & Cia <2G>", Sinal = 18, Segura = true, Auth = 9 } };
#else
      return Usar(h => {
        IntPtr l; Ok(WlanGetAvailableNetworkList(h, ref g, 0, IntPtr.Zero, out l)); var d = new Dictionary<string, Rede>();
        try {
          int n = Marshal.ReadInt32(l);
          for (int i = 0; i < n; i++) {
            IntPtr p = l + 8 + i * 628; var r = new Rede(); r.Perfil = Marshal.PtrToStringUni(p);
            int t = Math.Min(32, Marshal.ReadInt32(p, 512)); r.Ssid = new byte[t]; Marshal.Copy(p + 516, r.Ssid, 0, t); r.Nome = Encoding.UTF8.GetString(r.Ssid);
            if (t == 0) continue; r.Sinal = Marshal.ReadInt32(p, 604); r.Segura = Marshal.ReadInt32(p, 608) != 0; r.Auth = Marshal.ReadInt32(p, 612); r.Cifra = Marshal.ReadInt32(p, 616);
            int f = Marshal.ReadInt32(p, 620); r.Conectada = (f & 1) != 0; r.Salva = (f & 2) != 0;
            Rede o; if (!d.TryGetValue(r.Nome, out o)) d[r.Nome] = r;
            else { bool con = o.Conectada || r.Conectada; int s = Math.Max(o.Sinal, r.Sinal); if (r.Salva && !o.Salva) d[r.Nome] = o = r; o.Conectada = con; o.Sinal = s; }
          }
        } finally { WlanFreeMemory(l); }
        var res = new List<Rede>(d.Values); res.Sort((a, b) => a.Conectada != b.Conectada ? (a.Conectada ? -1 : 1) : b.Sinal - a.Sinal); return res;
      });
#endif
    }
    public static List<string> Perfis(Guid g) {
#if TESTE
      return new List<string> { "Casa_5G", "Oficina" };
#else
      return Usar(h => { IntPtr l; Ok(WlanGetProfileList(h, ref g, IntPtr.Zero, out l)); var r = new List<string>(); try { int n = Marshal.ReadInt32(l); for (int i = 0; i < n; i++) r.Add(Marshal.PtrToStringUni(l + 8 + i * 516)); } finally { WlanFreeMemory(l); } return r; });
#endif
    }
    public static string Senha(Guid g, string perfil) {
      return Usar(h => { IntPtr x; int f = 4, a; Ok(WlanGetProfile(h, ref g, perfil, IntPtr.Zero, out x, ref f, out a));
        try { var d = new System.Xml.XmlDocument(); d.LoadXml(Marshal.PtrToStringUni(x)); var k = d.GetElementsByTagName("keyMaterial"); return k.Count == 0 ? "" : k[0].InnerText; } finally { WlanFreeMemory(x); } });
    }
    public static void Esquecer(Guid g, string perfil) { Usar(h => { Ok(WlanDeleteProfile(h, ref g, perfil, IntPtr.Zero)); return 0; }); }
    public static void Desconectar(Guid g) { Usar(h => { Ok(WlanDisconnect(h, ref g, IntPtr.Zero)); return 0; }); }

    public static string MontarPerfil(string nome, byte[] ssid, int auth, int cifra, string senha, bool auto, bool oculta) {
      string a = auth == 9 ? "WPA3SAE" : auth == 10 ? "OWE" : auth == 4 ? "WPAPSK" : auth == 1 ? "open" : "WPA2PSK";
      string c = auth == 1 ? "none" : auth == 4 && cifra == 2 ? "TKIP" : "AES";
      string hex = BitConverter.ToString(ssid).Replace("-", "");
      string chave = senha == null ? "" : "<sharedKey><keyType>passPhrase</keyType><protected>false</protected><keyMaterial>" + SecurityElement.Escape(senha) + "</keyMaterial></sharedKey>";
      return "<?xml version=\"1.0\"?><WLANProfile xmlns=\"http://www.microsoft.com/networking/WLAN/profile/v1\"><name>" + SecurityElement.Escape(nome) + "</name><SSIDConfig><SSID><hex>" + hex + "</hex><name>" + SecurityElement.Escape(nome) + "</name></SSID>" + (oculta ? "<nonBroadcast>true</nonBroadcast>" : "") + "</SSIDConfig><connectionType>ESS</connectionType><connectionMode>" + (auto ? "auto" : "manual") + "</connectionMode><MSM><security><authEncryption><authentication>" + a + "</authentication><encryption>" + c + "</encryption><useOneX>false</useOneX></authEncryption>" + chave + "</security></MSM></WLANProfile>";
    }
    public static void Conectar(Guid g, Rede r, string senha, bool auto, bool oculta = false) {
#if TESTE
      Thread.Sleep(800); if (senha == "errada123") throw new Falha("Não foi possível conectar. Confira a senha."); return;
#else
      bool novo = !r.Salva; string perfil = novo ? r.Nome : r.Perfil;
      Usar(h => {
        if (novo) { int m; int e = WlanSetProfile(h, ref g, 0, MontarPerfil(r.Nome, r.Ssid, r.Auth, r.Cifra, senha, auto, oculta), null, true, IntPtr.Zero, out m); if (e != 0) throw new Falha(m != 0 ? "O Windows não aceitou os dados dessa rede. Confira a senha." : new System.ComponentModel.Win32Exception(e).Message); }
        var p = new PARAMS { modo = 0, perfil = perfil, tipo = 1 }; Ok(WlanConnect(h, ref g, ref p, IntPtr.Zero)); return 0;
      });
      bool ve = PodeVer; for (int i = 0; i < 40; i++) { Thread.Sleep(500); int s, v; var at = ve ? Atual(g, out s, out v) : null; if (at == perfil || at == null && i > 8 && Ativa(g)) return; }
      if (novo) try { Esquecer(g, perfil); } catch { }
      throw new Falha("Não foi possível conectar a \"" + r.Nome + "\"." + (r.Segura ? " Confira a senha." : ""));
#endif
    }
  }
}
