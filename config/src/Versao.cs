using System;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Config {
  // Atualizações: lê um arquivo de três linhas no repositório e compara com a versão instalada.
  static class Versao {
    public const string Atual = "3.1.3";
    // Só instala o que estiver assinado com este certificado (assinatura/cert.cer). Quem fizer a própria versão troca aqui também.
    const string Digital = "DD125DF96960395B228386601C19E7D55C89F56D735F567BCBE99DAB4EED815B";
    const string Base = "https://raw.githubusercontent.com/kauangh/KShell-UI/main/downloads/";
    static string Raiz { get {
#if TESTE
      try { return File.ReadAllText(@"C:\atualiza.txt").Trim(); } catch { }
#endif
      return Base; } }
    public class Nova { public string Numero, Arquivo, Sha; }
    static HttpWebResponse Pedir(string n) { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; var r = (HttpWebRequest)WebRequest.Create(Raiz + n); r.UserAgent = "KShellUI"; r.Timeout = r.ReadWriteTimeout = 15000; return (HttpWebResponse)r.GetResponse(); }
    static string Campo(string t, string n) { var m = Regex.Match(t, "^" + n + "=(\\S+)", RegexOptions.Multiline); return m.Success ? m.Groups[1].Value : ""; }
    // Volta null quando já está na mais nova. Sem internet, dá erro de rede.
    public static Nova Buscar() {
      string t; using (var r = Pedir("versao.txt")) using (var s = new StreamReader(r.GetResponseStream())) { var b = new char[2000]; int n = s.ReadBlock(b, 0, b.Length); t = new string(b, 0, n); }
      var v = new Nova { Numero = Campo(t, "versao"), Arquivo = Campo(t, "arquivo"), Sha = Campo(t, "sha256") }; Version a; if (!Version.TryParse(v.Numero, out a) || !Regex.IsMatch(v.Arquivo, @"^KShell-UI-Setup-[0-9.]+\.exe$") || v.Sha.Length != 64) throw new InvalidDataException("versao.txt"); return a > new Version(Atual) ? v : null;
    }
    // Pasta que só administradores alteram, para ninguém trocar o arquivo entre a conferência e a instalação.
    static string Pasta { get { return Casca.Admin ? Path.Combine(Casca.Dir, "Atualizacao") : Path.Combine(Path.GetTempPath(), "KShellAtualizacao"); } }
    public static void Limpar() { try { if (Directory.Exists(Pasta)) Directory.Delete(Pasta, true); } catch { } }
    public static string Baixar(Nova v, Action<double> andou, Func<bool> parou) {
      Limpar(); Directory.CreateDirectory(Pasta); string f = Path.Combine(Pasta, v.Arquivo); string sha;
      using (var r = Pedir(v.Arquivo)) using (var e = r.GetResponseStream()) using (var d = File.Create(f)) using (var h = SHA256.Create()) { var b = new byte[65536]; long t = 0; int n; while ((n = e.Read(b, 0, b.Length)) > 0) { if (parou()) return null; d.Write(b, 0, n); h.TransformBlock(b, 0, n, null, 0); t += n; if (r.ContentLength > 0) andou(t / (double)r.ContentLength); if (t > 200000000) throw new InvalidDataException("tamanho"); } h.TransformFinalBlock(b, 0, 0); sha = BitConverter.ToString(h.Hash).Replace("-", ""); }
      if (!sha.Equals(v.Sha, StringComparison.OrdinalIgnoreCase) || !Assinado(f)) { Limpar(); throw new Falha("O arquivo baixado não é o original e foi apagado."); } return f;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct ARQ { public int t; public string f; public IntPtr h, g; }
    [StructLayout(LayoutKind.Sequential)] struct CONFIA { public int t; public IntPtr a, b; public int ui, revoga, tipo; public IntPtr arq; public int acao; public IntPtr estado, url; public int op, uso; public IntPtr s; }
    [DllImport("wintrust.dll")] static extern int WinVerifyTrust(IntPtr h, ref Guid g, ref CONFIA c);
    // Primeiro o Windows confere se o arquivo não foi alterado depois de assinado; depois, se quem assinou é o mesmo de sempre.
    static bool Assinado(string f) {
      var a = new ARQ { f = f }; a.t = Marshal.SizeOf(a); var p = Marshal.AllocHGlobal(a.t); Marshal.StructureToPtr(a, p, false);
      try { var c = new CONFIA { ui = 2, tipo = 1, arq = p, op = 0x1010 }; c.t = Marshal.SizeOf(c); var g = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE"); int r = WinVerifyTrust(IntPtr.Zero, ref g, ref c); if (r != 0 && r != unchecked((int)0x800B0109)) return false; }
      finally { Marshal.DestroyStructure(p, typeof(ARQ)); Marshal.FreeHGlobal(p); }
      using (var x = new System.Security.Cryptography.X509Certificates.X509Certificate2(System.Security.Cryptography.X509Certificates.X509Certificate.CreateFromSignedFile(f))) using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(x.RawData)).Replace("-", "") == Digital;
    }
  }
}
