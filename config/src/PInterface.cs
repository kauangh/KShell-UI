using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Config {
  // Opções da barra de tarefas, do menu Iniciar e do explorador que substituem os do Windows.
  static class Propria {
    static DispatcherTimer adiar;
    // Junta mudanças seguidas em uma reabertura só da barra.
    static void Aplicar() { if (!Casca.Rodando) return; if (adiar == null) { adiar = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; adiar.Tick += (o, e) => { adiar.Stop(); Ui.Tentar(() => Casca.Sinal(77)); }; } adiar.Stop(); adiar.Start(); }
    static void Op(Pg p, string ic, string t, string s, string k, bool padrao, bool reabrir = true) { p.Chave(ic, t, s, Casca.Op(k, padrao ? "1" : "0") == "1", v => { Casca.Por(k, v ? 1 : 0); if (reabrir) Aplicar(); }); }
    static void Es(Pg p, string ic, string t, string s, string k, string padrao, string[] nomes, string[] vals, bool reabrir) { p.Add(Ui.Cartao(ic, t, s, Ui.Lista(nomes, Math.Max(0, Array.IndexOf(vals, Casca.Op(k, padrao))), i => { Casca.Por(k, vals[i]); if (reabrir) Aplicar(); }))); }

    public static void Pagina(Pg p) {
      if (!Casca.Existe) { p.Add(Ui.Aviso("A interface ainda não está instalada. Use o instalador para colocar a barra, o Iniciar e o explorador neste computador.", null, null, "E946")); return; }
      bool on = Casca.Rodando; p.Item(on ? "E73E" : "E7BA", on ? "A interface está ativa" : "A interface está fechada", on ? "Barra, Iniciar e painéis próprios no lugar dos originais" : "O Windows está usando a barra e o Iniciar originais", on ? Ui.Botao("Reabrir", () => Casca.Sinal(77)) : Ui.Botao("Abrir agora", () => { if (!Casca.RodarTarefa()) System.Diagnostics.Process.Start(Casca.Exe("Interface.exe")); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) }; t.Tick += (o, e) => { t.Stop(); if (p.Viva) App.Recarregar(); }; t.Start(); }, true));

      p.Secao("Atualizações"); p.Item("E895", /*~*/"KShell UI " + Versao.Atual, "Compara com a versão publicada no GitHub", Ui.Botao("Verificar atualizações", b => { b.IsEnabled = false; Ui.Fundo(Versao.Buscar, v => { b.IsEnabled = true; if (v == null) { Ui.Recado("Você já está na versão mais nova."); return; } Ui.Dialogo("Nova versão do KShell UI", string.Format(Tx.G("A versão {0} está disponível. Você está usando a {1}."), v.Numero, Versao.Atual), "Atualizar", () => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Casca.Exe("Interface.exe"), "/versao agora") { UseShellExecute = false }), "Deixar para depois"); }, m => { b.IsEnabled = true; Ui.Recado("Não foi possível verificar. Confira a internet e tente de novo."); }); }));
      p.Chave("E7E7", "Avisar quando houver versão nova", "Confere uma vez depois que você entra no Windows", Casca.Op("avisar_versao", "1") == "1", v => Casca.Por("avisar_versao", v ? 1 : 0));

      p.Secao("Idioma");
      var ids = Array.ConvertAll(Tx.Idiomas, x => x[0]); p.Add(Ui.Cartao("F2B7", "Idioma da interface", "Vale para a barra, o Iniciar, os Arquivos, as Configurações e a Universal Store", Ui.Lista(Array.ConvertAll(Tx.Idiomas, x => x[1]), Array.IndexOf(ids, Tx.Id), i => { if (ids[i] == Tx.Id) return; Casca.Por("idioma", ids[i]); Casca.IdiomaDaLoja(ids[i]); Tx.Usar(ids[i]); Casca.RenomearAtalhos(); if (Casca.Rodando) Casca.Sinal(77); App.Reabrir("interface"); })));

      p.Secao("Barra de tarefas");
      Es(p, "E8E3", "Alinhamento", null, "alinhar", "centro", new[] { "Centro", "Esquerda" }, new[] { "centro", "esquerda" }, true);
      Op(p, "E790", "Efeito de translucidez", "Na barra, no Iniciar e nos painéis. Também depende dos efeitos de transparência em Cores", "transp", true);
      Op(p, "E721", "Caixa de pesquisa", null, "busca", true); Op(p, "E7C4", "Botão Visão de tarefas", null, "visao", true); Op(p, "E823", "Segundos no relógio", null, "segundos", false); Op(p, "E71A", "Finalizar tarefa no botão direito", "Fecha à força um programa que travou", "finalizar", true, false);

      p.Secao("Menu Iniciar");
      Es(p, "E8A9", "Exibição de Todos", null, "modo", "Categoria", new[] { "Categoria", "Grade", "Lista" }, new[] { /*~*/"Categoria", /*~*/"Grade", /*~*/"Lista" }, false);
      Op(p, "E81C", "Recomendações", "Aplicativos novos e arquivos abertos há pouco", "recomendar", true, false);

      p.Secao("Arquivos");
      p.Chave("E838", "Abrir pastas no explorador da interface", "Ao abrir uma pasta ou unidade pela área de trabalho ou por outros programas", Casca.Pastas, v => Casca.Pastas = v);
      p.Chave("E8E5", "Usar nas janelas de abrir e salvar", "Os outros programas escolhem arquivos por aqui. Desligue se algum deles tiver problema", Casca.Dialogo, v => Casca.Dialogo = v);
      Es(p, "E8FD", "Exibição das pastas", null, "arqmodo", "Detalhes", new[] { "Detalhes", "Blocos", "Ícones grandes", "Ícones extra grandes" }, new[] { /*~*/"Detalhes", /*~*/"Blocos", "Grandes", "Enormes" }, false);

      if (System.IO.File.Exists(System.IO.Path.Combine(Casca.Dir, Casca.ExeTarefas))) { p.Secao("Gerenciador de Tarefas"); p.Chave("E9D9", "Usar no lugar do gerenciador do Windows", "Vale para Ctrl + Alt + Del, Ctrl + Shift + Esc e o botão direito na barra de tarefas", Casca.Tarefas, v => Casca.Tarefas = v); }

      p.Secao("Ao entrar no Windows");
      p.Carregar("Verificando", () => new[] { Casca.ComWindows, Casca.Substitui, Casca.Bloqueado, Casca.OriginaisAbertos }, (cx, x) => {
        cx.Children.Add(Ui.Cartao("E7B5", "Abrir a interface junto com o Windows", "Como administrador, sem perguntar. A barra original fica escondida desde a entrada", Ui.Chave(x[0], v => Casca.ComWindows = v)));
        bool pede = Casca.Op("bloquear", "0") == "1"; string est = !pede ? "Os dois continuam carregados em segundo plano, sem uso" : !Casca.Rodando ? "Volta a valer quando a interface abrir" : x[3] ? "O bloqueio está ligado, mas o Windows ainda mantém algum deles aberto" : "Bloqueados: nenhum dos dois está em execução";
        cx.Children.Add(Ui.Cartao("E72E", "Impedir que o Iniciar e o Pesquisar originais abram", est, Ui.Chave(pede, v => { Casca.Por("bloquear", v ? 1 : 0); if (!Casca.Bloquear(v && Casca.Rodando)) throw new Falha("O Windows não deixou alterar o bloqueio."); if (v && Casca.Rodando) Casca.Encerrar(); }, true)));
        cx.Children.Add(Ui.Cartao("E8AB", "Usar no lugar do Explorer inteiro", "Também troca a área de trabalho. Alguns recursos do Windows param", Trocar(x[1])));
      });
      if (on) { p.Secao("Voltar"); p.Item("E7A7", "Voltar para a barra do Windows", "Fecha a interface e libera o Iniciar e o Pesquisar originais", Ui.Botao("Voltar", () => { Casca.Sinal(78); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; t.Tick += (o, e) => { t.Stop(); if (p.Viva) App.Recarregar(); }; t.Start(); })); }
    }
    static FrameworkElement Trocar(bool on) {
      return on ? Ui.Botao("Voltar ao Explorer", () => { Casca.Substitui = false; Casca.Por("inteiro", 0); Ui.Recado("Pronto. Na próxima entrada o Explorer volta."); App.Recarregar(); }) : Ui.Botao("Usar ao entrar", () => Ui.Dialogo("Usar no lugar do Explorer?", Tx.G("Na próxima vez que você entrar, a interface abre no lugar do Explorer, com área de trabalho própria.") + "\n\n" + Tx.G("Param de funcionar: Configurações original, Segurança do Windows, avisos na tela e Windows + V.") + "\n\n" + Tx.G("Para voltar, segure Shift ao entrar, use esta página, ou execute explorer.exe pelo Gerenciador de Tarefas (Ctrl + Shift + Esc)."), "Usar ao entrar", () => { Casca.Substitui = true; Casca.Por("inteiro", 1); Ui.Recado("Pronto. Saia da conta e entre de novo para usar."); App.Recarregar(); }));
    }
  }
}
