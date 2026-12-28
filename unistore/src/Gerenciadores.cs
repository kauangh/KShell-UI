using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml;

namespace UniversalStore
{
    public class Pacote
    {
        public string Nome, Id, Versao = "", Nova = "", Metodo, Descricao = "";
        public string Chave { get { return Metodo + "|" + Id.ToLowerInvariant(); } }
    }

    public class Gerenciador
    {
        public string Id, Nome, Comando, Site, Script;
        public string Descricao { get { return T.G("m_" + Id); } }
        public string[] Precisa = new string[0];
        public bool Admin, Pesquisa, Lista, SoSite;
        public int Peso;
        public string Exe, Versao;
        public bool Instalado { get { return Versao != null; } }
    }

    public static class Ger
    {
        public static readonly List<Gerenciador> Todos = new List<Gerenciador>
        {
            new Gerenciador { Id="winget", Nome="Winget", Comando="winget", Script="winget", Site="https://learn.microsoft.com/windows/package-manager/", Pesquisa=true, Lista=true, Peso=9 },
            new Gerenciador { Id="msstore", Nome="Microsoft Store", Comando="winget --source msstore", Script="store", Admin=true, Site="https://apps.microsoft.com", Pesquisa=true, Peso=7 },
            new Gerenciador { Id="choco", Nome="Chocolatey", Comando="choco", Script="choco", Admin=true, Site="https://chocolatey.org", Pesquisa=true, Lista=true, Peso=6 },
            new Gerenciador { Id="scoop", Nome="Scoop", Comando="scoop", Script="scoop", Site="https://scoop.sh", Pesquisa=true, Lista=true, Peso=5 },
            new Gerenciador { Id="unigetui", Nome="UniGetUI", Comando="UniGetUI", Script="unigetui", Precisa=new[]{"winget"}, Site="https://devolutions.net/unigetui/" },
            new Gerenciador { Id="ninite", Nome="Ninite", Comando="ninite.com", SoSite=true, Site="https://ninite.com" },
            new Gerenciador { Id="psget", Nome="PowerShellGet", Comando="Install-Module", Script="psget", Site="https://www.powershellgallery.com", Pesquisa=true, Lista=true, Peso=-40 },
            new Gerenciador { Id="psresource", Nome="PSResourceGet", Comando="Install-PSResource", Script="psresource", Site="https://www.powershellgallery.com", Pesquisa=true, Lista=true, Peso=-40 },
            new Gerenciador { Id="npm", Nome="npm", Comando="npm", Script="npm", Precisa=new[]{"winget"}, Site="https://www.npmjs.com", Pesquisa=true, Lista=true, Peso=-45 },
            new Gerenciador { Id="pip", Nome="pip", Comando="pip", Script="pip", Precisa=new[]{"winget"}, Site="https://pypi.org", Pesquisa=true, Lista=true, Peso=-46 },
            new Gerenciador { Id="uv", Nome="uv", Comando="uv", Script="uv", Precisa=new[]{"winget"}, Site="https://docs.astral.sh/uv/", Pesquisa=true, Lista=true, Peso=-47 },
            new Gerenciador { Id="nuget", Nome="NuGet", Comando="nuget", Script="nuget", Precisa=new[]{"winget"}, Site="https://www.nuget.org", Pesquisa=true, Peso=-50 },
            new Gerenciador { Id="dotnet", Nome=".NET Tools", Comando="dotnet tool", Script="dotnet", Precisa=new[]{"winget"}, Site="https://www.nuget.org/packages?packagetype=dotnettool", Pesquisa=true, Lista=true, Peso=-48 },
        };

        public static Gerenciador Get(string id) { return Todos.First(g => g.Id == id); }
        static Encoding Oem { get { return Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage); } }

        public static async Task Detectar()
        {
            var lad = "%LOCALAPPDATA%"; var wg = lad + @"\Microsoft\WinGet\";
            Get("winget").Exe = Exec.Achar("winget.exe", lad + @"\Microsoft\WindowsApps\winget.exe");
            Get("choco").Exe = Exec.Achar("choco.exe", @"%ProgramData%\chocolatey\bin\choco.exe");
            Get("scoop").Exe = Exec.Achar("scoop.ps1", @"%SCOOP%\shims\scoop.ps1", @"%USERPROFILE%\scoop\shims\scoop.ps1");
            Get("npm").Exe = Exec.Achar("npm.cmd", @"%ProgramW6432%\nodejs\npm.cmd");
            Get("pip").Exe = Exec.Achar("python.exe", lad + @"\Programs\Python\Python3*\python.exe", @"%ProgramW6432%\Python3*\python.exe");
            Get("uv").Exe = Exec.Achar("uv.exe", wg + @"Links\uv.exe", wg + @"Packages\astral-sh.uv*\uv.exe", @"%USERPROFILE%\.local\bin\uv.exe");
            Get("nuget").Exe = Exec.Achar("nuget.exe", wg + @"Links\nuget.exe", wg + @"Packages\Microsoft.NuGet*\nuget.exe");
            Get("dotnet").Exe = Exec.Achar("dotnet.exe", @"%ProgramW6432%\dotnet\dotnet.exe");

            var tarefas = new List<Task>
            {
                Ver("winget", "--version"), Ver("choco", "--version"), Ver("uv", "--version"), Ver("pip", "-m pip --version"),
                Ver("nuget", "help"), VerNpm(), VerDotnet(), VerPowerShell()
            };
            Get("scoop").Versao = Get("scoop").Exe == null ? null : "?";
            Get("unigetui").Versao = Sistema.VersaoRegistrada("UniGetUI");
            await Task.WhenAll(tarefas);
        }

        static async Task Ver(string id, string args)
        {
            var g = Get(id);
            string v = null;
            if (g.Exe != null)
            {
                var r = await Exec.Rodar(g.Exe, args, Encoding.UTF8, null, 30);
                if (r.Ok) { var m = Regex.Match(r.Saida, @"\d+(\.\d+)+"); v = m.Success ? m.Value : "?"; }
            }
            g.Versao = v;
        }
        static async Task VerNpm()
        {
            var g = Get("npm"); string v = null;
            if (g.Exe != null) { var r = await Npm("--version", null, 30); if (r.Ok) v = r.Saida.Trim(); }
            g.Versao = v;
        }
        static async Task VerDotnet()
        {
            var g = Get("dotnet"); string v = null;
            if (g.Exe != null)
            {
                var r = await Exec.Rodar(g.Exe, "--list-sdks", Encoding.UTF8, null, 30);
                var m = Regex.Matches(r.Saida, @"^\d+\.\d+\.\d+", RegexOptions.Multiline);
                if (r.Ok && m.Count > 0) v = m[m.Count - 1].Value;
            }
            g.Versao = v;
        }
        static async Task VerPowerShell()
        {
            var r = await Exec.Script("detectar", false, null, 60);
            var d = Marcadas(r.Saida).Where(c => c.Length >= 2).ToDictionary(c => c[0], c => c[1]);
            string v;
            Get("msstore").Versao = d.TryGetValue("store", out v) ? v : null;
            Get("psget").Versao = d.TryGetValue("psget", out v) ? v : null;
            Get("psresource").Versao = d.TryGetValue("psresource", out v) ? v : null;
        }

        public static bool Pronto(Gerenciador g) { return g.Id == "msstore" ? Get("winget").Instalado : g.Instalado; }

        static IEnumerable<string[]> Marcadas(string s)
        {
            return s.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.StartsWith("@@\t")).Select(l => l.Substring(3).Split('\t'));
        }

        static Task<Resultado> Npm(string args, Action<string> linha, int limite)
        {
            return Exec.Rodar(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /s /c \"\"" + Get("npm").Exe + "\" " + args + "\"", Encoding.UTF8, linha, limite);
        }
        static Task<Resultado> Scoop(string acao, string nome, Action<string> linha, int limite)
        {
            return Exec.Script("scoop-usar", false, linha, limite, new Dictionary<string, string> { { "US_ACAO", acao }, { "US_NOME", nome } });
        }
        static Task<Resultado> Modulo(string metodo, string acao, string nome, Action<string> linha, int limite)
        {
            return Exec.Script("modulo-usar", false, linha, limite, new Dictionary<string, string> { { "US_ACAO", acao }, { "US_NOME", nome }, { "US_METODO", metodo } });
        }

        public static async Task<List<Pacote>> Pesquisar(Gerenciador g, string q)
        {
            q = q.Trim();
            var e = Uri.EscapeDataString(q);
            switch (g.Id)
            {
                case "winget":
                case "msstore":
                    {
                        var r = await Exec.Rodar(Get("winget").Exe, Exec.Juntar(new[] { "search", "--query", q, "--source", g.Id, "--count", "40", "--accept-source-agreements", "--disable-interactivity" }), Encoding.UTF8, null, 90);
                        if (r.Codigo == WgNaoAchou) return new List<Pacote>();
                        if (!r.Ok) throw new Falha(ErroWinget(r));
                        string[] cab;
                        return Tabela.Ler(r.Saida, out cab).Select(c => new Pacote { Nome = c[0], Id = c[1], Versao = c.Length > 2 && c[2] != "Unknown" ? c[2] : "", Metodo = g.Id }).ToList();
                    }
                case "choco":
                    {
                        var r = await Exec.Rodar(g.Exe, Exec.Juntar(new[] { "search", q, "--limit-output", "--page=0", "--page-size=25" }), Oem, null, 60);
                        if (r.Codigo != 0 && r.Codigo != 2) throw new Falha(T.G("e_code", "choco", r.Codigo));
                        return Barras(r.Saida, 2).Select(c => new Pacote { Nome = c[0], Id = c[0], Versao = c[1], Metodo = "choco" }).ToList();
                    }
                case "scoop":
                    {
                        var r = await Scoop("buscar", q, null, 90);
                        return Marcadas(r.Saida).Select(c => new Pacote { Nome = c[0], Id = (c.Length > 2 && c[2] != "" ? c[2] + "/" : "") + c[0], Versao = c.Length > 1 ? c[1] : "", Metodo = "scoop" }).Take(40).ToList();
                    }
                case "npm":
                    return LerNpm(await Web.Baixar("https://registry.npmjs.org/-/v1/search?size=20&text=" + e));
                case "pip":
                case "uv":
                    if (!Regex.IsMatch(q, @"^[A-Za-z0-9._ \-]+$")) return new List<Pacote>();
                    return LerPypi(await Web.Baixar("https://pypi.org/pypi/" + Uri.EscapeDataString(q.Replace(' ', '-')) + "/json"), g.Id);
                case "nuget":
                    return LerNuget(await Web.Baixar("https://azuresearch-usnc.nuget.org/query?take=20&semVerLevel=2.0.0&q=" + e), "nuget");
                case "dotnet":
                    return LerNuget(await Web.Baixar("https://azuresearch-usnc.nuget.org/query?take=20&semVerLevel=2.0.0&packageType=dotnettool&q=" + e), "dotnet");
                case "psget":
                case "psresource":
                    return LerGallery(await Web.Baixar("https://www.powershellgallery.com/api/v2/Search()?$filter=IsLatestVersion&$top=20&includePrerelease=false&targetFramework=''&searchTerm='" + Uri.EscapeDataString(q.Replace("'", "''")) + "'"), g.Id);
            }
            return new List<Pacote>();
        }

        static IEnumerable<string[]> Barras(string s, int min)
        {
            return s.Split('\n').Select(l => l.Trim().Split('|')).Where(c => c.Length >= min && Regex.IsMatch(c[0], @"^[A-Za-z0-9._+\-]+$"));
        }
        public static List<Pacote> LerNpm(string j)
        {
            return Web.Lista(Web.Json(j ?? "{}"), "objects").Select(o => new Pacote { Nome = Web.Str(o, "package", "name"), Id = Web.Str(o, "package", "name"), Versao = Web.Str(o, "package", "version"), Descricao = Web.Str(o, "package", "description"), Metodo = "npm" }).ToList();
        }
        public static List<Pacote> LerPypi(string j, string metodo)
        {
            if (j == null) return new List<Pacote>();
            var o = Web.Json(j);
            return new List<Pacote> { new Pacote { Nome = Web.Str(o, "info", "name"), Id = Web.Str(o, "info", "name"), Versao = Web.Str(o, "info", "version"), Descricao = Web.Str(o, "info", "summary"), Metodo = metodo } };
        }
        public static List<Pacote> LerNuget(string j, string metodo)
        {
            return Web.Lista(Web.Json(j ?? "{}"), "data").Select(o => new Pacote { Nome = Web.Str(o, "id"), Id = Web.Str(o, "id"), Versao = Web.Str(o, "version"), Descricao = Web.Str(o, "description"), Metodo = metodo }).ToList();
        }
        public static List<Pacote> LerGallery(string x, string metodo)
        {
            var l = new List<Pacote>();
            if (x == null) return l;
            var d = new XmlDocument { XmlResolver = null };
            d.LoadXml(x);
            foreach (XmlNode n in d.GetElementsByTagName("entry"))
            {
                Func<string, string> p = nome => { var a = ((XmlElement)n).GetElementsByTagName("d:" + nome); return a.Count == 0 ? "" : a[0].InnerText; };
                var t = ((XmlElement)n).GetElementsByTagName("title");
                var id = p("Id") != "" ? p("Id") : t.Count > 0 ? t[0].InnerText : "";
                if (id == "" || p("Tags").IndexOf("PSScript", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                l.Add(new Pacote { Nome = id, Id = id, Versao = p("Version"), Descricao = p("Description"), Metodo = metodo });
            }
            return l;
        }

        public static int Nota(Pacote p, string q)
        {
            q = q.Trim().ToLowerInvariant();
            string n = p.Nome.ToLowerInvariant(), i = p.Id.ToLowerInvariant();
            int nota = n == q || i == q ? 100 : i.Split('.', '/').Last() == q ? 98 : i.Split('.', '/').Contains(q) ? 80 : n.StartsWith(q) ? 75 : n.Contains(" " + q) ? 65 : n.Contains(q) || i.Contains(q) ? 50 : 10;
            return nota + Get(p.Metodo).Peso;
        }

        public static async Task<List<Pacote>> Instalados(Gerenciador g)
        {
            switch (g.Id)
            {
                case "winget":
                    {
                        var r = await Exec.Rodar(g.Exe, "list --accept-source-agreements --disable-interactivity", Encoding.UTF8, null, 120);
                        if (!r.Ok) throw new Falha(ErroWinget(r));
                        return LerWingetLista(r.Saida);
                    }
                case "choco":
                    {
                        var r = await Exec.Rodar(g.Exe, "list --limit-output", Oem, null, 60);
                        return Barras(r.Saida, 2).Select(c => new Pacote { Nome = c[0], Id = c[0], Versao = c[1], Metodo = "choco" }).ToList();
                    }
                case "scoop":
                    return Marcadas((await Scoop("listar", "", null, 60)).Saida).Select(c => new Pacote { Nome = c[0], Id = (c.Length > 2 && Regex.IsMatch(c[2], @"^[\w\-]+$") ? c[2] + "/" : "") + c[0], Versao = c[1], Metodo = "scoop" }).ToList();
                case "npm":
                    {
                        var r = await Npm("ls -g --json --depth=0", null, 60);
                        var d = Web.Campo(Web.Json(SoJson(r.Saida)), "dependencies") as IDictionary<string, object>;
                        return d == null ? new List<Pacote>() : d.Select(k => new Pacote { Nome = k.Key, Id = k.Key, Versao = Web.Str(k.Value, "version"), Metodo = "npm" }).ToList();
                    }
                case "pip":
                    {
                        var r = await Exec.Rodar(g.Exe, "-m pip list --format=json --disable-pip-version-check", Encoding.UTF8, null, 60);
                        return ((IEnumerable<object>)Web.Json(SoJson(r.Saida))).Select(o => new Pacote { Nome = Web.Str(o, "name"), Id = Web.Str(o, "name"), Versao = Web.Str(o, "version"), Metodo = "pip" }).ToList();
                    }
                case "uv":
                    {
                        var r = await Exec.Rodar(g.Exe, "tool list", Encoding.UTF8, null, 60);
                        return Regex.Matches(r.Saida, @"^([A-Za-z0-9._\-]+) v(\S+)", RegexOptions.Multiline).Cast<Match>().Select(m => new Pacote { Nome = m.Groups[1].Value, Id = m.Groups[1].Value, Versao = m.Groups[2].Value, Metodo = "uv" }).ToList();
                    }
                case "dotnet":
                    {
                        var r = await Exec.Rodar(g.Exe, "tool list -g", Encoding.UTF8, null, 60);
                        return Regex.Matches(r.Saida, @"^([a-z0-9._\-]+)\s+(\d\S*)\s+\S+", RegexOptions.Multiline).Cast<Match>().Select(m => new Pacote { Nome = m.Groups[1].Value, Id = m.Groups[1].Value, Versao = m.Groups[2].Value, Metodo = "dotnet" }).ToList();
                    }
                case "psget":
                case "psresource":
                    return Marcadas((await Modulo(g.Id, "listar", "", null, 90)).Saida).Select(c => new Pacote { Nome = c[0], Id = c[0], Versao = c[1], Metodo = g.Id }).ToList();
            }
            return new List<Pacote>();
        }

        static string SoJson(string s)
        {
            int a = s.IndexOfAny(new[] { '{', '[' }), b = s.LastIndexOfAny(new[] { '}', ']' });
            return a >= 0 && b > a ? s.Substring(a, b - a + 1) : "{}";
        }

        public static List<Pacote> LerWingetLista(string saida)
        {
            string[] cab;
            return Tabela.Ler(saida, out cab).Where(c => c.Length >= 3).Select(c =>
            {
                var ult = c[c.Length - 1];
                bool fonte = ult == "winget" || ult == "msstore";
                var nova = c.Length >= 5 ? c[3] : c.Length == 4 && !fonte ? c[3] : "";
                return new Pacote { Nome = c[0], Id = c[1], Versao = c[2], Nova = nova, Metodo = ult == "msstore" ? "msstore" : "winget" };
            }).ToList();
        }

        public static async Task<List<Pacote>> Atualizacoes(Gerenciador g)
        {
            switch (g.Id)
            {
                case "winget":
                    {
                        var r = await Exec.Rodar(g.Exe, "upgrade --accept-source-agreements --disable-interactivity", Encoding.UTF8, null, 120);
                        if (r.Codigo == WgSemUpdate || r.Codigo == WgNaoAchou) return new List<Pacote>();
                        if (!r.Ok) throw new Falha(ErroWinget(r));
                        return LerWingetLista(r.Saida).Where(p => p.Nova != "" && p.Id.IndexOf(' ') < 0).ToList();
                    }
                case "choco":
                    {
                        var r = await Exec.Rodar(g.Exe, "outdated --limit-output", Oem, null, 120);
                        return Barras(r.Saida, 4).Where(c => c[3] != "true" && c[1] != c[2]).Select(c => new Pacote { Nome = c[0], Id = c[0], Versao = c[1], Nova = c[2], Metodo = "choco" }).ToList();
                    }
                case "scoop":
                    return Marcadas((await Scoop("novas", "", null, 180)).Saida).Select(c => new Pacote { Nome = c[0], Id = c[0], Versao = c[1], Nova = c[2], Metodo = "scoop" }).ToList();
                case "npm":
                    {
                        var d = Web.Json(SoJson((await Npm("outdated -g --json", null, 90)).Saida)) as IDictionary<string, object>;
                        return d == null ? new List<Pacote>() : d.Where(k => Web.Str(k.Value, "latest") != "").Select(k => new Pacote { Nome = k.Key, Id = k.Key, Versao = Web.Str(k.Value, "current"), Nova = Web.Str(k.Value, "latest"), Metodo = "npm" }).ToList();
                    }
                case "pip":
                    {
                        var l = Web.Json(SoJson((await Exec.Rodar(g.Exe, "-m pip list --outdated --format=json --disable-pip-version-check", Encoding.UTF8, null, 120)).Saida)) as IEnumerable<object>;
                        return l == null ? new List<Pacote>() : l.Select(o => new Pacote { Nome = Web.Str(o, "name"), Id = Web.Str(o, "name"), Versao = Web.Str(o, "version"), Nova = Web.Str(o, "latest_version"), Metodo = "pip" }).ToList();
                    }
                default:
                    {
                        var inst = await Instalados(g);
                        var ts = inst.Select(async p =>
                        {
                            try { p.Nova = await UltimaVersao(p); } catch (Falha) { p.Nova = ""; }
                            return p;
                        }).ToArray();
                        return (await Task.WhenAll(ts)).Where(p => MaisNova(p.Nova, p.Versao)).ToList();
                    }
            }
        }

        static async Task<string> UltimaVersao(Pacote p)
        {
            if (p.Metodo == "uv") { var l = LerPypi(await Web.Baixar("https://pypi.org/pypi/" + Uri.EscapeDataString(p.Id) + "/json"), "uv"); return l.Count == 0 ? "" : l[0].Versao; }
            if (p.Metodo == "dotnet")
            {
                var j = await Web.Baixar("https://api.nuget.org/v3-flatcontainer/" + p.Id.ToLowerInvariant() + "/index.json");
                return j == null ? "" : Web.Lista(Web.Json(j), "versions").Select(v => v.ToString()).Where(v => v.IndexOf('-') < 0).LastOrDefault() ?? "";
            }
            var g = LerGallery(await Web.Baixar("https://www.powershellgallery.com/api/v2/FindPackagesById()?$filter=IsLatestVersion&id='" + Uri.EscapeDataString(p.Id) + "'"), p.Metodo);
            return g.Count == 0 ? "" : g[0].Versao;
        }

        public static bool MaisNova(string a, string b)
        {
            Version x, y;
            return Version.TryParse(Regex.Match(a ?? "", @"^\d+(\.\d+){1,3}").Value, out x) && Version.TryParse(Regex.Match(b ?? "", @"^\d+(\.\d+){1,3}").Value, out y) && x > y;
        }

        public const int WgNaoAchou = unchecked((int)0x8A150014), WgSemUpdate = unchecked((int)0x8A15002B);

        public static string ErroWinget(Resultado r)
        {
            switch (unchecked((uint)r.Codigo))
            {
                case 0x8A150010: return T.G("e_noinst");
                case 0x8A150011: return T.G("e_hash");
                case 0x8A150014: return T.G("e_notfound");
                case 0x8A150019: return T.G("e_admin");
                case 0x8A150056: return T.G("e_noelev");
                case 0x8A150101: return T.G("e_open");
                case 0x8A150102: return T.G("e_busy");
                case 0x8A15010A: return T.G("e_restartfirst");
                case 0x8A15010C: return T.G("e_cancelled");
                case 0x8A150113: return T.G("e_incompat");
            }
            if (r.Codigo == -1 || r.Codigo == -2 || r.Codigo == 1223) return r.Saida.Trim();
            var sai = Regex.Match(r.Saida, @":\s*(-?\d+|0x[0-9A-Fa-f]+)\s*$", RegexOptions.Multiline);
            if (unchecked((uint)r.Codigo) == 0x8A150030) return T.G("e_refused", sai.Success ? sai.Groups[1].Value : "?");
            return T.G("e_code", "Winget", "0x" + r.Codigo.ToString("X8"));
        }

        static readonly Regex IdSeguro = new Regex(@"^[A-Za-z0-9@/._+\-~]+$");

        public static async Task<string> Agir(string acao, Pacote p, Action<string> linha)
        {
            var g = Get(p.Metodo);
            if (p.Metodo != "winget" && p.Metodo != "msstore" && (!IdSeguro.IsMatch(p.Id) || p.Id.StartsWith("-"))) throw new Falha(T.G("e_badname", p.Id));
            if (!Pronto(g)) throw new Falha(T.G("e_needmgr", Pronto(Get("winget")) ? g.Nome : "Winget"));
            Resultado r;
            switch (p.Metodo)
            {
                case "winget":
                case "msstore":
                    return await AgirWinget(acao, p, linha);
                case "choco":
                    {
                        var v = acao == "instalar" ? "install" : acao == "atualizar" ? "upgrade" : "uninstall";
                        r = await Exec.RodarAdmin(g.Exe, v + " " + p.Id + " -y --no-progress", Oem, linha);
                        if (r.Codigo == 1223) throw new Falha(r.Saida);
                        if (r.Codigo == 3010 || r.Codigo == 1641) return T.G("a_restart");
                        if (!r.Ok) throw new Falha(T.G("e_code", "Chocolatey", r.Codigo));
                        return null;
                    }
                case "scoop":
                    Conferir(await Scoop(acao, p.Id, linha, 0)); return null;
                case "psget":
                case "psresource":
                    Conferir(await Modulo(p.Metodo, acao, p.Id, linha, 0)); return null;
                case "npm":
                    Conferir(await Npm(acao == "remover" ? "uninstall -g " + p.Id : "install -g " + p.Id + "@latest", linha, 0)); return null;
                case "pip":
                    Conferir(await Exec.Rodar(g.Exe, "-m pip " + (acao == "remover" ? "uninstall -y " : acao == "atualizar" ? "install --upgrade " : "install ") + p.Id, Encoding.UTF8, linha, 0)); return null;
                case "uv":
                    Conferir(await Exec.Rodar(g.Exe, "tool " + (acao == "remover" ? "uninstall " : acao == "atualizar" ? "upgrade " : "install ") + p.Id, Encoding.UTF8, linha, 0)); return null;
                case "dotnet":
                    Conferir(await Exec.Rodar(g.Exe, "tool " + (acao == "remover" ? "uninstall" : acao == "atualizar" ? "update" : "install") + " -g " + p.Id, Encoding.UTF8, linha, 0)); return null;
                case "nuget":
                    {
                        var pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Universal Store", "NuGet");
                        Directory.CreateDirectory(pasta);
                        Conferir(await Exec.Rodar(g.Exe, "install " + p.Id + " -NonInteractive -OutputDirectory " + Exec.Aspas(pasta), Encoding.UTF8, linha, 0));
                        return T.G("a_nuget", pasta);
                    }
            }
            throw new Falha(p.Metodo);
        }

        static void Conferir(Resultado r)
        {
            if (r.Ok) return;
            var erro = r.Saida.Split('\n').Select(l => l.Trim()).LastOrDefault(l => Regex.IsMatch(l, @"^(ERRO:|ERROR|error|npm ERR!|npm error)"));
            throw new Falha(erro != null ? erro.Replace("ERRO: ", "") : r.Codigo < 0 ? r.Saida.Trim() : T.G("p_code", r.Codigo));
        }

        static async Task<string> AgirWinget(string acao, Pacote p, Action<string> linha)
        {
            var exe = Get("winget").Exe;
            var id = p.Id;
            if (acao == "instalar" && EhEdge(p) && EdgeBloqueado)
            {
                Conferir(await Exec.Script("edge-liberar", true, linha, 0));
            }
            if (id.EndsWith("…"))
            {
                var b = await Exec.Rodar(exe, Exec.Juntar(new[] { acao == "instalar" ? "search" : "list", "--id", id.TrimEnd('…'), "--accept-source-agreements", "--disable-interactivity" }), Encoding.UTF8, null, 60);
                string[] cab;
                var l = Tabela.Ler(b.Saida, out cab).Where(c => c[1].StartsWith(id.TrimEnd('…'))).ToList();
                if (l.Count != 1 || l[0][1].EndsWith("…")) throw new Falha(T.G("e_truncated"));
                id = l[0][1];
            }
            var a = new List<string> { acao == "instalar" ? "install" : acao == "atualizar" ? "upgrade" : "uninstall", "--id", id, "--exact", "--silent", "--accept-source-agreements", "--disable-interactivity" };
            if (acao != "remover") { a.Add("--accept-package-agreements"); a.Add("--source"); a.Add(p.Metodo); }
            var r = await Exec.Rodar(exe, Exec.Juntar(a), Encoding.UTF8, linha, 0);
            switch (unchecked((uint)r.Codigo))
            {
                case 0: break;
                case 0x8A150109: case 0x8A15010B: return T.G("a_restart");
                case 0x8A150061: case 0x8A15010D: return T.G("a_already");
                case 0x8A15002B: return T.G("a_latest");
                default: throw new Falha(ErroWinget(r));
            }
            linha(T.G("a_verify"));
            var c2 = await Exec.Rodar(exe, Exec.Juntar(new[] { "list", "--id", id, "--exact", "--accept-source-agreements", "--disable-interactivity" }), Encoding.UTF8, null, 60);
            if (acao == "remover") { if (c2.Ok) return T.G("a_stilllisted"); }
            else if (!c2.Ok) return T.G("a_notlisted");
            return null;
        }

        public static bool EhEdge(Pacote p) { return p.Id == "Microsoft.Edge" || p.Id.EndsWith(@"\Microsoft Edge"); }

        static readonly Regex Essencial = new Regex(@"ShellExperienceHost|StartMenuExperienceHost|Client\.CBS|Client\.Core|BrokerPlugin|AccountsControl|CredDialogHost|LockApp|ImmersiveControlPanel|SecHealthUI|SecureAssessment|CloudExperienceHost|Windows\.Search|Windows\.Explorer|DesktopAppInstaller|VCLibs|UI\.Xaml|NET\.Native|WindowsAppRuntime|EdgeWebView|VCRedist|DesktopRuntime|OOBENetwork", RegexOptions.IgnoreCase);
        public static bool EhEssencial(Pacote p) { return Essencial.IsMatch(p.Id) || p.Nome.IndexOf("WebView2", StringComparison.OrdinalIgnoreCase) >= 0 || p.Nome.StartsWith("Microsoft Visual C++"); }

        public static async Task<string> Forcar(Pacote p, Action<string> linha)
        {
            var edge = EhEdge(p);
            var r = await Exec.Script(edge ? "edge-remover" : "forcar", true, linha, 0, new Dictionary<string, string> { { "US_NOME", p.Id }, { "US_TITULO", p.Nome }, { "US_RISCO", EhEssencial(p) && Opcoes.Restauracao ? "1" : "0" }, { "US_BLOQUEAR", Opcoes.BloquearEdge ? "1" : "0" } });
            if (r.Codigo == 1223) throw new Falha(r.Saida);
            Conferir(r);
            if (edge) return T.G("a_edgeback");
            var av = r.Saida.Split('\n').LastOrDefault(l => l.StartsWith("AVISO: "));
            return av == null ? null : av.Substring(7).Trim();
        }

        const string ChaveEdge = @"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\EdgeUpdate";
        static bool EdgeBloqueado { get { return Convert.ToString(Microsoft.Win32.Registry.GetValue(ChaveEdge, "Install{56EB18F8-B008-4CBD-B6D2-8C97FE7E9062}", null)) == "0"; } }

        public static async Task InstalarGerenciador(Gerenciador g, Action<string> linha)
        {
            var r = await Exec.Script(g.Script, g.Admin, linha, 0);
            if (r.Codigo == 1223) throw new Falha(r.Saida);
            Conferir(r);
        }
    }
}
