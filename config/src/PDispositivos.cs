using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace Config {
  static class Dispositivos {
    static void Chave(Pg p, StackPanel c, bool? v) { c.Children.Add(v == null ? Ui.Cartao("E702", "Bluetooth", "Nenhum adaptador Bluetooth foi encontrado neste computador", null) : Ui.Cartao("E702", "Bluetooth", v.Value ? "Detectável como \"" + Environment.MachineName + "\"" : null, Ui.Chave(v.Value, x => { Bt.Ligar(x); Ui.Jan.Dispatcher.BeginInvoke((Action)(() => { if (p.Viva) App.Recarregar(); })); }, true))); }
    public static void Raiz(Pg p) {
      var w = p.Add(new WrapPanel { Margin = new Thickness(0, 0, 0, 8) }); var c = p.Add(new StackPanel()); Ladrilho(w, "E710", "Adicionar dispositivo", null, () => App.Abrir(Mapa.Por("bluetooth")));
      Ui.Fundo(() => new KeyValuePair<bool?, List<Aparelho>>(Bt.Ligado(), Bt.Listar(false)), r => { if (!p.Viva) return; Chave(p, c, r.Key); int n = 0; if (r.Key == true) foreach (var a in r.Value) { if (n++ == 3) break; var x = a; var l = Ladrilho(null, Bt.Icone(a), a.Nome, a.Conectado ? "Conectado" : "Emparelhado", () => App.Abrir(Mapa.Por("bluetooth"))); w.Children.Insert(n - 1, l); } }, m => { if (p.Viva) Chave(p, c, null); }); Mapa.Listar(p, "dispositivos");
    }
    static Button Ladrilho(Panel w, string ic, string t, string s, Action a) { var c = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12) }; c.Children.Add(Ui.Icone(ic, 38)); var x = Ui.Texto(t, 14, "Tinta", true); x.Margin = new Thickness(0, 16, 0, 0); x.TextAlignment = TextAlignment.Center; c.Children.Add(x); if (s != null) { var y = Ui.Texto(s, 12, "Tinta2"); y.TextAlignment = TextAlignment.Center; c.Children.Add(y); } foreach (FrameworkElement z in c.Children) z.HorizontalAlignment = HorizontalAlignment.Center; var b = new Button { Style = Ui.E("Linha"), Content = c, Width = 190, Height = 190, Margin = new Thickness(0, 0, 8, 8), Tag = new CornerRadius(4) }; Ui.AutomationNome(b, t); b.Click += (o, e) => Ui.Tentar(a); if (w != null) w.Children.Add(b); return b; }

    public static void Bluetooth(Pg p) {
      var alto = p.Add(new StackPanel()); var lista = p.Add(new StackPanel());
      Ui.Fundo(() => Bt.Ligado(), v => { if (!p.Viva) return; Chave(p, alto, v); if (v != true) return;
        alto.Children.Add(Ui.Cartao("E710", "Adicionar dispositivo", "Coloque o aparelho em modo de pareamento", Ui.Botao("Procurar", b => Procurar(p, lista, b), true))); Listar(p, lista); }, m => { if (p.Viva) alto.Children.Add(Ui.Aviso(m, null, null, "E7BA")); });
    }
    static void Pares(Pg p, StackPanel c, List<Aparelho> l) {
      c.Children.Add(Ui.Secao("Seus dispositivos")); int n = 0;
      foreach (var a in l) { if (!a.Pareado) continue; n++; var x = a; c.Children.Add(Ui.Cartao(Bt.Icone(a), a.Nome, (a.Conectado ? "Conectado" : "Emparelhado") + " · " + Bt.Tipo(a), Ui.Botao("Remover", b => Ui.Dialogo("Remover " + x.Nome + "?", "Para usar esse dispositivo de novo, será preciso emparelhar outra vez.", "Remover", () => Ui.Executar(b, () => Bt.Remover(x), () => { if (p.Viva) App.Recarregar(); }))))); }
      if (n == 0) c.Children.Add(Ui.Aviso("Nenhum dispositivo emparelhado."));
    }
    static void Fim(Pg q, StackPanel c) { var p = new Pg { C = c }; p.Secao("Configurações do dispositivo"); bool v = false; try { v = Bt.Visivel; } catch { } p.Chave("E7B3", "Permitir que outros dispositivos encontrem este computador", null, v, x => Bt.Visivel = x); p.Item("E838", "Enviar ou receber arquivos via Bluetooth", null, null, () => Exec.Abrir("fsquirt.exe")); p.Item("E713", "Mais configurações de Bluetooth", "Painel clássico", null, () => Exec.Abrir("control.exe", "bthprops.cpl")); }
    static void Listar(Pg p, StackPanel c) { c.Children.Clear(); c.Children.Add(Ui.Girando("Carregando dispositivos...")); Ui.Fundo(() => Bt.Listar(false), l => { if (!p.Viva) return; c.Children.Clear(); Pares(p, c, l); Fim(p, c); }, m => { if (!p.Viva) return; c.Children.Clear(); c.Children.Add(Ui.Aviso(m, null, null, "E7BA")); }); }
    static void Procurar(Pg p, StackPanel c, Button b) {
      b.IsEnabled = false; var g = Ui.Girando("Procurando dispositivos próximos, cerca de 10 segundos..."); c.Children.Insert(0, g);
      Ui.Fundo(() => Bt.Listar(true), l => { b.IsEnabled = true; if (!p.Viva) return; c.Children.Clear(); c.Children.Add(Ui.Secao("Encontrados por perto")); int n = 0;
        foreach (var a in l) { if (a.Pareado) continue; n++; var x = a; c.Children.Add(Ui.Cartao(Bt.Icone(a), a.Nome, Bt.Tipo(a), Ui.Botao("Emparelhar", k => { var h = new WindowInteropHelper(Ui.Jan).Handle; Ui.Executar(k, () => Bt.Parear(x, h, Perguntar), () => { Ui.Recado(x.Nome + " foi emparelhado."); if (p.Viva) App.Recarregar(); }); }, true))); }
        if (n == 0) c.Children.Add(Ui.Aviso("Nada novo foi encontrado. Mouses e teclados Bluetooth LE só aparecem no assistente do Windows.")); c.Children.Add(Ui.Cartao("E8A7", "Assistente do Windows", "Para aparelhos Bluetooth LE, TVs e adaptadores sem fio", Ui.Botao("Abrir", () => Exec.Abrir("DevicePairingWizard.exe")))); Pares(p, c, l); }, m => { b.IsEnabled = true; c.Children.Remove(g); Ui.Recado(m); });
    }
    static bool Perguntar(string cod, bool confirmar) {
      bool r = false; var e = new ManualResetEvent(!confirmar); Ui.Jan.Dispatcher.Invoke((Action)(() => Ui.Dialogo("Emparelhar dispositivo", confirmar ? "Este código aparece igual no aparelho?\n\n" + cod : "Digite este código no aparelho:\n\n" + cod, confirmar ? "Sim, conectar" : null, () => { r = true; e.Set(); }, confirmar ? "Cancelar" : "Fechar", () => e.Set()))); return e.WaitOne(90000) && r || !confirmar;
    }

    public static void Impressoras(Pg p) {
      p.Item("E710", "Adicionar uma impressora ou scanner", null, Ui.Botao("Adicionar dispositivo", () => Exec.Abrir("rundll32.exe", "printui.dll,PrintUIEntry /il"), true));
      p.Carregar("Listando impressoras...", () => Wmi.Ler("SELECT Name, Default, WorkOffline, DriverName, PortName FROM Win32_Printer"), (c, l) => { foreach (var d in l) { string n = Wmi.S(d, "Name"), q = n.Replace("\"", ""); var cam = (string)d["__PATH"]; bool pad = Wmi.S(d, "Default") == "True"; c.Children.Add(Ui.Expansor("E749", n, pad ? "Padrão" : Wmi.S(d, "WorkOffline") == "True" ? "Offline" : null, null, k => { if (!pad) k.Children.Add(Ui.Sub("Definir como padrão", null, Ui.Botao("Definir", b => Ui.Executar(b, () => { if (Wmi.Chamar(cam, "SetDefaultPrinter") != 0) throw new Falha("O Windows não trocou a impressora padrão."); }, App.Recarregar)))); k.Children.Add(Ui.Sub("Fila de impressão", null, Ui.Botao("Abrir", () => Exec.Abrir("rundll32.exe", "printui.dll,PrintUIEntry /o /n \"" + q + "\"")))); k.Children.Add(Ui.Sub("Página de teste", null, Ui.Botao("Imprimir", b => Ui.Executar(b, () => Wmi.Chamar(cam, "PrintTestPage"), () => Ui.Recado("Página de teste enviada."))))); k.Children.Add(Ui.Sub("Propriedades", Wmi.S(d, "DriverName"), Ui.Botao("Abrir", () => Exec.Abrir("rundll32.exe", "printui.dll,PrintUIEntry /p /n \"" + q + "\"")))); k.Children.Add(Ui.Sub("Remover", null, Ui.Botao("Remover", () => Ui.Dialogo("Remover " + n + "?", "A impressora sai deste computador. Você pode adicioná-la de novo depois.", "Remover", () => Ui.Fundo(() => Exec.Rodar("rundll32.exe", "printui.dll,PrintUIEntry /dl /q /n \"" + q + "\""), _ => { if (p.Viva) App.Recarregar(); }))))); })); } if (l.Count == 0) c.Children.Add(Ui.Aviso("Nenhuma impressora instalada.")); });
      p.Secao("Preferências"); p.RegT("E749", "Permitir que o Windows gerencie minha impressora padrão", "A padrão passa a ser a última que você usou", @"HKCU\Software\Microsoft\Windows NT\CurrentVersion\Windows", "LegacyDefaultPrinterMode", 0, 0, 1);
    }
    public static void Cameras(Pg p) { p.Carregar("Procurando câmeras...", () => Wmi.Ler("SELECT Name, Status FROM Win32_PnPEntity WHERE PNPClass='Camera' OR PNPClass='Image'"), (c, l) => { foreach (var d in l) c.Children.Add(Ui.Cartao("E722", Wmi.S(d, "Name"), Wmi.S(d, "Status") == "OK" ? "Conectada" : "Com problema", null)); if (l.Count == 0) c.Children.Add(Ui.Aviso("Nenhuma câmera conectada.")); }); p.Ir("p_webcam"); }
    public static void Mouse(Pg p) {
      p.Item("E962", "Botão principal do mouse", null, Ui.Lista(new[] { "Esquerdo", "Direito" }, Win.GetSystemMetrics(23) != 0 ? 1 : 0, i => { Reg.Gravar(@"HKCU\Control Panel\Mouse", "SwapMouseButtons", i.ToString()); Win.SwapMouseButton(i == 1); }));
      p.Item("E8B0", "Velocidade do ponteiro do mouse", null, Ui.Deslizante(1, 20, Win.Spi(0x70, 10), v => Win.SpiGravar(0x71, 0, (IntPtr)v)));
      var m = new int[3]; Win.SpiArr(3, 0, m, 0); p.Chave("E7C9", "Aumentar a precisão do ponteiro", "Muda a velocidade conforme você move o mouse", m[2] != 0, v => { if (!Win.SpiArr(4, 0, v ? new[] { 6, 10, 1 } : new[] { 0, 0, 0 }, 3)) throw new Falha("O Windows recusou a alteração."); });
      p.Secao("Rolagem"); int l = Win.Spi(0x68, 3); p.Item("EC8F", "Rolar com a roda do mouse", null, Ui.Lista(new[] { "Várias linhas por vez", "Uma tela por vez" }, l == -1 ? 1 : 0, i => { Win.SpiGravar(0x69, i == 1 ? -1 : 3, IntPtr.Zero); p.C.Dispatcher.BeginInvoke((Action)App.Recarregar); })); if (l != -1) p.Item("E8CB", "Linhas para rolar por vez", null, Ui.Deslizante(1, 100, Math.Max(1, Math.Min(100, l)), v => Win.SpiGravar(0x69, v, IntPtr.Zero)));
      p.Chave("E7C4", "Rolar janelas inativas ao passar o mouse sobre elas", null, Win.Spi(0x201C, 1) != 0, v => Win.SpiGravar(0x201D, 0, (IntPtr)(v ? 2 : 0))); p.Secao("Configurações relacionadas"); p.Item("E713", "Configurações adicionais do mouse", "Ícones do ponteiro, clique duplo", null, () => Exec.Abrir("control.exe", "main.cpl")); p.Ir("mouseacc");
    }
    public static void Teclado(Pg p) { p.Item("E765", "Atraso na repetição de caracteres", "Maior: demora mais para repetir", Ui.Deslizante(0, 3, Win.Spi(0x16, 1), v => Win.SpiGravar(0x17, v, IntPtr.Zero))); p.Item("E765", "Velocidade de repetição de caracteres", null, Ui.Deslizante(0, 31, Win.Spi(0x0A, 31), v => Win.SpiGravar(0x0B, v, IntPtr.Zero))); p.Item("E765", "Teclado virtual", null, Ui.Botao("Abrir", () => Exec.Abrir("osk.exe"))); p.Ir("tecladoacc"); p.Ir("digitacao"); }
  }
}
