using System;
using System.Globalization;

namespace Config {
  // Digitar uma letra vai para o próximo item que começa com ela; repetindo, passa pelos seguintes e volta ao primeiro.
  // Digitar várias letras depressa procura o nome inteiro.
  class Letras {
    string b = ""; DateTime q;
    public bool Digitando { get { return b != "" && (DateTime.Now - q).TotalMilliseconds < 1000; } }
    public int Achar(string t, int atual, int n, Func<int, string> nome) {
      if (string.IsNullOrEmpty(t) || char.IsControl(t[0]) || n == 0) return -1; if (!Digitando) b = ""; if (b == "" && t == " ") return -1; q = DateTime.Now; b += t; bool mesma = b.Replace(t, "") == ""; string s = mesma ? t : b; var c = CultureInfo.CurrentCulture.CompareInfo;
      int ini = mesma ? atual + 1 : Math.Max(atual, 0); for (int k = 0; k < n; k++) { int i = (ini + k) % n; if (c.IsPrefix(nome(i) ?? "", s, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace)) return i; } return -1;
    }
  }
}
