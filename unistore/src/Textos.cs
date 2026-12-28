using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace UniversalStore
{
    public static class T
    {
        public static readonly string[][] Idiomas =
        {
            new[] { "en", "English" }, new[] { "pt", "Português" }, new[] { "es", "Español" }, new[] { "fr", "Français" },
            new[] { "it", "Italiano" }, new[] { "de", "Deutsch" }, new[] { "ru", "Русский" }, new[] { "zh", "简体中文" },
            new[] { "hi", "हिन्दी" }, new[] { "ar", "العربية" }, new[] { "bn", "বাংলা" }, new[] { "id", "Bahasa Indonesia" },
            new[] { "ja", "日本語" }, new[] { "ko", "한국어" }
        };

        static Dictionary<string, string> atual = Ler("en");
        public static string Idioma = "en";

        static Dictionary<string, string> Ler(string id)
        {
            var k = Res.Texto("idiomas.chaves.txt").Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            var v = Res.Texto("idiomas." + id + ".txt").Replace("\r", "").Split('\n');
            var d = new Dictionary<string, string>();
            for (int i = 0; i < k.Length; i++) d[k[i]] = v[i].Replace("\\n", "\n");
            return d;
        }

        public static void Usar(string id)
        {
            if (!Idiomas.Any(x => x[0] == id)) id = "en";
            atual = Ler(id); Idioma = id;
        }

        public static string G(string chave, params object[] a)
        {
            string s;
            if (!atual.TryGetValue(chave, out s)) return chave;
            return a.Length == 0 ? s : string.Format(CultureInfo.InvariantCulture, s, a);
        }

        public static string Xaml(string x)
        {
            var asia = Idioma == "ja" ? "Yu Gothic UI, Microsoft YaHei UI, Malgun Gothic" : Idioma == "ko" ? "Malgun Gothic, Microsoft YaHei UI, Yu Gothic UI" : "Microsoft YaHei UI, Yu Gothic UI, Malgun Gothic";
            var fonte = "Segoe UI Variable Text, Segoe UI, Nirmala UI, " + asia;
#if TESTE
            fonte += ", Noto Sans Arabic, Noto Sans Devanagari, Noto Sans Bengali, Noto Sans CJK JP";
#endif
            x = x.Replace("[[fonte]]", fonte);
            x = x.Replace("[[dir]]", Idioma == "ar" ? "RightToLeft" : "LeftToRight");
            foreach (var kv in atual) x = x.Replace("[[" + kv.Key + "]]", System.Security.SecurityElement.Escape(kv.Value).Replace("\n", "&#10;"));
            return x;
        }

        public static string ParaScript()
        {
            var t = string.Join("\n", atual.Where(k => k.Key.StartsWith("p_")).Select(k => k.Key + "\t" + k.Value).ToArray());
            return "$Textos = @{}\r\n[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('" + Convert.ToBase64String(Encoding.UTF8.GetBytes(t)) + "')) -split \"`n\" | ForEach-Object { $p = $_ -split \"`t\", 2; $Textos[$p[0]] = $p[1] }\r\n";
        }
    }

    public static class Opcoes
    {
        public static string Idioma, Tema;
        public static bool Confirmar, Riscos, Restauracao, ForcarSozinho, VerUpdates, Detalhes, BloquearEdge;
        public static bool Existe;

        public static string Pasta { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UniversalStore"); } }
        static string Arquivo { get { return Path.Combine(Pasta, "opcoes.json"); } }

        public static void Padroes()
        {
            Tema = "auto"; Confirmar = Riscos = Restauracao = BloquearEdge = true; ForcarSozinho = VerUpdates = Detalhes = false;
        }

        public static void Carregar()
        {
            Idioma = "en"; Padroes();
            try
            {
                if (File.Exists(Arquivo))
                {
                    var o = Web.Json(File.ReadAllText(Arquivo, Encoding.UTF8));
                    Func<string, bool, bool> b = (n, p) => { var v = Web.Campo(o, n); return v is bool ? (bool)v : p; };
                    if (Web.Str(o, "idioma") != "") { Idioma = Web.Str(o, "idioma"); Existe = true; }
                    if (Web.Str(o, "tema") != "") Tema = Web.Str(o, "tema");
                    Confirmar = b("confirmar", true); Riscos = b("riscos", true); Restauracao = b("restauracao", true); BloquearEdge = b("bloquearEdge", true);
                    ForcarSozinho = b("forcarSozinho", false); VerUpdates = b("verUpdates", false); Detalhes = b("detalhes", false);
                }
            }
            catch (Exception ex) { Ui.Registrar("opcoes.json: " + ex.Message); }
            T.Usar(Idioma);
        }

        public static void Salvar()
        {
            try
            {
                Directory.CreateDirectory(Pasta);
                File.WriteAllText(Arquivo, new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new Dictionary<string, object> {
                    { "idioma", Idioma }, { "tema", Tema }, { "confirmar", Confirmar }, { "riscos", Riscos }, { "restauracao", Restauracao },
                    { "bloquearEdge", BloquearEdge }, { "forcarSozinho", ForcarSozinho }, { "verUpdates", VerUpdates }, { "detalhes", Detalhes } }), Encoding.UTF8);
            }
            catch (Exception ex) { Ui.Registrar("opcoes.json: " + ex.Message); }
        }
    }
}
