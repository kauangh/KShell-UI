using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;

namespace Config {
  // Arquivos como janela de abrir e salvar de outro programa. O pedido chega num arquivo e a resposta volta em outro.
  class Pedido {
    public string Tipo = "abrir", Titulo = "", Pasta = "", Padrao = "", Nome = "", Ext = "", Programa = "", Botao = "", Saida, Arq; public bool Varios, Existe, Substituir, Atalhos; public int Indice = 1; public IntPtr Dono; public readonly List<string[]> Filtros = new List<string[]>(); public string Solto; public int Codigo = 1;
    public static Pedido De(string f, string saida) {
      var p = new Pedido { Saida = saida, Arq = f }; foreach (var l in File.ReadAllLines(f, Encoding.UTF8)) { int i = l.IndexOf('='); if (i < 1) continue; string k = l.Substring(0, i), v = l.Substring(i + 1);
        switch (k) { case /*~*/"tipo": p.Tipo = v; break; case /*~*/"titulo": p.Titulo = v; break; case /*~*/"pasta": p.Pasta = v; break; case /*~*/"padrao": p.Padrao = v; break; case /*~*/"nome": p.Nome = v; break; case /*~*/"ext": p.Ext = v.TrimStart('.'); break; case /*~*/"programa": p.Programa = v; break; case /*~*/"botao": p.Botao = v; break; case /*~*/"varios": p.Varios = v == "1"; break; case /*~*/"existe": p.Existe = v == "1"; break; case /*~*/"substituir": p.Substituir = v == "1"; break; case /*~*/"atalhos": p.Atalhos = v == "1"; break; case /*~*/"indice": int.TryParse(v, out p.Indice); break; case /*~*/"dono": long d; long.TryParse(v, out d); p.Dono = new IntPtr(d); break; case /*~*/"filtro": int b = v.LastIndexOf('|'); if (b >= 0) p.Filtros.Add(new[] { v.Substring(0, b), v.Substring(b + 1) }); break; } }
      if (p.Indice < 1 || p.Indice > p.Filtros.Count) p.Indice = 1; return p;
    }
    public bool Salvar { get { return Tipo == /*~*/"salvar"; } } public bool SoPasta { get { return Tipo == /*~*/"pasta"; } }
    public string Padroes { get { return Solto ?? (Filtros.Count == 0 ? "*" : Filtros[Indice - 1][1]); } }
    // Extensões do filtro atual, sem curingas.
    public List<string> Exts { get { var l = new List<string>(); foreach (var x in Padroes.Split(';')) { var t = x.Trim(); if (t.StartsWith("*.") && t.Length > 2 && t.IndexOf('*', 2) < 0 && t.IndexOf('?') < 0) l.Add(t.Substring(1)); } return l; } }
    string feito; Regex rx; public bool Passa(string n) { if (feito != Padroes) { feito = Padroes; var s = new List<string>(); foreach (var x in feito.Split(';')) { var t = x.Trim(); if (t == "*.*" || t == "*") { s.Clear(); s.Add(".*"); break; } if (t != "") s.Add(Regex.Escape(t).Replace("\\*", ".*").Replace("\\?", ".")); } rx = new Regex("^(" + (s.Count == 0 ? ".*" : string.Join("|", s.ToArray())) + ")$", RegexOptions.IgnoreCase); } return rx.IsMatch(n); }
  }

  partial class Janela {
    [DllImport("user32.dll")] static extern bool EnableWindow(IntPtr h, bool on);
    Pedido esc; TextBox nome; bool mexendo;

    public static int Escolher(string pedido, string saida) {
      var p = Pedido.De(pedido, saida); Jans.SetCurrentProcessExplicitAppUserModelID(Prog.IdArq); var app = Prog.Novo(); app.Resources.MergedDictionaries.Add((ResourceDictionary)Ui.Recurso("Lista.xaml"));
      string c = p.Pasta; if (!Serve(c)) foreach (var x in Ultimas) if (x.StartsWith(p.Programa + "|")) c = x.Substring(p.Programa.Length + 1); if (!Serve(c)) c = p.Padrao; if (!Serve(c)) c = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments); if (!Serve(c)) c = "pc";
      unica = new Janela(c, p.Nome == "" ? null : p.Nome, false, p); Ui.AoRecado = unica.Recado; app.Run(unica.w); return p.Codigo;
    }
    static bool Serve(string c) { return !string.IsNullOrEmpty(c) && (c.StartsWith("::") || Directory.Exists(c)); }
    static List<string> Ultimas { get { return Dados.Ler("pastas") ?? new List<string>(); } }

    void Preparar() {
      F<Button>("Min").Visibility = Visibility.Collapsed; w.ShowInTaskbar = esc.Dono == IntPtr.Zero; w.Width = 980; w.Height = 640; if (esc.Dono != IntPtr.Zero) { new WindowInteropHelper(w).Owner = esc.Dono; w.WindowStartupLocation = WindowStartupLocation.CenterOwner; }
      w.MaxHeight = Math.Max(400, SystemParameters.WorkArea.Height); var raiz = F<Grid>("Raiz"); raiz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); var gr = new Grid { Margin = new Thickness(16, 12, 16, 14) }; foreach (var x in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto, GridLength.Auto }) gr.ColumnDefinitions.Add(new ColumnDefinition { Width = x });
      var rot = Ui.Texto(esc.SoPasta ? Tx.G("Pasta:") : Tx.G("Nome:"), 13); rot.VerticalAlignment = VerticalAlignment.Center; gr.Children.Add(rot); nome = Ui.Campo(esc.Nome, double.NaN); nome.HorizontalAlignment = HorizontalAlignment.Stretch; nome.Margin = new Thickness(12, 0, 12, 0); Ui.AutomationNome(nome, rot.Text); Grid.SetColumn(nome, 1); gr.Children.Add(nome);
      if (!esc.SoPasta && esc.Filtros.Count > 0) { var cb = Ui.Lista(esc.Filtros.ConvertAll(x => x[0]), esc.Indice - 1, i => { var antes = esc.Exts; esc.Indice = i + 1; esc.Solto = null; if (esc.Salvar && nome.Text.Trim() != "") { var e = Path.GetExtension(nome.Text.Trim()); var novas = esc.Exts; if (novas.Count > 0 && antes.Exists(x => x.Equals(e, StringComparison.OrdinalIgnoreCase)) && !novas.Exists(x => x.Equals(e, StringComparison.OrdinalIgnoreCase))) nome.Text = nome.Text.Trim().Substring(0, nome.Text.Trim().Length - e.Length) + novas[0]; } Abrir(); }); cb.MaxWidth = 260; cb.Margin = new Thickness(0, 0, 12, 0); Grid.SetColumn(cb, 2); gr.Children.Add(cb); }
      var ok = Ui.Botao(esc.Botao != "" ? esc.Botao : esc.SoPasta ? Tx.G("Selecionar pasta") : esc.Salvar ? Tx.G("Salvar") : Tx.G("Abrir"), Confirmar, true); ok.MinWidth = 110; Grid.SetColumn(ok, 3); gr.Children.Add(ok); var no = Ui.Botao("Cancelar", () => w.Close()); no.MinWidth = 100; no.Margin = new Thickness(8, 0, 0, 0); Grid.SetColumn(no, 4); gr.Children.Add(no);
      var bd = new Border { Child = gr, BorderThickness = new Thickness(0, 1, 0, 0) }; bd.SetResourceReference(Border.BorderBrushProperty, "BordaControle"); bd.SetResourceReference(Border.BackgroundProperty, "Cartao"); Grid.SetRow(bd, 5); raiz.Children.Add(bd);
      if (!esc.Varios) L.SelectionMode = SelectionMode.Single; nome.PreviewKeyDown += (o, e) => { if (e.Key == Key.Enter) { e.Handled = true; Ui.Tentar(Confirmar); } }; L.SelectionChanged += (o, e) => Escreve();
      w.Loaded += (o, e) => { w.Activate(); nome.Focus(); int k = nome.Text.LastIndexOf('.'); nome.Select(0, k > 0 && !esc.SoPasta ? k : nome.Text.Length); };
      // O programa que pediu volta a responder antes de esta janela sumir; senão o Windows passa o foco para outro.
      // Apagar o pedido avisa ao programa que a janela já está na tela.
      w.ContentRendered += (o, e) => { try { File.Delete(esc.Arq); } catch (Exception x) { Dados.Erro(x); } };
      w.Closing += (o, e) => { if (esc.Dono != IntPtr.Zero) EnableWindow(esc.Dono, true); };
    }
    // Um item por vez: na seleção única, limpar e somar gera erro no WPF.
    void Limpar() { if (L.SelectionMode == SelectionMode.Single) L.SelectedItem = null; else L.SelectedItems.Clear(); }
    void Somar(Item i) { if (L.SelectionMode == SelectionMode.Single) L.SelectedItem = i; else L.SelectedItems.Add(i); }
    List<Item> Filtrar(List<Item> l) { if (filtro != "") l = l.FindAll(i => (i.Nome ?? "").IndexOf(filtro, StringComparison.CurrentCultureIgnoreCase) >= 0); return esc == null ? l : l.FindAll(i => i.Pasta || !esc.SoPasta && esc.Passa(i.Nome ?? "")); }
    void Escreve() { if (nome == null || mexendo) return; var l = Sel().FindAll(i => i.Pasta == esc.SoPasta); if (l.Count == 0) return; nome.Text = l.Count == 1 ? l[0].Nome : string.Join(" ", l.ConvertAll(i => "\"" + i.Nome + "\"").ToArray()); }

    string Completo(string n) {
      var i = Sel().Find(x => string.Equals(x.Nome, n, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(x.Cam)); if (i != null && i.Cam.Length > 2 && (i.Cam[1] == ':' || i.Cam.StartsWith("\\\\"))) return i.Cam; n = Environment.ExpandEnvironmentVariables(n);
      if (n.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || n.IndexOfAny(new[] { '*', '?', '<', '>', '|', '"' }) >= 0 || n.IndexOf(':') > 1) throw new Falha("O nome tem caracteres que o Windows não aceita."); if (n.Length > 2 && n[1] == ':' || n.StartsWith("\\\\")) return Path.GetFullPath(n); if (!Real(g.Cam)) throw new Falha("Abra uma pasta do computador para fazer isso."); return Path.GetFullPath(Path.Combine(g.Cam, n));
    }
    // Atalho para pasta entra nela; atalho para arquivo devolve o arquivo, como o Windows faz.
    void Escolhido(string c) { var a = !esc.Atalhos && c.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? Sh.Alvo(c) : null; if (a != null && Directory.Exists(a)) { Ir(a); return; } if (esc.SoPasta) return; nome.Text = Path.GetDirectoryName(c).TrimEnd('\\').Equals(g.Cam.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) ? Path.GetFileName(c) : c; Confirmar(); }
    void Confirmar() {
      string t = nome.Text.Trim(); var ns = new List<string>(); if (t.IndexOf('"') >= 0) foreach (Match m in Regex.Matches(t, "\"([^\"]+)\"")) ns.Add(m.Groups[1].Value); else if (t != "") ns.Add(t); if (!esc.Varios && ns.Count > 1) ns.RemoveRange(1, ns.Count - 1); var r = new List<string>();
      if (esc.SoPasta) { if (ns.Count == 0) { if (!Real(g.Cam)) throw new Falha("Abra uma pasta do computador para fazer isso."); r.Add(g.Cam); } foreach (var n in ns) { var c = Completo(n); if (!Directory.Exists(c)) { if (Path.GetFileName(g.Cam) == n) c = g.Cam; else throw new Falha("O Windows não encontrou \"" + n + "\"."); } r.Add(c); } Fim(r); return; }
      if (ns.Count == 0) { var s = Sel(); if (s.Count == 1 && s[0].Pasta) AbrirItem(s[0]); return; } if (ns.Count == 1 && ns[0].IndexOfAny(new[] { '*', '?' }) >= 0) { esc.Solto = ns[0]; nome.Text = ""; Abrir(); return; }
      if (ns.Count == 1 && (ns[0] == ".." || ns[0].EndsWith("\\") || Directory.Exists(Completo(ns[0])))) { string d = Completo(ns[0]); nome.Text = ""; Ir(d); return; }
      if (esc.Salvar) {
        string c = Completo(ns[0]), e = Path.GetExtension(c); var xs = esc.Exts; if (esc.Ext != "" && !(e.Length > 1 && (xs.Count == 0 || xs.Exists(x => c.EndsWith(x, StringComparison.OrdinalIgnoreCase)) || e.Equals("." + esc.Ext, StringComparison.OrdinalIgnoreCase)))) c += xs.Count > 0 ? xs.Exists(x => x.Equals("." + esc.Ext, StringComparison.OrdinalIgnoreCase)) ? "." + esc.Ext : xs[0] : "." + esc.Ext;
        if (Path.GetFileName(c).IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) throw new Falha("O nome tem caracteres que o Windows não aceita."); if (!Directory.Exists(Path.GetDirectoryName(c))) throw new Falha("O Windows não encontrou \"" + Path.GetDirectoryName(c) + "\".");
        if (File.Exists(c) && esc.Substituir && !Caixa.Perguntar(w, "Substituir o arquivo?", Path.GetFileName(c) + "\n" + Tx.G("Já existe um arquivo com este nome nesta pasta."), Tx.G("Substituir"))) return; r.Add(c); Fim(r); return;
      }
      foreach (var n in ns) { string c = Completo(n); if (!File.Exists(c)) { var xs = esc.Exts; if (esc.Ext != "") xs.Add("." + esc.Ext); foreach (var x in xs) if (File.Exists(c + x)) { c += x; break; } } if (!File.Exists(c) && esc.Existe) throw new Falha("O Windows não encontrou \"" + n + "\"."); if (!esc.Atalhos && c.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) { var a = Sh.Alvo(c); if (a != null && Directory.Exists(a)) { Ir(a); return; } if (a != null && File.Exists(a)) c = a; } r.Add(c); } Fim(r);
    }
    void Fim(List<string> r) {
      string p = esc.SoPasta ? r[0] : Path.GetDirectoryName(r[0]); if (esc.Programa != "") { var u = Ultimas; u.RemoveAll(x => x.StartsWith(esc.Programa + "|")); u.Add(esc.Programa + "|" + p); if (u.Count > 60) u.RemoveRange(0, u.Count - 60); Dados.Gravar("pastas", u); }
      r.Insert(0, esc.Indice.ToString()); File.WriteAllLines(esc.Saida, r, new UTF8Encoding(false)); esc.Codigo = 0; w.Close();
    }
  }
}
