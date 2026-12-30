using System;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace Config {
  // Procura versão nova num processo à parte, que abre, confere e fecha. A barra não carrega nada disso.
  static class Atualiza {
    // Roda no vigia, uma vez por entrada no Windows. Sem internet, fica parado até a rede mudar.
    public static void Vigiar() {
      var t = new Thread(() => {
        try {
          Thread.Sleep(Espera); if (Casca.Op("avisar_versao", "1") != "1") return; using (var mudou = new AutoResetEvent(false)) {
            NetworkAddressChangedEventHandler h = (o, e) => { try { mudou.Set(); } catch { } }; NetworkChange.NetworkAddressChanged += h;
            try { for (int i = 0; i < 40; ) { if (NetworkInterface.GetIsNetworkAvailable()) { i++; using (var p = Process.Start(new ProcessStartInfo(Prog.Exe, "/versao") { UseShellExecute = false })) { p.WaitForExit(); if (p.ExitCode != 2) return; } } mudou.WaitOne(TimeSpan.FromSeconds(Espera * 15 / 1000)); Thread.Sleep(Espera / 8); mudou.Reset(); } } finally { NetworkChange.NetworkAddressChanged -= h; }
          }
        } catch (Exception e) { Dados.Erro(e); }
      }, 256 * 1024) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; t.Start();
    }
#if TESTE
    const int Espera = 8000;
#else
    const int Espera = 40000;
#endif
    // 0 = nada a fazer, 2 = sem internet, 3 = outro problema.
    public static int Rodar(bool agora) {
      bool novo; using (var mx = new Mutex(true, "InterfaceKauanVersao", out novo)) {
        if (!novo) return 0; if (!agora) Versao.Limpar(); Versao.Nova v; try { v = Versao.Buscar(); } catch (WebException e) { if (!agora) return e.Status == WebExceptionStatus.ProtocolError ? 3 : 2; v = null; Prog.Novo(); Falhou("Não foi possível verificar. Confira a internet e tente de novo."); return 2; } catch (Exception e) { Dados.Erro(e); return 3; }
        if (v == null) return 0; if (!agora) while (Jans.TelaCheia()) Thread.Sleep(15000);
        var app = Prog.Novo(); app.ShutdownMode = ShutdownMode.OnExplicitShutdown; if (!agora && !Caixa.Perguntar(null, "Nova versão do KShell UI", string.Format(Tx.G("A versão {0} está disponível. Você está usando a {1}."), v.Numero, Versao.Atual), "Atualizar", "Deixar para depois")) return 0; Baixar(v); return 0;
      }
    }
    static void Falhou(string m) { Caixa.Perguntar(null, "Não foi possível atualizar", m, null, "Fechar"); }
    static void Baixar(Versao.Nova v) {
      bool parar = false; string arq = null, erro = null; var s = new StackPanel(); var t = Ui.Texto("0%"); var b = new ProgressBar { Maximum = 1, Height = 4, BorderThickness = new Thickness(0), Margin = new Thickness(0, 0, 0, 10) }; b.SetResourceReference(Control.ForegroundProperty, "Azul"); b.SetResourceReference(Control.BackgroundProperty, "BordaControle"); s.Children.Add(b); s.Children.Add(t);
      s.Loaded += (o, e) => { var w = Window.GetWindow(s); int ant = -1; new Thread(() => {
        try { arq = Versao.Baixar(v, f => { int n = (int)(f * 100); if (n == ant) return; ant = n; w.Dispatcher.BeginInvoke((Action)(() => { b.Value = f; t.Text = n + "%"; })); }, () => parar); } catch (WebException) { erro = Tx.G("O download foi interrompido. Confira a internet e tente de novo."); } catch (Exception x) { Dados.Erro(x); erro = Ui.Msg(x); } w.Dispatcher.BeginInvoke((Action)w.Close);
      }) { IsBackground = true }.Start(); };
      Caixa.Perguntar(null, string.Format(Tx.G("Baixando a versão {0}"), v.Numero), s, null, "Cancelar"); parar = true; if (erro != null) { Falhou(erro); return; } if (arq == null) return;
      try { Process.Start(new ProcessStartInfo(arq, "/atualizar") { UseShellExecute = !Casca.Admin }); } catch (System.ComponentModel.Win32Exception x) { if (x.NativeErrorCode != 1223) Falhou(x.Message); }
    }
  }
}
