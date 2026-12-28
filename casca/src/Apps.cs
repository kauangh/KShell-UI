using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Config {
  class AppInfo { public string Nome, Parse, Aumid, Exe, Cat; public ImageSource Img; }

  static class Apps {
    public static List<AppInfo> Lista = new List<AppInfo>(); public static event Action Mudou; static readonly object trava = new object(); static bool lendo;
    public static void Atualizar() {
      lock (trava) { if (lendo) return; lendo = true; } Fila.Por(() => {
        var l = new List<AppInfo>(); try { foreach (var f in Sh.Filhos("shell:AppsFolder", false)) { if (string.IsNullOrEmpty(f.Nome) || string.IsNullOrEmpty(f.Rel)) continue; if (f.Alvo != null && (f.Alvo.EndsWith(".url", StringComparison.OrdinalIgnoreCase) || f.Alvo.StartsWith("http"))) continue; l.Add(new AppInfo { Nome = f.Nome, Parse = "shell:AppsFolder\\" + f.Rel, Aumid = f.Rel, Exe = f.Alvo ?? "" }); } } catch { }
        if (l.Count == 0) foreach (var d in new[] { Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.Programs }) try { foreach (var f in Directory.GetFiles(Environment.GetFolderPath(d), "*.lnk", SearchOption.AllDirectories)) l.Add(new AppInfo { Nome = Path.GetFileNameWithoutExtension(f), Parse = f, Exe = Sh.Alvo(f) ?? "" }); } catch { }
        foreach (var a in l) a.Cat = Categoria(a); l.Sort((a, b) => string.Compare(a.Nome, b.Nome, StringComparison.CurrentCultureIgnoreCase)); lock (trava) lendo = false; Application.Current.Dispatcher.BeginInvoke((Action)(() => { foreach (var n in l) { var v = Lista.Find(x => x.Parse == n.Parse); if (v != null) n.Img = v.Img; } Lista = l; if (Mudou != null) Mudou(); }));
      });
    }
    // Cada palavra só vale no começo de outra; assim "ista" não casa com "assistência" nem "flash" com um utilitário qualquer.
    static readonly string[][] Cats = {
      new[] { /*~*/"Acessibilidade", /*~*/"narrator|narrador|magnify|lupa|teclado virtual|osk|livecaptions|legendas ao vivo|voiceaccess|acesso por voz" }, new[] { /*~*/"Automotivo", /*~*/"piwis|porsche|e-?sys\\b|ista\\b|odis|j2534|bmw|vas ?6154|enet\\b|ecu\\b|xentry|winols|vcds|inpa\\b|tool32|autel|launch x431" },
      new[] { /*~*/"Jogos", /*~*/"minecraft|steam|epic games|xbox|roblox|jogos?\\b|games?\\b" }, new[] { /*~*/"Internet", /*~*/"firefox|navegação privativa|chrome|microsoft edge|msedge|opera|brave|whatsapp|telegram|discord|teams|zoom|outlook|thunderbird|anydesk|rustdesk|teamviewer" },
      new[] { /*~*/"Criatividade e Mídia", /*~*/"photo|fotos?\\b|paint|gimp|premiere|capcut|davinci|obs\\b|vlc|media player|windows media|spotify|music|video|vídeo|câmera|camera|blender|canva|ferramenta de captura|recorte|snipping" },
      new[] { /*~*/"Desenvolvimento", /*~*/"visual studio|python|idle\\b|node|git\\b|powershell|windows terminal|terminal\\b|prompt de comando|java\\b|android studio|notepad\\+\\+|vscode|wsl|docker" },
      new[] { /*~*/"Produtividade", /*~*/"claude|word\\b|excel|powerpoint|office|notepad|bloco de notas|calculadora|calendário|acrobat|onenote|libreoffice|wordpad|explorador de arquivos|file explorer|arquivos\\b" },
      new[] { /*~*/"Utilitários e Ferramentas", /*~*/"universal store|configuraç|interface\\b|7-zip|winrar|amd|nvidia|intel|painel|gerenciador|segurança|sechealth|obter ajuda|backup|driver" } };
    static string Categoria(AppInfo a) {
      string n = a.Nome.ToLowerInvariant(), e = ""; try { e = Path.GetFileNameWithoutExtension(a.Exe).ToLowerInvariant(); } catch { } string s = n + " | " + e; foreach (var c in Cats) if (System.Text.RegularExpressions.Regex.IsMatch(s, "\\b(?:" + c[1] + ")")) return c[0];
      string x = (a.Exe + " " + a.Aumid).ToLowerInvariant(); return x.Contains("\\windows\\") || x.Contains("system32") || x.Contains("{1ac14e77") || x.Contains("{d65231b0") || x.Contains("{f38bf404") || x.Contains("administrative") || x.EndsWith(".msc") ? /*~*/"Utilitários e Ferramentas" : /*~*/"Outro";
    }
    public static void Imagem(AppInfo a, Image i) { if (a.Img != null) { i.Source = a.Img; return; } Fila.Imagem(a.Parse, IntPtr.Zero, 48, false, s => { a.Img = s; i.Source = s; }); }
    public static void Rodar(AppInfo a, bool admin = false) { Rodar(a.Parse, a.Exe, admin); }
    public static void Rodar(string parse, string exe, bool admin = false) { if (parse == Prog.Arq) { Prog.Arquivos(null); return; } if (Prog.Completo && !admin && parse.StartsWith("shell:AppsFolder\\")) { Direto(parse, exe); return; } if (admin) Sh.Abrir(File.Exists(exe) ? exe : parse, null, "runas"); else Sh.Abrir(parse); }
    // Sem o Explorer, o Windows pode recusar a pasta de aplicativos. Aqui vai o atalho do menu Iniciar ou o próprio programa.
    static void Direto(string parse, string exe) {
      string id = parse.Substring(17); if (id.Contains("!")) { if (!Comum.Pacote(id)) Sh.Abrir(parse); return; }
      var a = Por(parse); string nome = a == null ? "" : a.Nome, mesmo = null; if (!File.Exists(exe) && a != null) exe = a.Exe;
      foreach (var d in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms }) try { foreach (var f in Directory.GetFiles(Environment.GetFolderPath(d), "*.lnk", SearchOption.AllDirectories)) { if (string.Equals(Path.GetFileNameWithoutExtension(f), nome, StringComparison.CurrentCultureIgnoreCase)) { Sh.Abrir(f); return; } if (mesmo == null && File.Exists(exe) && string.Equals(Sh.Alvo(f), exe, StringComparison.OrdinalIgnoreCase)) mesmo = f; } } catch (UnauthorizedAccessException) { } catch (IOException) { }
      Sh.Abrir(mesmo ?? (File.Exists(exe) ? exe : parse));
    }
    public static AppInfo Por(string parse) { return Lista.Find(x => string.Equals(x.Parse, parse, StringComparison.OrdinalIgnoreCase)); }
  }
}
