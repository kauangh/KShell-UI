using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Config {
  abstract class Pagina {
    public string Id, Titulo, Glifo; public FrameworkElement Corpo; public readonly List<Button> Acoes = new List<Button>(); public string Busca = ""; public bool Filtra = true;
    public virtual void Abrir() { } public virtual void Sair() { } public virtual void Atualizar(Foto f) { } public virtual void Buscar(string s) { Busca = s; Atualizar(Motor.Ultima); } public virtual void Achar(string chave) { }
    protected Button Acao(string g, string t, Action a) { var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 10, 0) }; var i = Ui.Icone(g, 14); s.Children.Add(i); s.Children.Add(Fab.Em(Fab.Linha(t, 13), 9)); var b = Fab.Leve(s, a, double.NaN, 34, t); b.ToolTip = t; Acoes.Add(b); return b; }
    protected bool Bate(params string[] v) { if (Busca == "") return true; foreach (var x in v) if (x != null && CultureInfo.CurrentCulture.CompareInfo.IndexOf(x, Busca, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0) return true; return false; }
    public static int Cmp(string a, string b) { return string.Compare(a, b, StringComparison.CurrentCultureIgnoreCase); }
  }
  static class Telas {
    static readonly HashSet<string> Nossos = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Idle", "System", "Registry", /*~*/"Secure System", /*~*/"Memory Compression", "smss.exe", "csrss.exe", "wininit.exe", "winlogon.exe", "services.exe", "lsass.exe", "lsaiso.exe", "svchost.exe", "dwm.exe", "fontdrvhost.exe", "vmmem", "vmmemWSL", "explorer.exe" };
    static readonly HashSet<string> Raizes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "explorer.exe", "services.exe", "svchost.exe", "winlogon.exe", "wininit.exe", "userinit.exe", "Interface.exe", "InterfaceShell.exe", "sihost.exe", "System", "taskeng.exe" };
    public static bool DoWindows(Proc p) { return Nossos.Contains(p.Nome) && !(p.Nome.Equals("explorer.exe", StringComparison.OrdinalIgnoreCase) && p.Jans != null); }
    public class Grupo { public int Tipo; public Proc P; public List<Proc> L = new List<Proc>(); public string Nome; public double Cpu, Disco, Rede, Gpu; public long Mem, GpuMem; public string Motor = ""; }
    // Junta os processos que pertencem ao mesmo programa, seguindo quem abriu quem.
    public static List<Grupo> Agrupar(Foto f) {
      var g = new Dictionary<int, Grupo>(); var r = new List<Grupo>(); foreach (var p in f.Procs) {
        if (p.Pid == 0) continue; Proc dono = p; if (!DoWindows(p) && p.Jans == null) { Proc x = p, ig = p; bool mesmo = true; for (int i = 0; i < 24; i++) { Proc pai; if (!f.Por.TryGetValue(x.Pai, out pai) || pai.Pid <= 4 || pai.Criado > x.Criado || Raizes.Contains(pai.Nome) || pai == x) break; if (mesmo && pai.Nome.Equals(p.Nome, StringComparison.OrdinalIgnoreCase)) ig = pai; else mesmo = false; x = pai; if (pai.Jans != null) { dono = pai; break; } } if (dono == p) dono = ig; }
        Grupo k; if (!g.TryGetValue(dono.Pid, out k)) { k = new Grupo { P = dono, Tipo = DoWindows(dono) ? 2 : dono.Jans != null ? 0 : 1 }; g[dono.Pid] = k; r.Add(k); } if (p == dono) k.L.Insert(0, p); else k.L.Add(p);
        k.Cpu += p.Cpu; k.Disco += p.Disco; k.Rede += p.Rede; k.Mem += p.Mem; k.GpuMem += p.GpuMem; if (p.Gpu > k.Gpu) { k.Gpu = p.Gpu; k.Motor = p.Motor; }
      }
      foreach (var k in r) { k.Nome = k.P.Titulo; if (k.P.Servs != null && k.P.Nome.Equals("svchost.exe", StringComparison.OrdinalIgnoreCase)) k.Nome = Tx.G("Host de Serviço: ") + (k.P.Servs.Count == 1 ? k.P.Servs[0].Titulo : k.P.Servs[0].Titulo + " (+" + (k.P.Servs.Count - 1) + ")"); if (k.L.Count > 1) k.Nome += " (" + k.L.Count + ")"; } return r;
    }
  }

  class PgProcessos : Pagina {
    readonly Tabela t; readonly HashSet<string> abertos = new HashSet<string>(); readonly Button fim, efi; bool grupos = Casca.Op("tm_grupos", "1") == "1"; List<Telas.Grupo> gs = new List<Telas.Grupo>();
    public PgProcessos() {
      Id = "processos"; Titulo = "Processos"; Glifo = "E71D"; t = new Tabela(Id, new List<Col> { new Col("nome", Tx.G("Nome"), 330), new Col("estado", Tx.G("Status"), 150), new Col("editor", Tx.G("Editor"), 150, false, false), new Col("pid", "PID", 64, true, false), new Col("processo", Tx.G("Nome do processo"), 130, false, false), new Col("cpu", "CPU", 78, true, true, true), new Col("mem", Tx.G("Memória"), 96, true, true, true), new Col("disco", Tx.G("Disco"), 88, true, true, true), new Col("rede", Tx.G("Rede"), 88, true, true, true), new Col("gpu", "GPU", 70, true, true, true), new Col("motor", Tx.G("Mecanismo de GPU"), 130, false, false) }, Casca.Op("tm_ordem", "nome"), Casca.Op("tm_desc", "0") == "1") { AltCab = 56 }; Corpo = t;
      Acao("E78B", Tx.G("Executar nova tarefa"), Agir.NovaTarefa); fim = Acao("E711", Tx.G("Finalizar tarefa"), Finalizar); efi = Acao("E8BE", Tx.G("Modo de eficiência"), () => { var l = Alvos(); if (l.Count > 0) Agir.Eficiencia(l); }); Button ex = null; ex = Acao("E890", Tx.G("Exibir"), () => { var m = Mn.Novo(); Mn.Item(m, "Agrupar por tipo", null, () => { grupos = !grupos; Casca.Por("tm_grupos", grupos ? 1 : 0); Montar(); }, true, null, grupos); Mn.Item(m, "Expandir tudo", null, () => { foreach (var g in gs) abertos.Add(g.P.Chave); Montar(); }); Mn.Item(m, "Recolher tudo", null, () => { abertos.Clear(); Montar(); }); Mn.Mostrar(m, ex, PlacementMode.Bottom); });
      t.Escolheu += Botoes; t.Apagar += () => Ui.Tentar(Finalizar); t.Ordenou += () => { Casca.Por("tm_ordem", t.Ordem); Casca.Por("tm_desc", t.Desc ? 1 : 0); Montar(); }; t.Alternou += l => { string k = l.Chave; if (!abertos.Remove(k)) abertos.Add(k); Montar(); }; t.Duplo += l => { var j = l.Dado as Nt.Janela; if (j != null) Nt.Ativar(j.H); };
      t.Menu += l => Ui.Tentar(() => { if (l.Dado is Servico) { var s = (Servico)l.Dado; var m = Mn.Novo(); Mn.Item(m, "Parar", "E71A", () => PgServicos.Mudar(s, 2), s.Para); Mn.Item(m, "Ir para serviços", null, () => Janela.Eu.IrPara("servicos", s.Nome)); Mn.Mostrar(m, t); return; } var a = Alvos(); if (a.Count == 0) return; var jan = l.Dado as Nt.Janela; if (jan == null && a[0].Jans != null && a[0].Jans.Count == 1) jan = a[0].Jans[0]; Agir.Menu(t, a[0], a, l.T[0], jan, false); }); Botoes();
    }
    List<Proc> Alvos() { var l = t.Atual; if (l == null) return new List<Proc>(); var g = l.Dado as Telas.Grupo; if (g != null) return new List<Proc>(g.L); var p = l.Dado as Proc; if (p != null) return new List<Proc> { p }; var j = l.Dado as Nt.Janela; Proc d; if (j != null && Motor.Ultima.Por.TryGetValue(j.Pid, out d)) return new List<Proc> { d }; return new List<Proc>(); }
    void Botoes() { var a = Alvos(); fim.IsEnabled = a.Count > 0 && a[0].Pid > 4; efi.IsEnabled = a.Count > 0 && Agir.PodeEficiencia(a[0]); }
    void Finalizar() { var l = t.Atual; var a = Alvos(); if (a.Count > 0) Agir.Finalizar(a, l.T[0], false); }
    public override void Atualizar(Foto f) { if (f == null) return; gs = Telas.Agrupar(f); Action<string, string, double> c = (id, v, k) => { var x = t.Cols.Find(q => q.Id == id); x.Topo = v; x.CalorTopo = k / 100; }; c("cpu", Fmt.Pct0(f.Cpu), f.Cpu); c("mem", Fmt.Pct0(f.MemPct), f.MemPct); c("disco", Fmt.Pct0(f.DiscoPct), f.DiscoPct); c("rede", Fmt.Pct0(f.RedePct), f.RedePct); c("gpu", Fmt.Pct0(f.GpuPct), f.GpuPct); Montar(); }
    Lin De(string chave, string nome, Proc p, double cpu, long mem, double dis, double red, double gpu, string motor, int nivel, object dado, long total) { return new Lin { Chave = chave, Nivel = nivel, Dado = dado, Ic = p.F.Icone, Glifo = p.F.Icone == null ? "E7C3" : null, Folha = p.Eficiente, Pausa = p.Suspenso, T = new[] { nome, p.Estado, p.F.Editor, p.Pid.ToString(), p.Nome, Fmt.Pct(cpu), Fmt.MB(mem), Fmt.MBs(dis), Fmt.Mbps(red), Fmt.Pct(gpu), motor }, C = new[] { -1, -1, -1, -1, -1, cpu / 100, total > 0 ? Math.Min(1, mem * 4.0 / total) : 0, Math.Min(1, dis / 1e8), Math.Min(1, red / 1e8), gpu / 100, -1.0 } }; }
    int Ordenar(Telas.Grupo a, Telas.Grupo b) { int r = 0; switch (t.Ordem) { case "estado": r = Cmp(a.P.Estado, b.P.Estado); break; case "editor": r = Cmp(a.P.F.Editor, b.P.F.Editor); break; case "pid": r = a.P.Pid.CompareTo(b.P.Pid); break; case "processo": r = Cmp(a.P.Nome, b.P.Nome); break; case "cpu": r = Math.Round(a.Cpu, 1).CompareTo(Math.Round(b.Cpu, 1)); break; case "mem": r = a.Mem.CompareTo(b.Mem); break; case "disco": r = Math.Round(a.Disco / 1e5).CompareTo(Math.Round(b.Disco / 1e5)); break; case "rede": r = Math.Round(a.Rede / 1e5).CompareTo(Math.Round(b.Rede / 1e5)); break; case "gpu": r = Math.Round(a.Gpu, 1).CompareTo(Math.Round(b.Gpu, 1)); break; case "motor": r = Cmp(a.Motor, b.Motor); break; } if (r == 0 && t.Ordem != "nome") { r = b.Mem.CompareTo(a.Mem); return t.Ordem == "cpu" || t.Ordem == "disco" || t.Ordem == "rede" || t.Ordem == "gpu" ? r : r != 0 ? r : Cmp(a.Nome, b.Nome); } if (r == 0) r = Cmp(a.Nome, b.Nome); if (r == 0) r = a.P.Pid.CompareTo(b.P.Pid); return t.Desc ? -r : r; }
    void Montar() {
      long tot = Motor.Ultima == null ? 0 : Motor.Ultima.MemTotal; var l = new List<Lin>(); string[] nomes = { "Aplicativos", "Processos em segundo plano", "Processos do Windows" }; bool porNome = t.Ordem == "nome" && grupos && Busca == "";
      for (int k = 0; k < (porNome ? 3 : 1); k++) {
        var s = gs.FindAll(g => (!porNome || g.Tipo == k) && (Bate(g.Nome, g.P.F.Editor, g.P.Nome) || g.L.Exists(p => Bate(p.Pid.ToString(), p.Nome) || p.Jans != null && p.Jans.Exists(j => Bate(j.Titulo))))); if (s.Count == 0) continue; s.Sort(Ordenar); if (porNome) l.Add(new Lin { Grupo = true, Chave = "g" + k, T = new[] { Tx.G(nomes[k]) + " (" + s.Count + ")" } });
        foreach (var g in s) {
          var x = De(g.P.Chave, g.Nome, g.P, g.Cpu, g.Mem, g.Disco, g.Rede, g.Gpu, g.Motor, 0, g, tot); x.Folha = g.L.Exists(p => p.Eficiente); x.Pausa = g.L.TrueForAll(p => p.Suspenso); if (x.Folha && x.T[1] == "") x.T[1] = Tx.G("Modo de eficiência"); if (g.L.Exists(p => p.Travado)) x.T[1] = Tx.G("Não está respondendo"); bool sv = g.P.Servs != null; x.Tem = g.L.Count > 1 || g.P.Jans != null || sv; x.Aberto = x.Tem && abertos.Contains(x.Chave); l.Add(x); if (!x.Aberto) continue;
          if (g.L.Count > 1) { var q = new List<Proc>(g.L); q.Sort((a, b) => b.Mem.CompareTo(a.Mem)); foreach (var p in q) l.Add(De("p" + p.Chave, p.Jans != null ? p.Jans[0].Titulo : p.Titulo, p, p.Cpu, p.Mem, p.Disco, p.Rede, p.Gpu, p.Motor, 1, p, tot)); }
          else if (g.P.Jans != null) foreach (var j in g.P.Jans) l.Add(Vazia("j" + j.H, j.Titulo, j, "E737", j.Travada ? Tx.G("Não está respondendo") : "")); if (sv) foreach (var y in g.P.Servs) l.Add(Vazia("s" + y.Nome, y.Titulo, y, "E9F5", ""));
        }
      } t.Por(l); Botoes();
    }
    static Lin Vazia(string k, string n, object d, string g, string e) { var x = new string[11]; x[0] = n; x[1] = e; return new Lin { Chave = k, T = x, Nivel = 1, Dado = d, Glifo = g }; }
    public override void Achar(string c) { foreach (var g in gs) if (g.L.Exists(p => p.Chave == c)) { if (g.P.Chave != c || g.L.Count > 1) { abertos.Add(g.P.Chave); Montar(); c = g.L.Count > 1 ? "p" + c : c; } t.Escolher(c, true); break; } t.Focar(); }
  }
}
