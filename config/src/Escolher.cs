using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Config {
  // Escolha de arquivos pela interface. Sem ela instalada (a Universal Store sozinha), usa a janela do Windows.
  static class Escolher {
    [DllImport("user32.dll")] static extern bool EnableWindow(IntPtr h, bool on);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int p);
    public static string[] Arquivos(Window dona, string filtro, bool varios = false) {
      string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Interface", "Interface.exe"); if (File.Exists(exe)) try { int c; var r = Nossa(exe, dona, filtro, varios, out c); if (c == 0) return r; if (c == 1) return null; } catch (Exception) { }
      var d = new Microsoft.Win32.OpenFileDialog { Filter = filtro, Multiselect = varios }; return d.ShowDialog(dona) == true ? d.FileNames : null;
    }
    static string[] Nossa(string exe, Window dona, string filtro, bool varios, out int cod) {
      string b = Path.Combine(Path.GetTempPath(), "kshell-" + Guid.NewGuid().ToString("N")), ped = b + ".txt", sai = b + "-r.txt"; var h = dona == null ? IntPtr.Zero : new WindowInteropHelper(dona).Handle; var l = new List<string> { "tipo=abrir", "existe=1", "varios=" + (varios ? 1 : 0), "programa=" + Path.GetFileName(Process.GetCurrentProcess().MainModule.FileName) + filtro.GetHashCode(), "dono=" + h.ToInt64() }; var f = filtro.Split('|'); for (int i = 0; i + 1 < f.Length; i += 2) l.Add("filtro=" + f[i] + "|" + f[i + 1]);
      File.WriteAllLines(ped, l.ToArray(), new UTF8Encoding(false)); try {
        var p = new Process { StartInfo = new ProcessStartInfo(exe, "/escolher \"" + ped + "\" \"" + sai + "\"") { UseShellExecute = false }, EnableRaisingEvents = true }; var q = new DispatcherFrame(); p.Exited += (o, e) => q.Continue = false; p.Start(); try { AllowSetForegroundWindow(p.Id); } catch { }
        if (h != IntPtr.Zero) EnableWindow(h, false); try { Dispatcher.PushFrame(q); } finally { if (h != IntPtr.Zero) EnableWindow(h, true); if (dona != null) dona.Activate(); }
        p.WaitForExit(); cod = p.ExitCode; if (cod != 0) return null; var r = new List<string>(File.ReadAllLines(sai, Encoding.UTF8)); r.RemoveAt(0); return r.ToArray();
      } finally { foreach (var x in new[] { ped, sai }) try { File.Delete(x); } catch { } }
    }
  }
}
