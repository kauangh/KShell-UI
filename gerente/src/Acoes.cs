using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Config {
  // O que se pode fazer com um processo.
  static class Agir {
    static void Matar(List<Proc> l) { string erro = null; int ok = 0; foreach (var p in l) try { Nt.Finalizar(p.Pid); ok++; } catch (Exception e) { erro = Ui.Msg(e); } Motor.Agora(); if (ok == 0 && erro != null) throw new Falha(erro); }
    public static void Finalizar(List<Proc> l, string nome, bool perguntar) {
      if (l.Count == 0) return; if (l.Exists(p => p.Pid <= 4)) throw new Falha("O Windows não permite finalizar este processo."); bool critico = l.Exists(p => p.F.Critico);
      if (critico) { var cx = new CheckBox { Content = "Abandonar o que não foi salvo e desligar", Margin = new Thickness(0, 14, 0, 0) }; var s = new StackPanel(); s.Children.Add(Ui.Texto("Finalizar este processo faz o Windows parar de funcionar ou desligar na hora. O que não foi salvo será perdido.")); s.Children.Add(cx); if (!Caixa.Perguntar(string.Format(Tx.G("Finalizar o processo do sistema {0}?"), nome), s, "Finalizar mesmo assim", null, () => cx.IsChecked == true)) return; }
      else if (perguntar && !Caixa.Perguntar(string.Format(Tx.G("Finalizar {0}?"), nome), "Se um programa aberto usa este processo, ele será fechado e o que não foi salvo será perdido.", "Finalizar processo")) return;
      Matar(l);
    }
    public static List<Proc> Arvore(Proc p) { var l = new List<Proc> { p }; var f = Motor.Ultima; for (int i = 0; i < l.Count; i++) foreach (var x in f.Procs) if (x.Pid > 4 && x.Pai == l[i].Pid && x.Criado >= l[i].Criado && !l.Contains(x)) l.Add(x); return l; }
    public static void FinalizarArvore(Proc p) { var l = Arvore(p); if (Caixa.Perguntar(string.Format(Tx.G("Finalizar a árvore de processos de {0}?"), p.Nome), string.Format(Tx.G("Serão finalizados {0} processos. O que não foi salvo neles será perdido."), l.Count), "Finalizar árvore")) Finalizar(l, p.Nome, false); }
    public static void Eficiencia(List<Proc> l) { bool v = !l.TrueForAll(p => p.Eficiente); if (v && !Caixa.Perguntar(string.Format(Tx.G("Ligar o modo de eficiência para {0}?"), l[0].Titulo), "Reduz a prioridade do processo e poupa energia, mas pode deixar alguns programas instáveis ou lentos.", "Ligar o modo de eficiência")) return; string erro = null; int ok = 0; foreach (var p in l) try { Nt.Eficiencia(p.Pid, v); ok++; } catch (Exception e) { erro = Ui.Msg(e); } Motor.Agora(); if (ok == 0 && erro != null) throw new Falha(erro); }
    public static bool PodeEficiencia(Proc p) { return p != null && p.Pid > 4 && !p.F.Critico && Win.Build >= 16299 && !Telas.DoWindows(p); }
    public static void Despejo(Proc p) { string f = Path.Combine(Path.GetTempPath(), Path.GetFileNameWithoutExtension(p.Nome) + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".dmp"); Ui.Recado("Criando o arquivo de despejo. Pode demorar."); Ui.Fundo(() => { using (var s = File.Create(f)) Nt.Com(p.Pid, 0x450, h => { if (!Nt.MiniDumpWriteDump(h, p.Pid, s.SafeFileHandle, 0x1806, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero)) throw Nt.Erro(); }); return f; }, x => Ui.Recado(Tx.G("Arquivo de despejo criado em ") + x), m => { try { File.Delete(f); } catch { } Ui.Recado(m); }); }
    static readonly int[] Classes = { 0x100, 0x80, 0x8000, 0x20, 0x4000, 0x40 };
    public static void Prioridade(Proc p, int c) { if (!Caixa.Perguntar(string.Format(Tx.G("Alterar a prioridade de {0}?"), p.Nome), "Mudar a prioridade de alguns processos pode deixar o sistema instável.", "Alterar prioridade")) return; Nt.Com(p.Pid, 0x1200, h => { if (!Nt.SetPriorityClass(h, c)) throw Nt.Erro(); }); Motor.Agora(); }
    public static string NomePrioridade(int c) { return c == 0x100 ? Tx.G("Tempo real") : c == 0x80 ? Tx.G("Alta") : c == 0x8000 ? Tx.G("Acima do normal") : c == 0x20 ? Tx.G("Normal") : c == 0x4000 ? Tx.G("Abaixo do normal") : c == 0x40 ? Tx.G("Baixa") : ""; }
    public static int PrioridadeDe(int pid) { var h = Nt.OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return 0; try { return Nt.GetPriorityClass(h); } finally { Nt.CloseHandle(h); } }
    public static void Afinidade(Proc p) {
      IntPtr a = IntPtr.Zero, s = IntPtr.Zero; Nt.Com(p.Pid, 0x1000, h => { if (!Nt.GetProcessAffinityMask(h, out a, out s)) throw Nt.Erro(); }); var g = new WrapPanel(); var l = new List<CheckBox>(); long ma = (long)a, ms = (long)s; for (int i = 0; i < 64; i++) if ((ms >> i & 1) != 0) { var c = new CheckBox { Content = "CPU " + i, IsChecked = (ma >> i & 1) != 0, Width = 92, Margin = new Thickness(0, 0, 8, 8), Tag = i }; l.Add(c); g.Children.Add(c); }
      var cx = new StackPanel(); cx.Children.Add(Fab.Em(Ui.Texto("Escolha os processadores que podem executar este processo."), 0, 0, 0, 14)); cx.Children.Add(new ScrollViewer { MaxHeight = 300, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = g, Focusable = false }); long n = 0; if (!Caixa.Perguntar(string.Format(Tx.G("Afinidade de {0}"), p.Nome), cx, "Aplicar", null, () => { n = 0; foreach (var c in l) if (c.IsChecked == true) n |= 1L << (int)c.Tag; return n != 0; })) return; Nt.Com(p.Pid, 0x1200, h => { if (!Nt.SetProcessAffinityMask(h, (IntPtr)n)) throw Nt.Erro(); });
    }
    public static void Suspender(Proc p, bool v) { if (v && !Caixa.Perguntar(string.Format(Tx.G("Suspender {0}?"), p.Nome), "O programa fica congelado até você retomar.", "Suspender")) return; Nt.Com(p.Pid, 0x800, h => { if (v) Nt.NtSuspendProcess(h); else Nt.NtResumeProcess(h); }); Motor.Agora(); }
    public static void ReiniciarExplorer() { foreach (var x in Process.GetProcessesByName("explorer")) try { x.Kill(); x.WaitForExit(3000); } catch { } System.Threading.Thread.Sleep(600); if (Process.GetProcessesByName("explorer").Length == 0) Sh.Comum_("explorer.exe"); Motor.Agora(); }
    public static void Pesquisar(Proc p) { Sh.Comum_("https://www.bing.com/search?q=" + Uri.EscapeDataString(p.Nome + (p.F.Desc != "" && p.F.Desc != p.Nome ? " " + p.F.Desc : ""))); }

    public static void NovaTarefa() {
      var c = Ui.Campo("", double.NaN); Ui.AutomationNome(c, Tx.G("Abrir")); c.Loaded += (o, e) => c.Dispatcher.BeginInvoke((Action)(() => c.Focus()), System.Windows.Threading.DispatcherPriority.Input); var ad = new CheckBox { Content = "Criar esta tarefa com privilégios administrativos", Margin = new Thickness(0, 14, 0, 0), IsEnabled = Casca.Admin }; var er = Ui.Texto("", 12, "TintaAzul"); er.Visibility = Visibility.Collapsed; er.Margin = new Thickness(0, 8, 0, 0); var d = new DockPanel(); d.Children.Add(Fab.Em(Fab.Doca(Ui.Botao("Procurar", () => { var o = new Microsoft.Win32.OpenFileDialog { Filter = Tx.G("Programas") + "|*.exe;*.msi;*.bat;*.cmd;*.lnk;*.msc|" + Tx.G("Todos os arquivos") + "|*.*" }; if (o.ShowDialog() == true) c.Text = "\"" + o.FileName + "\""; }), Dock.Right), 8)); d.Children.Add(c); var s = new StackPanel(); s.Children.Add(Fab.Em(Ui.Texto("Digite o nome de um programa, pasta, documento ou site."), 0, 0, 0, 12)); s.Children.Add(d); s.Children.Add(er); s.Children.Add(ad);
      Caixa.Perguntar(Tx.G("Criar nova tarefa"), s, "OK", null, () => { try { if (c.Text.Trim() == "") return false; Rodar(c.Text.Trim(), ad.IsChecked == true); return true; } catch (Exception e) { er.Text = Ui.Msg(e); er.Visibility = Visibility.Visible; c.Focus(); c.SelectAll(); return false; } });
    }
    public static void Rodar(string q, bool admin) {
      string x = Environment.ExpandEnvironmentVariables(q), f, a; if (File.Exists(x) || Directory.Exists(x)) { f = x; a = ""; } else if (x.StartsWith("\"")) Exec.Separar(x, out f, out a); else { f = x; a = ""; int i = -1; while ((i = x.IndexOf(' ', i + 1)) > 0) { if (File.Exists(x.Substring(0, i))) { f = x.Substring(0, i); a = x.Substring(i + 1); break; } } if (f == x && x.IndexOf(' ') > 0 && x.IndexOf("://", StringComparison.Ordinal) < 0 && !x.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) { int e = x.IndexOf(' '); f = x.Substring(0, e); a = x.Substring(e + 1); } }
      if (admin || !Casca.Admin) Sh.Abrir(f, a, null, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)); else Sh.Comum_(f, a, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
    }

    public static void Menu(Tabela t, Proc p, List<Proc> todos, string nome, Nt.Janela jan, bool detalhes) {
      var m = Mn.Novo(); bool vive = p.Pid > 4, tem = p.F.Caminho != "";
      if (jan != null) { Mn.Item(m, "Alternar para", "E8A7", () => { Nt.Ativar(jan.H); if (Casca.Op("tm_minimizar", "0") == "1") Janela.Eu.WindowState = WindowState.Minimized; }); Mn.Item(m, "Minimizar", "E921", () => Nt.ShowWindowAsync(jan.H, 6)); Mn.Item(m, "Fechar a janela", "E8BB", () => Nt.PostMessage(jan.H, 0x112, (IntPtr)0xF060, IntPtr.Zero)); Mn.Traco(m); }
      if (p.Nome.Equals("explorer.exe", StringComparison.OrdinalIgnoreCase)) Mn.Item(m, "Reiniciar", "E777", ReiniciarExplorer);
      Mn.Item(m, "Finalizar tarefa", "E711", () => Finalizar(todos, nome, detalhes), vive, "Del"); if (detalhes) Mn.Item(m, "Finalizar árvore de processos", null, () => FinalizarArvore(p), vive);
      Mn.Item(m, "Modo de eficiência", "E8BE", () => Eficiencia(todos), PodeEficiencia(p), null, p.Eficiente); if (detalhes) { Mn.Item(m, p.Suspenso ? "Retomar" : "Suspender", p.Suspenso ? "E768" : "E769", () => Suspender(p, !p.Suspenso), vive && !p.F.Critico); var pr = Mn.Item(m, "Definir prioridade", null, null, vive); int at = PrioridadeDe(p.Pid); foreach (int c in Classes) { int k = c; Mn.Item(pr, NomePrioridade(c), null, () => Prioridade(p, k), true, null, c == at); } Mn.Item(m, "Definir afinidade", null, () => Afinidade(p), vive); }
      Mn.Traco(m); Mn.Item(m, "Criar arquivo de despejo", null, () => Despejo(p), vive); if (!detalhes) Mn.Item(m, "Ir para detalhes", null, () => Janela.Eu.IrPara("detalhes", p.Chave)); if (p.Servs != null) Mn.Item(m, "Ir para serviços", null, () => Janela.Eu.IrPara("servicos", p.Servs[0].Nome));
      Mn.Traco(m); Mn.Item(m, "Abrir local do arquivo", "E838", () => Sh.Mostrar(p.F.Caminho), tem); Mn.Item(m, "Pesquisar online", "E721", () => Pesquisar(p)); Mn.Item(m, "Copiar", "E8C8", () => Clipboard.SetText(t.Atual == null ? p.Nome : string.Join("\t", t.Atual.T).Trim())); Mn.Item(m, "Propriedades", "E946", () => Sh.Propriedades(p.F.Caminho), tem); Mn.Mostrar(m, t);
    }
  }
}
