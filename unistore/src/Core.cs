using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Xml;
using Microsoft.Win32;

namespace UniversalStore
{
    public class Resultado
    {
        public int Codigo;
        public string Saida = "";
        public bool Ok { get { return Codigo == 0; } }
    }

    public class Falha : Exception { public Falha(string m) : base(m) { } }

    public static class Res
    {
        public static Stream Abrir(string nome)
        {
            var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(nome);
            if (s == null) throw new Falha("Missing resource: " + nome);
            return s;
        }
        public static string Texto(string nome)
        {
            using (var r = new StreamReader(Abrir(nome), Encoding.UTF8)) return r.ReadToEnd();
        }
    }

    public static class Exec
    {
        public static bool SouAdmin
        {
            get { using (var i = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(i).IsInRole(WindowsBuiltInRole.Administrator); }
        }

        public static string Aspas(string a)
        {
            if (a.Length > 0 && a.IndexOfAny(new[] { ' ', '\t', '"', '&', '|', '<', '>', '^', '(', ')' }) < 0) return a;
            var sb = new StringBuilder("\"");
            int barras = 0;
            foreach (char c in a)
            {
                if (c == '\\') { barras++; continue; }
                if (c == '"') sb.Append('\\', barras * 2 + 1).Append('"');
                else sb.Append('\\', barras).Append(c);
                barras = 0;
            }
            return sb.Append('\\', barras * 2).Append('"').ToString();
        }

        public static string Juntar(IEnumerable<string> args) { return string.Join(" ", args.Select(Aspas).ToArray()); }

        public static string PathAtual()
        {
            var partes = new List<string>();
            foreach (var alvo in new[] { EnvironmentVariableTarget.Machine, EnvironmentVariableTarget.User, EnvironmentVariableTarget.Process })
            {
                var v = Environment.GetEnvironmentVariable("Path", alvo);
                if (v == null) continue;
                foreach (var p in v.Split(';'))
                {
                    var x = Environment.ExpandEnvironmentVariables(p.Trim());
                    if (x.Length > 0 && !partes.Contains(x, StringComparer.OrdinalIgnoreCase)) partes.Add(x);
                }
            }
            return string.Join(";", partes.ToArray());
        }

        public static Task<Resultado> Rodar(string exe, string args, Encoding enc, Action<string> linha, int limiteSeg, IDictionary<string, string> env = null)
        {
            return Task.Run(() => RodarSinc(exe, args, enc, linha, limiteSeg, env));
        }

        public static Resultado RodarSinc(string exe, string args, Encoding enc, Action<string> linha, int limiteSeg, IDictionary<string, string> env)
        {
            var psi = new ProcessStartInfo(exe, args)
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
                StandardOutputEncoding = enc ?? Encoding.UTF8, StandardErrorEncoding = enc ?? Encoding.UTF8
            };
            psi.EnvironmentVariables["Path"] = PathAtual();
            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            psi.EnvironmentVariables["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
            psi.EnvironmentVariables["DOTNET_NOLOGO"] = "1";
            psi.EnvironmentVariables["NO_COLOR"] = "1";
            if (env != null) foreach (var kv in env) psi.EnvironmentVariables[kv.Key] = kv.Value;

            using (var p = new Process { StartInfo = psi })
            {
                try { p.Start(); }
                catch (System.ComponentModel.Win32Exception ex) { return new Resultado { Codigo = -1, Saida = exe + ": " + ex.Message }; }
                try { p.StandardInput.Close(); } catch { }
                var sb = new StringBuilder();
                var t1 = Ler(p.StandardOutput, sb, linha);
                var t2 = Ler(p.StandardError, sb, linha);
                bool fim = limiteSeg <= 0 ? Esperar(p) : p.WaitForExit(limiteSeg * 1000);
                if (!fim)
                {
                    try { p.Kill(); } catch { }
                    return new Resultado { Codigo = -2, Saida = T.G("e_timeout") };
                }
                Task.WaitAll(new[] { t1, t2 }, 5000);
                lock (sb) return new Resultado { Codigo = p.ExitCode, Saida = sb.ToString() };
            }
        }

        static bool Esperar(Process p) { p.WaitForExit(int.MaxValue); return true; }

        static Task Ler(StreamReader r, StringBuilder sb, Action<string> linha)
        {
            return Task.Factory.StartNew(() =>
            {
                try
                {
                    var atual = new StringBuilder();
                    var buf = new char[2048];
                    int n;
                    while ((n = r.Read(buf, 0, buf.Length)) > 0)
                    {
                        lock (sb) sb.Append(buf, 0, n);
                        if (linha == null) continue;
                        for (int i = 0; i < n; i++)
                        {
                            if (buf[i] == '\n' || buf[i] == '\r') { Emitir(atual, linha); }
                            else atual.Append(buf[i]);
                        }
                    }
                    if (linha != null) Emitir(atual, linha);
                }
                catch { }
            }, TaskCreationOptions.LongRunning);
        }

        static readonly Regex Ansi = new Regex(@"\x1B\[[0-9;?]*[A-Za-z]");

        static void Emitir(StringBuilder atual, Action<string> linha)
        {
            var t = Ansi.Replace(atual.ToString(), "").Trim();
            atual.Length = 0;
            if (t.Length < 2 || t.IndexOf('█') >= 0 || t.IndexOf('▒') >= 0) return;
            linha(t);
        }

        public static Task<Resultado> RodarAdmin(string exe, string args, Encoding enc, Action<string> linha)
        {
            if (SouAdmin) return Rodar(exe, args, enc, linha, 0);
            return Task.Run(() =>
            {
                var log = Path.Combine(Path.GetTempPath(), "us_" + Guid.NewGuid().ToString("N") + ".log");
                File.WriteAllText(log, "");
                try
                {
                    var pedido = Convert.ToBase64String(Encoding.UTF8.GetBytes(string.Join("\n", new[] { exe, args, (enc ?? Encoding.UTF8).CodePage.ToString(), log })));
                    var psi = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "/elevado " + pedido) { UseShellExecute = true, Verb = "runas" };
                    Process p;
                    try { p = Process.Start(psi); }
                    catch (System.ComponentModel.Win32Exception) { return new Resultado { Codigo = 1223, Saida = T.G("e_uac") }; }
                    long pos = 0;
                    var resto = "";
                    while (true)
                    {
                        bool saiu = p.WaitForExit(300);
                        using (var fs = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        {
                            fs.Position = pos;
                            var b = new byte[fs.Length - pos];
                            int n = fs.Read(b, 0, b.Length), ult = Array.LastIndexOf(b, (byte)10);
                            if (ult >= 0)
                            {
                                foreach (var l in Encoding.UTF8.GetString(b, 0, ult).Split('\n')) if (linha != null && l.Trim().Length > 0) linha(l.Trim());
                                pos += ult + 1;
                            }
                        }
                        if (saiu) break;
                    }
                    return new Resultado { Codigo = p.ExitCode, Saida = resto + File.ReadAllText(log, Encoding.UTF8) };
                }
                finally { try { File.Delete(log); } catch { } }
            });
        }

        public static int ModoElevado(string pedido)
        {
            var c = Encoding.UTF8.GetString(Convert.FromBase64String(pedido)).Split('\n');
            using (var fs = new FileStream(c[3], FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
            using (var w = new StreamWriter(fs, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" })
            {
                var r = RodarSinc(c[0], c[1], Encoding.GetEncoding(int.Parse(c[2])), l => { lock (w) w.WriteLine(l); }, 0, null);
                if (r.Codigo == -1) w.WriteLine(r.Saida);
                return r.Codigo;
            }
        }

        public static string PowerShell
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe"); }
        }

        public static async Task<Resultado> Script(string nome, bool admin, Action<string> linha, int limiteSeg, IDictionary<string, string> env = null)
        {
            var arq = Path.Combine(Path.GetTempPath(), "us_" + nome + "_" + Guid.NewGuid().ToString("N") + ".ps1");
            var vars = env == null ? "" : string.Concat(env.Select(kv => "$env:" + kv.Key + " = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('" + Convert.ToBase64String(Encoding.UTF8.GetBytes(kv.Value)) + "'))\r\n").ToArray());
            var corpo = vars + T.ParaScript() + Res.Texto("scripts.comum.ps1") + "\r\ntry {\r\n" + Res.Texto("scripts." + nome + ".ps1")
                + "\r\n} catch { Write-Host ('ERRO: ' + $_.Exception.Message); exit 1 }\r\nexit 0\r\n";
            File.WriteAllText(arq, corpo, new UTF8Encoding(true));
            try
            {
                var args = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File " + Aspas(arq);
                return admin ? await RodarAdmin(PowerShell, args, Encoding.UTF8, linha) : await Rodar(PowerShell, args, Encoding.UTF8, linha, limiteSeg, env);
            }
            finally { try { File.Delete(arq); } catch { } }
        }

        public static string Achar(string exe, params string[] lugares)
        {
            foreach (var l in lugares)
            {
                var x = Environment.ExpandEnvironmentVariables(l);
                try
                {
                    if (x.IndexOf('*') < 0) { if (File.Exists(x)) return x; continue; }
                    var partes = x.Split('\\');
                    int k = Array.FindIndex(partes, s => s.IndexOf('*') >= 0);
                    var raiz = string.Join("\\", partes.Take(k).ToArray());
                    var fim = string.Join("\\", partes.Skip(k + 1).ToArray());
                    if (!Directory.Exists(raiz)) continue;
                    foreach (var d in Directory.GetDirectories(raiz, partes[k]).OrderByDescending(s => s))
                        if (File.Exists(Path.Combine(d, fim))) return Path.Combine(d, fim);
                }
                catch { }
            }
            foreach (var d in PathAtual().Split(';'))
            {
                try
                {
                    var f = Path.Combine(d, exe);
                    if (exe.StartsWith("python") && d.IndexOf("WindowsApps", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    if (File.Exists(f)) return f;
                }
                catch { }
            }
            return null;
        }
    }

    public static class Web
    {
        static Web()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            ServicePointManager.DefaultConnectionLimit = 12;
        }

        public static Task<string> Baixar(string url)
        {
            return Task.Run(() =>
            {
#if TESTE
                var fix = Environment.GetEnvironmentVariable("US_FIX");
                if (fix != null) { var f = Path.Combine(fix, new Uri(url).Host + ".txt"); return File.Exists(f) ? File.ReadAllText(f) : null; }
#endif
                var r = (HttpWebRequest)WebRequest.Create(url);
                r.UserAgent = "UniversalStore/1.0";
                r.Timeout = 20000;
                r.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                try
                {
                    using (var resp = r.GetResponse())
                    using (var s = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) return s.ReadToEnd();
                }
                catch (WebException ex)
                {
                    var h = ex.Response as HttpWebResponse;
                    if (h != null && h.StatusCode == HttpStatusCode.NotFound) return null;
                    throw new Falha(T.G("s_noresp"));
                }
            });
        }

        public static object Json(string t)
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 200 }.DeserializeObject(t);
        }

        public static object Campo(object o, params string[] caminho)
        {
            foreach (var c in caminho)
            {
                var d = o as IDictionary<string, object>;
                if (d == null || !d.TryGetValue(c, out o)) return null;
            }
            return o;
        }

        public static string Str(object o, params string[] caminho) { var v = Campo(o, caminho); return v == null ? "" : Convert.ToString(v, CultureInfo.InvariantCulture); }
        public static IEnumerable<object> Lista(object o, params string[] caminho) { var e = Campo(o, caminho) as IEnumerable; return e == null || e is string ? new object[0] : e.Cast<object>(); }
    }

    public static class Tabela
    {
        public static List<string[]> Ler(string saida, out string[] cabecalho)
        {
            cabecalho = null;
            var res = new List<string[]>();
            var linhas = saida.Split('\n').Select(l => { l = l.TrimEnd('\r', ' '); int i = l.LastIndexOf('\r'); return i >= 0 ? l.Substring(i + 1) : l; }).ToArray();
            int[] ini = null;
            string anterior = "";
            foreach (var l in linhas)
            {
                if (l.Length >= 10 && l.All(c => c == '-'))
                {
                    var m = Regex.Matches(anterior, @"\S+").Cast<Match>().ToArray();
                    ini = m.Select(x => Largura(anterior.Substring(0, x.Index))).ToArray();
                    if (cabecalho == null) cabecalho = m.Select(x => x.Value).ToArray();
                    else if (m.Length != cabecalho.Length) ini = null;
                    anterior = "";
                    continue;
                }
                anterior = l;
                if (ini == null) continue;
                if (l.Trim().Length == 0) { ini = null; continue; }
                var c2 = Cortar(l, ini);
                if (c2 != null) res.Add(c2);
            }
            var cab = cabecalho;
            if (cab != null) res.RemoveAll(r => r.SequenceEqual(cab));
            return res;
        }

        static string[] Cortar(string l, int[] ini)
        {
            var campos = new StringBuilder[ini.Length];
            for (int i = 0; i < ini.Length; i++) campos[i] = new StringBuilder();
            int col = 0, k = 0;
            for (int i = 0; i < l.Length; i++)
            {
                while (k + 1 < ini.Length && col >= ini[k + 1])
                {
                    if (i > 0 && l[i - 1] != ' ') return null;
                    k++;
                }
                campos[k].Append(l[i]);
                col += Larg(l, i);
            }
            var r = campos.Select(s => s.ToString().Trim()).ToArray();
            return r.Length < 2 || r[1].Length == 0 ? null : r;
        }

        static int Largura(string s) { int n = 0; for (int i = 0; i < s.Length; i++) n += Larg(s, i); return n; }

        static int Larg(string s, int i)
        {
            char c = s[i];
            if (char.IsLowSurrogate(c)) return 0;
            if (char.IsHighSurrogate(c)) return 2;
            var cat = char.GetUnicodeCategory(c);
            if (cat == UnicodeCategory.NonSpacingMark || cat == UnicodeCategory.EnclosingMark || cat == UnicodeCategory.Format) return 0;
            return (c >= 0x1100 && c <= 0x115F) || (c >= 0x2E80 && c <= 0xA4CF) || (c >= 0xAC00 && c <= 0xD7A3) || (c >= 0xF900 && c <= 0xFAFF)
                || (c >= 0xFE30 && c <= 0xFE6F) || (c >= 0xFF00 && c <= 0xFF60) || (c >= 0xFFE0 && c <= 0xFFE6) ? 2 : 1;
        }
    }

    public static class Sistema
    {
        public static int Build { get { int b; int.TryParse(Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", "0")), out b); return b; } }
        public static string Nome
        {
            get
            {
                const string k = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion";
                var n = Convert.ToString(Registry.GetValue(k, "ProductName", "Windows"));
                if (Build >= 22000) n = n.Replace("Windows 10", "Windows 11");
                return n + " " + Convert.ToString(Registry.GetValue(k, "DisplayVersion", ""));
            }
        }
        public static int NetRelease { get { return Convert.ToInt32(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full", "Release", 0) ?? 0); } }

        public static string VersaoRegistrada(string nome)
        {
            foreach (var hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
                foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
                    try
                    {
                        using (var b = RegistryKey.OpenBaseKey(hive, view))
                        using (var k = b.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"))
                        {
                            if (k == null) continue;
                            foreach (var s in k.GetSubKeyNames())
                                using (var x = k.OpenSubKey(s))
                                {
                                    var d = x == null ? "" : Convert.ToString(x.GetValue("DisplayName"));
                                    if (d.StartsWith(nome, StringComparison.OrdinalIgnoreCase)) return Convert.ToString(x.GetValue("DisplayVersion", "?"));
                                }
                        }
                    }
                    catch { }
            return null;
        }
    }
}
