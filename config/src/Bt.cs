using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Config {
  class Aparelho { public string Nome = "", IdLE; public ulong Endereco; public uint Classe; public bool Conectado, Pareado; }

  static class Bt {
    const string D = "bthprops.cpl";
    [DllImport(D, SetLastError = true)] static extern IntPtr BluetoothFindFirstRadio(ref int p, out IntPtr h);
    [DllImport(D)] static extern bool BluetoothFindRadioClose(IntPtr f);
    [DllImport(D)] static extern bool BluetoothIsDiscoverable(IntPtr h);
    [DllImport(D)] static extern bool BluetoothEnableDiscovery(IntPtr h, bool e);
    [DllImport(D, SetLastError = true)] static extern IntPtr BluetoothFindFirstDevice(ref BUSCA p, ref INFO d);
    [DllImport(D, SetLastError = true)] static extern bool BluetoothFindNextDevice(IntPtr f, ref INFO d);
    [DllImport(D)] static extern bool BluetoothFindDeviceClose(IntPtr f);
    [DllImport(D)] static extern int BluetoothRemoveDevice(ref ulong a);
    [DllImport(D)] static extern int BluetoothGetDeviceInfo(IntPtr h, ref INFO d);
    delegate bool Retorno(IntPtr ctx, IntPtr p);
    [DllImport(D)] static extern int BluetoothRegisterForAuthenticationEx(ref INFO d, out IntPtr h, Retorno r, IntPtr c);
    [DllImport(D)] static extern bool BluetoothUnregisterAuthentication(IntPtr h);
    [DllImport(D)] static extern int BluetoothAuthenticateDeviceEx(IntPtr w, IntPtr r, ref INFO d, IntPtr o, int req);
    [DllImport(D)] static extern int BluetoothSendAuthenticationResponseEx(IntPtr r, byte[] b);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

    [StructLayout(LayoutKind.Sequential)] struct BUSCA { public int t; public int autenticados, lembrados, desconhecidos, conectados, consultar; public byte tempo; public IntPtr radio; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct INFO { public int t; public ulong end; public uint classe; public int conectado, lembrado, autenticado; public long a1, a2, b1, b2; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)] public string nome; }
    public static string Tamanhos { get { return Marshal.SizeOf(typeof(INFO)) + "," + Marshal.OffsetOf(typeof(INFO), "nome") + "," + Marshal.SizeOf(typeof(BUSCA)) + "," + Marshal.OffsetOf(typeof(BUSCA), "radio"); } }

    static IntPtr Radio() { int t = 4; IntPtr h; var f = BluetoothFindFirstRadio(ref t, out h); if (f == IntPtr.Zero) return IntPtr.Zero; BluetoothFindRadioClose(f); return h; }

    public static bool? Ligado() {
#if TESTE
      return true;
#else
      try { return WinRt.RadioLigado(3); }
      catch { try { var h = Radio(); if (h == IntPtr.Zero) return null; CloseHandle(h); return true; } catch { return null; } }
#endif
    }
    public static void Ligar(bool on) { WinRt.LigarRadio(3, on); }

    public static List<Aparelho> Listar(bool procurar) {
#if TESTE
      var fk = new List<Aparelho> { new Aparelho { Nome = "Fone JBL", Classe = 0x240404, Conectado = true, Pareado = true, Endereco = 1 }, new Aparelho { Nome = "Mouse MX", IdLE = "x", Pareado = true }, new Aparelho { Nome = "Galaxy de Teste", Classe = 0x5A020C, Pareado = true, Endereco = 2 } };
      if (procurar) { System.Threading.Thread.Sleep(900); fk.Add(new Aparelho { Nome = "Caixa de som", Classe = 0x240414, Endereco = 3 }); } return fk;
#else
      var l = new List<Aparelho>(); var h = Radio();
      if (h != IntPtr.Zero) try {
          var b = new BUSCA { autenticados = 1, lembrados = 1, conectados = 1, desconhecidos = procurar ? 1 : 0, consultar = procurar ? 1 : 0, tempo = 6, radio = h }; b.t = Marshal.SizeOf(b);
          var d = new INFO(); d.t = Marshal.SizeOf(d); var f = BluetoothFindFirstDevice(ref b, ref d);
          if (f != IntPtr.Zero) { do { if (d.autenticado != 0 || procurar) l.Add(new Aparelho { Nome = string.IsNullOrEmpty(d.nome) ? "Dispositivo sem nome" : d.nome, Endereco = d.end, Classe = d.classe, Conectado = d.conectado != 0, Pareado = d.autenticado != 0 }); d = new INFO(); d.t = Marshal.SizeOf(d); } while (BluetoothFindNextDevice(f, ref d)); BluetoothFindDeviceClose(f); }
        } finally { CloseHandle(h); }
      try { foreach (var i in WinRt.BluetoothLE()) if (!l.Exists(x => x.Nome == i.Nome)) l.Add(new Aparelho { Nome = string.IsNullOrEmpty(i.Nome) ? "Dispositivo sem nome" : i.Nome, IdLE = i.Id, Conectado = i.Conectado, Pareado = true }); } catch { }
      l.Sort((x, y) => x.Conectado != y.Conectado ? (x.Conectado ? -1 : 1) : string.Compare(x.Nome, y.Nome, StringComparison.CurrentCultureIgnoreCase)); return l;
#endif
    }
    public static bool Visivel { get { var h = Radio(); if (h == IntPtr.Zero) return false; try { return BluetoothIsDiscoverable(h); } finally { CloseHandle(h); } }
      set { var h = Radio(); if (h == IntPtr.Zero) throw new Falha("Ligue o Bluetooth primeiro."); try { if (!BluetoothEnableDiscovery(h, value)) throw new Falha("O Windows recusou a alteração."); } finally { CloseHandle(h); } } }

    public static void Remover(Aparelho a) {
      if (a.IdLE != null) { WinRt.DesparearLE(a.IdLE); return; }
      ulong e = a.Endereco; int r = BluetoothRemoveDevice(ref e); if (r != 0) throw new Falha("Não foi possível remover (código " + r + ").");
    }
    // perguntar recebe o código e se é preciso confirmar; roda fora da thread da janela.
    public static void Parear(Aparelho a, IntPtr janela, Func<string, bool, bool> perguntar) {
#if TESTE
      if (!perguntar("123456", true)) throw new Falha("Pareamento cancelado."); return;
#else
      var h = Radio(); if (h == IntPtr.Zero) throw new Falha("Ligue o Bluetooth primeiro.");
      try {
        var d = new INFO { end = a.Endereco }; d.t = Marshal.SizeOf(d); BluetoothGetDeviceInfo(h, ref d);
        Retorno cb = (c, p) => {
          try {
            int metodo = Marshal.ReadInt32(p, 560), num = Marshal.ReadInt32(p, 572); bool ok = true;
            var r = new byte[48]; BitConverter.GetBytes(Marshal.ReadInt64(p, 8)).CopyTo(r, 0); BitConverter.GetBytes(metodo).CopyTo(r, 8);
            if (metodo == 3) ok = perguntar(num.ToString("000000"), true);
            else if (metodo == 4) perguntar(num.ToString("000000"), false);
            else if (metodo == 1) { var pin = System.Text.Encoding.ASCII.GetBytes("0000"); pin.CopyTo(r, 12); r[28] = 4; }
            else if (metodo == 5) ok = false;
            if (metodo == 3 || metodo == 4) BitConverter.GetBytes(num).CopyTo(r, 12);
            r[44] = (byte)(ok ? 0 : 1); BluetoothSendAuthenticationResponseEx(h, r);
          } catch { } return true;
        };
        IntPtr reg; int e = BluetoothRegisterForAuthenticationEx(ref d, out reg, cb, IntPtr.Zero); if (e != 0) throw new Falha("Não foi possível iniciar o pareamento (código " + e + ").");
        try { e = BluetoothAuthenticateDeviceEx(janela, h, ref d, IntPtr.Zero, 4); } finally { BluetoothUnregisterAuthentication(reg); GC.KeepAlive(cb); }
        if (e != 0 && e != 259) throw new Falha("O pareamento não foi concluído. Coloque o aparelho em modo de pareamento e tente de novo (código " + e + ").");
      } finally { CloseHandle(h); }
#endif
    }
    public static string Tipo(Aparelho a) {
      if (a.IdLE != null) return "Bluetooth LE"; uint m = (a.Classe >> 8) & 31, s = (a.Classe >> 2) & 63;
      return m == 1 ? "Computador" : m == 2 ? "Telefone" : m == 4 ? (s == 5 || s == 7 ? "Alto-falante" : "Áudio") : m == 5 ? "Teclado ou mouse" : m == 6 ? "Imagem" : "Outro dispositivo";
    }
    public static string Icone(Aparelho a) { uint m = (a.Classe >> 8) & 31, s = (a.Classe >> 2) & 63; return a.IdLE != null ? "E702" : m == 1 ? "E977" : m == 2 ? "E8EA" : m == 4 ? (s == 5 || s == 7 ? "E7F5" : "E95B") : m == 5 ? "E765" : m == 6 ? "E749" : "E702"; }
  }
}
