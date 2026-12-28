using System;
using System.Collections.Generic;
using System.Windows;

namespace Config {
  // Tamanho da tela lido na hora. Os valores do WPF ficam guardados e podem estar velhos logo depois de uma troca.
  static class Telas {
    static readonly double fator = SystemParameters.PrimaryScreenWidth / Math.Max(1, Win.GetSystemMetrics(0));
    public static double L { get { return Win.GetSystemMetrics(0) * fator; } } public static double A { get { return Win.GetSystemMetrics(1) * fator; } }
    // Escala escolhida no Windows. -1 quando não dá para saber.
    static int Escala() {
#if TESTE
      try { var f = System.IO.Path.Combine(Dados.Pasta, "escala.txt"); if (System.IO.File.Exists(f)) return int.Parse(System.IO.File.ReadAllText(f).Trim()); } catch { }
#endif
      try { List<int> o; int a, r; return Tela.Escala(out o, out a, out r) && a >= 0 && a < o.Count ? o[a] : -1; } catch { return -1; }
    }
    static readonly int escala0 = Escala(); static int vezes; static string antes = Medida();
    public static void Iniciar() { if (escala0 < -1 || fator <= 0 || antes == "") throw new InvalidOperationException(); } static string Medida() { return Win.GetSystemMetrics(0) + "x" + Win.GetSystemMetrics(1); }
    // Verdadeiro uma vez a cada mudança de resolução.
    public static bool Mudou() { var m = Medida(); if (m == antes) return false; antes = m; return true; }
    // A escala vale para o processo inteiro desde que ele abre, por isso pede reabertura. Espera duas leituras iguais.
    static int ultima = -1; public static bool EscalaMudou() { int e = Escala(); if (e < 0 || escala0 < 0 || e == escala0) { vezes = 0; return false; } if (e != ultima) { ultima = e; vezes = 0; return false; } return ++vezes >= 1; }
  }
}
