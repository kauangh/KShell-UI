#if TESTE
using System;
using System.Collections.Generic;
namespace Config {
  // Só para ver as telas no simulador, que tem poucos processos e nenhum contador.
  static class Falso {
    static readonly Random r = new Random(4);
    public static void Completar(Foto f, int v) {
      Func<int, int, string, string, double, long, string, Proc> p = (id, pai, n, d, c, m, j) => { var x = new Proc { Pid = id, Pai = pai, Nome = n, Criado = 5 + id, Chave = id + "/f", Sessao = 1, Threads = 12, Handles = 300, Mem = m << 20, Ws = m << 20, Tempo = (long)(1e8 + v * c * 1e5), Cpu = c * (.5 + r.NextDouble()), Disco = c * 2e5, Rede = c * 9e5, Gpu = c / 3, Motor = "GPU 0 - 3D", F = new Ficha { Desc = d, Editor = "Editora de teste", Usuario = "kauan", Arq = "x64", Caminho = @"C:\teste\" + n, Pronta = true } }; if (j != null) x.Jans = new List<Nt.Janela> { new Nt.Janela { Titulo = j, Pid = id } }; f.Procs.Add(x); f.Por[id] = x; return x; };
      p(90001, 1, "firefox.exe", "Firefox", 6, 420, "GitHub - KShell UI - Mozilla Firefox"); for (int i = 2; i < 14; i++) p(90000 + i, 90001, "firefox.exe", "Firefox", i * .3, 40 + i * 14, null); p(90030, 1, "Code.exe", "Editor de Teste", 1, 310, "Painel.cs - Editor"); p(90031, 90030, "Code.exe", "Editor de Teste", 9, 510, null); p(90032, 90030, "node.exe", "Node.js", 2, 120, null); p(90040, 1, "PIWIS.exe", "PIWIS", 0, 240, "PIWIS").Travado = true; p(90050, 1, "OneDrive.exe", "OneDrive", 0, 60, null); p(90051, 1, "Atualizador.exe", "Atualizador", 0, 12, null).Suspenso = true; p(90052, 1, "Buscador.exe", "Buscador", 0, 22, null).Eficiente = true; for (int i = 0; i < 25; i++) p(90100 + i, 1, "svc" + i + ".exe", "Processo de teste " + (i + 1), i % 7 == 0 ? .4 : 0, 3 + i * 5, null); f.Por[90100].F.Critico = true;
      f.Discos.Clear(); f.Discos.Add(new Disco { Id = "0", Letras = "C: D:", Modelo = "Disco NVMe de teste", Tipo = /*~*/"SSD (NVMe)", Tamanho = 1000204886016, Ativo = 12 + r.Next(30), Le = r.Next(90000000), Grava = r.Next(40000000), Resp = .4, Sistema = true }); f.Discos.Add(new Disco { Id = "1", Letras = "E:", Modelo = "Disco rígido de teste", Tipo = "HDD", Tamanho = 2000398934016, Ativo = r.Next(6) }); f.DiscoPct = f.Discos[0].Ativo;
      if (f.Redes.Count == 0) f.Redes.Add(new Adaptador { Id = "{A}", Nome = "Ethernet", Modelo = "Placa de rede de teste", Ipv4 = "192.168.0.10", Veloc = 1000000000 }); f.Redes[0].Envia = r.Next(3000000); f.Redes[0].Recebe = r.Next(38000000); f.RedePct = 2; f.Placas.Clear(); var g = new Placa { Luid = "0x0_0x1", Nome = "Placa de vídeo de teste", MemTotal = 8L << 30, SharedTotal = 16L << 30, Mem = 2300L << 20, Shared = 400L << 20, Versao = "32.0.15.6614", Data = "11-5-2026", Uso = 20 + r.Next(20) }; g.Motores["3D"] = g.Uso; g.Motores["Copy"] = r.Next(9); g.Motores["VideoDecode"] = r.Next(14); f.Placas.Add(g); f.GpuPct = g.Uso; if (f.Cpu < 1) f.Cpu = 8 + r.Next(20); f.NProcs = f.Procs.Count;
    }
  }
}
#endif
