using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Config {
  // Janela Executar (Windows + R). A do Windows depende do Explorer; esta funciona com ou sem ele.
  class Executar : Painel {
    static Executar eu; readonly TextBox campo; readonly TextBlock erro; List<string> antes; int pos; readonly StackPanel tudo = new StackPanel();
    public static void Mostrar() { if (eu == null) eu = new Executar(); if (eu.IsVisible) eu.Focado(); else eu.Abrir(); }
    // Na primeira vez, aproveita o que a pessoa já tinha usado no Executar do Windows.
    static List<string> Historico() { var l = Dados.Ler("executar"); if (l != null) return l; l = new List<string>(); const string k = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\RunMRU"; foreach (char c in Reg.Texto(k, "MRUList")) { var v = Reg.Texto(k, c.ToString()); if (v.EndsWith("\\1")) v = v.Substring(0, v.Length - 2); if (v != "") l.Add(v); } return l; }

    Executar() : base(440, 280) {
      antes = Historico(); Title = "Executar";
      var s = tudo; var a = new StackPanel { Margin = new Thickness(24, 20, 24, 20) }; a.Children.Add(Fab.Em(Ui.Texto("Executar", 20, "Tinta", true), 0, 0, 0, 8)); a.Children.Add(Ui.Texto("Digite o nome de um programa, pasta, documento ou site.", 13, "Tinta2"));
      campo = Ui.Campo("", double.NaN); campo.HorizontalAlignment = HorizontalAlignment.Stretch; Ui.AutomationNome(campo, "Executar"); var linha = new DockPanel { Margin = new Thickness(0, 14, 0, 0) }; Button lista = null; lista = Fab.Leve(Ui.Icone("E70D", 12), () => Usados(lista), 34, 32, "Recentes"); linha.Children.Add(Fab.Doca(Fab.Em(lista, 6), Dock.Right)); linha.Children.Add(campo); a.Children.Add(linha);
      erro = Ui.Texto("", 12, "TintaAzul"); erro.Visibility = Visibility.Collapsed; a.Children.Add(Fab.Em(erro, 0, 10)); a.Children.Add(Fab.Em(Ui.Texto("Ctrl + Shift + Enter abre como administrador", 12, "Tinta2"), 0, 10)); s.Children.Add(a);
      var g = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 }; var ok = Ui.Botao("Abrir", () => Rodar(false), true); g.Children.Add(Fab.Em(ok, 0, 0, 4)); var no = Ui.Botao("Cancelar", Fechar); g.Children.Add(Fab.Em(no, 4, 0, 4)); g.Children.Add(Fab.Em(Ui.Botao("Procurar", Procurar), 4)); var r = new Border { Child = g, Padding = new Thickness(24, 18, 24, 18) }; r.SetResourceReference(Border.BackgroundProperty, "Rodape"); s.Children.Add(r); Corpo.Children.Add(s);
      PreviewKeyDown += (o, e) => {
        if (e.Key == Key.Enter && !no.IsKeyboardFocused) Ui.Tentar(() => Rodar(Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift)));
        else if (campo.IsKeyboardFocused && (e.Key == Key.Down || e.Key == Key.Up) && antes.Count > 0) { pos = Math.Max(0, Math.Min(antes.Count - 1, pos + (e.Key == Key.Down ? 1 : -1))); Por(antes[pos]); } else return; e.Handled = true;
      };
    }
    void Por(string t) { campo.Text = t; campo.Focus(); campo.SelectAll(); }
    void Usados(UIElement b) { var m = Mn.Novo(); for (int i = 0; i < antes.Count && i < 12; i++) { var x = antes[i]; Mn.Item(m, x.Replace("_", "__"), null, () => Por(x)); } if (antes.Count == 0) return; Prender = true; m.Closed += (o, e) => Prender = false; Mn.Mostrar(m, b, System.Windows.Controls.Primitives.PlacementMode.Bottom); }
    protected override void Preparar() { antes = Historico(); pos = 0; campo.Text = antes.Count > 0 ? antes[0] : ""; erro.Visibility = Visibility.Collapsed; }
    protected override void Colocar() { tudo.Measure(new Size(438, 2000)); Height = tudo.DesiredSize.Height + 2; Left = Tx.Direita ? TelaL - Width - 12 : 12; Top = Base - Height; }
    protected override void Focado() { campo.Focus(); Keyboard.Focus(campo); campo.SelectAll(); }
    void Procurar() { Prender = true; Topmost = false; var d = new Microsoft.Win32.OpenFileDialog { Filter = Tx.G("Programas") + "|*.exe;*.msi;*.bat;*.cmd;*.lnk;*.msc|" + Tx.G("Todos os arquivos") + "|*.*" }; bool ok = d.ShowDialog(this) == true; Topmost = true; Activate(); Prender = false; if (ok) Por("\"" + d.FileName + "\""); }
    void Rodar(bool admin) {
      string q = campo.Text.Trim(); if (q == "") return; try { Prog.Executar(q, admin); } catch (Exception e) { erro.Text = Ui.Msg(e); erro.Visibility = Visibility.Visible; Colocar(); campo.Focus(); campo.SelectAll(); return; }
      antes.RemoveAll(x => x.Equals(q, StringComparison.OrdinalIgnoreCase)); antes.Insert(0, q); if (antes.Count > 26) antes.RemoveRange(26, antes.Count - 26); Dados.Gravar("executar", antes); Fechar();
    }
  }
}
