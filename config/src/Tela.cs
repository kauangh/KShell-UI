using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Config {
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
  struct DEVMODE {
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dispositivo; public ushort v1, v2, tam, extra; public uint campos; public int x, y; public uint orientacao, saida; public short c, d, yr, tt, col;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string forma; public ushort lp; public uint bits, larg, alt, flags, hz, i1, i2, i3, i4, r1, r2, p1, p2;
  }
  static class Tela {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettings(string d, int m, ref DEVMODE v);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettings(ref DEVMODE v, int f);
    [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(int f, out int p, out int m);
    [DllImport("user32.dll")] static extern int QueryDisplayConfig(int f, ref int np, byte[] p, ref int nm, byte[] m, IntPtr t);
    [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(byte[] b);
    [DllImport("user32.dll")] static extern int DisplayConfigSetDeviceInfo(byte[] b);
    static DEVMODE Novo() { var d = new DEVMODE(); d.tam = (ushort)Marshal.SizeOf(d); return d; }
    public static DEVMODE Atual() { var d = Novo(); EnumDisplaySettings(null, -1, ref d); return d; }
    // Jogos trocam a resolução só por um tempo: a atual fica diferente da que está gravada no Windows.
    public static bool Temporaria { get {
#if TESTE
      if (System.IO.File.Exists(@"C:\jogo.txt")) return true;
#endif
      try { var g = Novo(); if (!EnumDisplaySettings(null, -2, ref g) || g.larg == 0) return false; var a = Atual(); return a.larg != g.larg || a.alt != g.alt; } catch { return false; } } }
    public static List<DEVMODE> Modos() { var l = new List<DEVMODE>(); var d = Novo(); for (int i = 0; EnumDisplaySettings(null, i, ref d); i++) { if (d.bits == 32 && d.larg >= 800) l.Add(d); d = Novo(); } return l; }
    public static void Mudar(DEVMODE d) {
      d.campos = 0x80000 | 0x100000 | 0x400000 | 0x80; int r = ChangeDisplaySettings(ref d, 2); if (r != 0) throw new Falha("Esse modo de vídeo não é aceito pelo monitor.");
      r = ChangeDisplaySettings(ref d, 1); if (r != 0) throw new Falha("O Windows não aplicou a mudança (código " + r + ").");
    }
    static readonly int[] Escalas = { 100, 125, 150, 175, 200, 225, 250, 300, 350, 400, 450, 500 };
    static byte[] Cabecalho(int tipo, int tam) {
      int np, nm; if (GetDisplayConfigBufferSizes(2, out np, out nm) != 0 || np == 0) return null; var p = new byte[np * 72]; var m = new byte[nm * 64]; if (QueryDisplayConfig(2, ref np, p, ref nm, m, IntPtr.Zero) != 0) return null;
      var b = new byte[tam]; BitConverter.GetBytes(tipo).CopyTo(b, 0); BitConverter.GetBytes(tam).CopyTo(b, 4); Array.Copy(p, 0, b, 8, 12); return b;
    }
    public static bool Escala(out List<int> opcoes, out int atual, out int recomendada) {
      opcoes = new List<int>(); atual = recomendada = 0; var b = Cabecalho(-3, 32); if (b == null || DisplayConfigGetDeviceInfo(b) != 0) return false;
      int min = BitConverter.ToInt32(b, 20), cur = BitConverter.ToInt32(b, 24), max = BitConverter.ToInt32(b, 28), rec = Math.Abs(min); if (rec + max >= Escalas.Length || rec + cur < 0 || rec + cur >= Escalas.Length) return false;
      for (int i = 0; i <= rec + max; i++) opcoes.Add(Escalas[i]); recomendada = rec; atual = rec + cur; return true;
    }
    public static void DefinirEscala(int relativo) { var b = Cabecalho(-4, 24); if (b == null) throw new Falha("Monitor não encontrado."); BitConverter.GetBytes(relativo).CopyTo(b, 20); if (DisplayConfigSetDeviceInfo(b) != 0) throw new Falha("O Windows não aplicou a escala."); }
    public static int Brilho() { foreach (var d in Wmi.Ler("SELECT CurrentBrightness FROM WmiMonitorBrightness WHERE Active=TRUE", @"root\wmi")) return Convert.ToInt32(d["CurrentBrightness"]); return -1; }
    public static void Brilho(int v) { foreach (var d in Wmi.Ler("SELECT * FROM WmiMonitorBrightnessMethods WHERE Active=TRUE", @"root\wmi")) Wmi.Chamar((string)d["__PATH"], "WmiSetBrightness", (uint)0, (byte)v); }
  }
  static class Energia {
    [DllImport("powrprof.dll")] static extern int PowerGetActiveScheme(IntPtr r, out IntPtr g);
    [DllImport("powrprof.dll")] static extern int PowerSetActiveScheme(IntPtr r, ref Guid g);
    [DllImport("powrprof.dll")] static extern int PowerReadACValueIndex(IntPtr r, ref Guid s, ref Guid b, ref Guid c, out int v);
    [DllImport("powrprof.dll")] static extern int PowerReadDCValueIndex(IntPtr r, ref Guid s, ref Guid b, ref Guid c, out int v);
    [DllImport("powrprof.dll")] static extern int PowerWriteACValueIndex(IntPtr r, ref Guid s, ref Guid b, ref Guid c, int v);
    [DllImport("powrprof.dll")] static extern int PowerWriteDCValueIndex(IntPtr r, ref Guid s, ref Guid b, ref Guid c, int v);
    [DllImport("powrprof.dll")] static extern int PowerEnumerate(IntPtr r, IntPtr s, IntPtr b, int f, int i, ref Guid g, ref int t);
    [DllImport("powrprof.dll")] static extern int PowerReadFriendlyName(IntPtr r, ref Guid s, IntPtr b, IntPtr c, byte[] o, ref int t);
    [DllImport("powrprof.dll")] static extern int PowerSetActiveOverlayScheme(Guid g);
    [DllImport("powrprof.dll")] static extern int PowerGetEffectiveOverlayScheme(out Guid g);
    [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);
    [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out ESTADO s);
    [StructLayout(LayoutKind.Sequential)] public struct ESTADO { public byte tomada, bateria, pct, economia; public int resta, total; }
    public static readonly Guid Video = new Guid("7516b95f-f776-4464-8c53-06167f40cc99"), Desligar = new Guid("3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e"), Sono = new Guid("238C9FA8-0AAD-41ED-83F4-97BE242C8F20"), Suspender = new Guid("29f6c1db-86da-48c5-9fdb-f2b67b1f44da"), Hibernar = new Guid("9d7815a6-7ee4-497e-8888-515a05f02364"),
      Botoes = new Guid("4f971e89-eebd-4455-a8de-9e59040e7347"), BotaoLiga = new Guid("7648efa3-dd9c-4e3e-b566-50f929386280"), Tampa = new Guid("5ca83367-6e45-459f-a27b-476b1d01c936"), Economia = new Guid("de830923-a562-41af-a086-e3a2c6bad2da"), Limite = new Guid("e69653ca-cf7f-4f05-aa73-cb833fa90ad4");
    public static ESTADO Estado() { ESTADO e; GetSystemPowerStatus(out e); return e; }
    public static Guid Ativo() { IntPtr p; if (PowerGetActiveScheme(IntPtr.Zero, out p) != 0) return Guid.Empty; var g = (Guid)Marshal.PtrToStructure(p, typeof(Guid)); LocalFree(p); return g; }
    public static void Ativar(Guid g) { if (PowerSetActiveScheme(IntPtr.Zero, ref g) != 0) throw new Falha("O Windows não trocou o plano."); }
    public static int Ler(Guid b, Guid c, bool ac) { var s = Ativo(); int v; return (ac ? PowerReadACValueIndex(IntPtr.Zero, ref s, ref b, ref c, out v) : PowerReadDCValueIndex(IntPtr.Zero, ref s, ref b, ref c, out v)) == 0 ? v : -1; }
    public static void Gravar(Guid b, Guid c, bool ac, int v) { var s = Ativo(); int r = ac ? PowerWriteACValueIndex(IntPtr.Zero, ref s, ref b, ref c, v) : PowerWriteDCValueIndex(IntPtr.Zero, ref s, ref b, ref c, v); if (r != 0) throw new Falha("O Windows recusou a alteração (código " + r + ")."); Ativar(s); }
    public static List<KeyValuePair<Guid, string>> Planos() { var l = new List<KeyValuePair<Guid, string>>(); for (int i = 0; i < 40; i++) { var g = Guid.Empty; int t = 16; if (PowerEnumerate(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 16, i, ref g, ref t) != 0) break; var b = new byte[1024]; int n = b.Length; string s = PowerReadFriendlyName(IntPtr.Zero, ref g, IntPtr.Zero, IntPtr.Zero, b, ref n) == 0 ? System.Text.Encoding.Unicode.GetString(b, 0, n).TrimEnd('\0') : g.ToString(); l.Add(new KeyValuePair<Guid, string>(g, s)); } return l; }
    public static readonly Guid[] Modos = { new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a"), Guid.Empty, new Guid("ded574b5-45a0-4f42-8737-46345c09c238") };
    public static int Modo() { try { Guid g; if (PowerGetEffectiveOverlayScheme(out g) != 0) return -1; return Array.IndexOf(Modos, g); } catch { return -1; } }
    public static void Modo(int i) { if (PowerSetActiveOverlayScheme(Modos[i]) != 0) throw new Falha("O modo de energia só pode ser trocado com o plano Equilibrado."); }
  }
}
