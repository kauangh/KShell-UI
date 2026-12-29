// Janela de abrir e salvar dos outros programas.
// O Windows cria essa janela por COM, dentro do programa que pediu. Esta DLL entra no lugar dela: guarda o que o
// programa configurou, chama Interface.exe /escolher e devolve os arquivos. A janela original é criada junto e recebe
// as mesmas configurações; se algo der errado, ou se o programa usar um recurso que não temos, é ela que abre.
#define UNICODE
#define _UNICODE
#define _WIN32_WINNT 0x0601
#include <windows.h>
#include <shobjidl.h>
#include <shlobj.h>
#include <shlwapi.h>
#include <string>
#include <vector>
using std::wstring;

static HINSTANCE inst;
typedef HRESULT (WINAPI *Fabrica)(REFCLSID, REFIID, void **);
static const GUID ID_ABRIR = {0xDC1C5A9C, 0xE88A, 0x4DDE, {0xA5, 0xA1, 0x60, 0xF8, 0x2A, 0x20, 0xAE, 0xF7}};
static const GUID ID_SALVAR = {0xC0B4E2F3, 0xBA21, 0x4773, {0x8D, 0xBA, 0x33, 0x5E, 0xC9, 0x46, 0xEB, 0x8B}};

static HRESULT Original(REFCLSID c, IUnknown *fora, REFIID i, void **o) {
  wchar_t d[MAX_PATH]; GetSystemDirectoryW(d, MAX_PATH); wcscat(d, L"\\comdlg32.dll"); HMODULE m = LoadLibraryW(d); if (!m) return E_FAIL;
  Fabrica f = (Fabrica)(void *)GetProcAddress(m, "DllGetClassObject"); if (!f) return E_FAIL; IClassFactory *cf = NULL; HRESULT r = f(c, IID_IClassFactory, (void **)&cf); if (FAILED(r)) return r; r = cf->CreateInstance(fora, i, o); cf->Release(); return r;
}
static wstring Texto(LPCWSTR s) { wstring r = s ? s : L""; for (size_t i = 0; i < r.size(); i++) if (r[i] == L'\r' || r[i] == L'\n') r[i] = L' '; return r; }
static wstring Caminho(IShellItem *i) { LPWSTR s = NULL; if (!i) return L""; if (FAILED(i->GetDisplayName(SIGDN_FILESYSPATH, &s)) && FAILED(i->GetDisplayName(SIGDN_DESKTOPABSOLUTEPARSING, &s))) return L""; wstring r = Texto(s); CoTaskMemFree(s); return r; }
static HRESULT Copia(const wstring &s, LPWSTR *o) { if (!o) return E_POINTER; return SHStrDupW(s.c_str(), o); }

// Descreve um arquivo que ainda não existe, para o Windows aceitar o caminho ao salvar.
class Dado : public IFileSystemBindData { LONG n; WIN32_FIND_DATAW d; public:
  Dado() : n(1) { ZeroMemory(&d, sizeof d); d.dwFileAttributes = FILE_ATTRIBUTE_NORMAL; }
  STDMETHODIMP QueryInterface(REFIID i, void **o) { if (i == IID_IUnknown || i == IID_IFileSystemBindData) { *o = this; AddRef(); return S_OK; } *o = NULL; return E_NOINTERFACE; }
  STDMETHODIMP_(ULONG) AddRef() { return InterlockedIncrement(&n); } STDMETHODIMP_(ULONG) Release() { LONG r = InterlockedDecrement(&n); if (!r) delete this; return r; }
  STDMETHODIMP SetFindData(const WIN32_FIND_DATAW *p) { d = *p; return S_OK; } STDMETHODIMP GetFindData(WIN32_FIND_DATAW *p) { *p = d; return S_OK; } virtual ~Dado() {} };
static HRESULT Item(const wstring &c, REFIID i, void **o) {
  HRESULT r = SHCreateItemFromParsingName(c.c_str(), NULL, i, o); if (SUCCEEDED(r)) return r; IBindCtx *b = NULL; if (FAILED(CreateBindCtx(0, &b))) return r; BIND_OPTS op = {sizeof op, 0, STGM_CREATE, 0}; b->SetBindOptions(&op);
  Dado *d = new Dado; b->RegisterObjectParam((LPOLESTR)L"File System Bind Data", d); r = SHCreateItemFromParsingName(c.c_str(), b, i, o); d->Release(); b->Release(); return r;
}

static bool Gravar(const wstring &f, const wstring &t) { int n = WideCharToMultiByte(CP_UTF8, 0, t.c_str(), (int)t.size(), NULL, 0, NULL, NULL); std::string s(n, 0); WideCharToMultiByte(CP_UTF8, 0, t.c_str(), (int)t.size(), &s[0], n, NULL, NULL); HANDLE h = CreateFileW(f.c_str(), GENERIC_WRITE, 0, NULL, CREATE_ALWAYS, FILE_ATTRIBUTE_TEMPORARY, NULL); if (h == INVALID_HANDLE_VALUE) return false; DWORD e; BOOL ok = WriteFile(h, s.data(), n, &e, NULL); CloseHandle(h); return ok; }
static std::vector<wstring> LerLinhas(const wstring &f) { std::vector<wstring> r; HANDLE h = CreateFileW(f.c_str(), GENERIC_READ, FILE_SHARE_READ, NULL, OPEN_EXISTING, 0, NULL); if (h == INVALID_HANDLE_VALUE) return r; DWORD t = GetFileSize(h, NULL), l = 0; std::string s(t, 0); if (t) ReadFile(h, &s[0], t, &l, NULL); CloseHandle(h); int n = MultiByteToWideChar(CP_UTF8, 0, s.data(), (int)l, NULL, 0); wstring w(n, 0); if (n) MultiByteToWideChar(CP_UTF8, 0, s.data(), (int)l, &w[0], n); wstring a; for (int i = 0; i < n; i++) { if (w[i] == L'\n') { if (!a.empty()) r.push_back(a); a.clear(); } else if (w[i] != L'\r') a += w[i]; } if (!a.empty()) r.push_back(a); return r; }

template <class B> class Base : public B {
protected:
  LONG n; B *real; bool salvar, usarReal; wstring titulo, pasta, padrao, nome, ext, botao, chave; std::vector<wstring> filtros, res; UINT indice; struct Ouve { IFileDialogEvents *e; DWORD c; }; std::vector<Ouve> ouve;
public:
  Base(B *r, bool s) : n(1), real(r), salvar(s), usarReal(false), indice(1) {}
  virtual ~Base() { for (size_t i = 0; i < ouve.size(); i++) ouve[i].e->Release(); real->Release(); }
  STDMETHODIMP QueryInterface(REFIID i, void **o) {
    if (!o) return E_POINTER; if (i == IID_IUnknown || i == IID_IModalWindow || i == IID_IFileDialog || i == __uuidof(B)) { *o = static_cast<B *>(this); AddRef(); return S_OK; }
    HRESULT r = real->QueryInterface(i, o); if (SUCCEEDED(r) && i == IID_IFileDialogCustomize) usarReal = true; return r; // botões e listas do próprio programa: só a original tem
  }
  STDMETHODIMP_(ULONG) AddRef() { return InterlockedIncrement(&n); } STDMETHODIMP_(ULONG) Release() { LONG r = InterlockedDecrement(&n); if (!r) delete this; return r; }

  STDMETHODIMP Show(HWND dono) { res.clear(); if (usarReal) return real->Show(dono); wstring antes = nome; for (;;) { int c = Nossa(dono); if (c) nome = antes; if (c == 1) return HRESULT_FROM_WIN32(ERROR_CANCELLED); if (c != 0) { res.clear(); return real->Show(dono); }
      bool ok = true; std::vector<Ouve> l = ouve; for (size_t i = 0; i < l.size(); i++) l[i].e->AddRef(); for (size_t i = 0; i < l.size(); i++) { if (l[i].e->OnFileOk(this) == S_FALSE) ok = false; l[i].e->Release(); } if (ok) { nome = antes; return S_OK; }
      // O programa recusou: a janela volta na mesma pasta, com os mesmos arquivos já escritos.
      pasta = PathDe(res[0]); nome.clear(); for (size_t i = 0; i < res.size(); i++) { wstring a = PathFindFileNameW(res[i].c_str()); nome += res.size() == 1 ? a : (i ? L" \"" : L"\"") + a + L"\""; } res.clear(); } }

  static wstring PathDe(const wstring &c) { size_t k = c.find_last_of(L'\\'); return k == wstring::npos ? c : c.substr(0, k < 3 ? 3 : k); }
  // A janela do Windows avisa quando a pasta inicial aparece. O Firefox só aceita o OK meio segundo depois desse aviso, para um site não roubar o clique.
  void Apareceu() { std::vector<Ouve> l = ouve; for (size_t i = 0; i < l.size(); i++) l[i].e->AddRef(); for (size_t i = 0; i < l.size(); i++) { l[i].e->OnFolderChange(this); l[i].e->Release(); } }
  // 0 = escolheu, 1 = cancelou, 2 = não deu certo
  int Nossa(HWND dono) {
    wchar_t dll[MAX_PATH], prog[MAX_PATH], tmp[MAX_PATH]; GetModuleFileNameW(inst, dll, MAX_PATH); GetModuleFileNameW(NULL, prog, MAX_PATH); wstring exe = PathDe(dll) + L"\\Interface.exe"; if (GetFileAttributesW(exe.c_str()) == INVALID_FILE_ATTRIBUTES || !lstrcmpiW(PathFindFileNameW(prog), L"Interface.exe")) return 2;
    if (!GetTempPathW(MAX_PATH, tmp)) return 2; GUID g; CoCreateGuid(&g); wchar_t id[40]; StringFromGUID2(g, id, 40); wstring ped = wstring(tmp) + L"kshell-" + id + L".txt", sai = wstring(tmp) + L"kshell-" + id + L"-r.txt";
    FILEOPENDIALOGOPTIONS op = 0; real->GetOptions(&op); HWND raiz = dono ? GetAncestor(dono, GA_ROOT) : NULL; wchar_t num[32]; wsprintfW(num, L"%u", (UINT)(UINT_PTR)raiz);
    wstring t = wstring(L"tipo=") + (op & FOS_PICKFOLDERS ? L"pasta" : salvar ? L"salvar" : L"abrir") + L"\ntitulo=" + titulo + L"\npasta=" + pasta + L"\npadrao=" + padrao + L"\nnome=" + nome + L"\next=" + ext + L"\nbotao=" + botao + L"\nprograma=" + PathFindFileNameW(prog) + chave + L"\ndono=" + num;
    if (op & FOS_ALLOWMULTISELECT) t += L"\nvarios=1"; if (op & FOS_FILEMUSTEXIST) t += L"\nexiste=1"; if (op & FOS_OVERWRITEPROMPT) t += L"\nsubstituir=1"; if (op & FOS_NODEREFERENCELINKS) t += L"\natalhos=1"; wsprintfW(num, L"\nindice=%u", indice); t += num; for (size_t i = 0; i < filtros.size(); i++) t += L"\nfiltro=" + filtros[i]; if (!Gravar(ped, t + L"\n")) return 2;
    wstring cmd = L"\"" + exe + L"\" /escolher \"" + ped + L"\" \"" + sai + L"\""; STARTUPINFOW si; PROCESS_INFORMATION pi; ZeroMemory(&si, sizeof si); si.cb = sizeof si; if (!CreateProcessW(exe.c_str(), &cmd[0], NULL, NULL, FALSE, 0, NULL, PathDe(dll).c_str(), &si, &pi)) { DeleteFileW(ped.c_str()); return 2; }
    AllowSetForegroundWindow(pi.dwProcessId); CloseHandle(pi.hThread); bool trava = raiz && IsWindowEnabled(raiz); if (trava) EnableWindow(raiz, FALSE); bool sair = false, viu = false; int cod = 0;
    // O programa continua desenhando a própria janela enquanto a pessoa escolhe. A interface apaga o pedido quando a janela dela aparece.
    for (;;) { DWORD r = MsgWaitForMultipleObjectsEx(1, &pi.hProcess, viu ? INFINITE : 40, QS_ALLINPUT, MWMO_INPUTAVAILABLE); if (!viu && GetFileAttributesW(ped.c_str()) == INVALID_FILE_ATTRIBUTES) { viu = true; Apareceu(); } if (r == WAIT_TIMEOUT) continue; if (r != WAIT_OBJECT_0 + 1) break; MSG m; while (PeekMessageW(&m, NULL, 0, 0, PM_REMOVE)) { if (m.message == WM_QUIT) { sair = true; cod = (int)m.wParam; TerminateProcess(pi.hProcess, 1); break; } TranslateMessage(&m); DispatchMessageW(&m); } if (sair) break; }
    if (trava) EnableWindow(raiz, TRUE); if (sair) PostQuitMessage(cod); else if (raiz) SetForegroundWindow(raiz); DWORD c = 2; if (sair) c = 1; else GetExitCodeProcess(pi.hProcess, &c); CloseHandle(pi.hProcess);
    if (c == 0) { std::vector<wstring> l = LerLinhas(sai); if (l.size() < 2) c = 2; else { indice = _wtoi(l[0].c_str()); res.assign(l.begin() + 1, l.end()); } } DeleteFileW(ped.c_str()); DeleteFileW(sai.c_str()); return c > 1 ? 2 : (int)c;
  }

  STDMETHODIMP SetFileTypes(UINT q, const COMDLG_FILTERSPEC *f) { HRESULT r = real->SetFileTypes(q, f); if (SUCCEEDED(r)) { filtros.clear(); for (UINT i = 0; i < q; i++) { wstring d = Texto(f[i].pszName), p = Texto(f[i].pszSpec); filtros.push_back((d.empty() ? p : d) + L"|" + p); } } return r; }
  STDMETHODIMP SetFileTypeIndex(UINT i) { indice = i; return real->SetFileTypeIndex(i); }
  STDMETHODIMP GetFileTypeIndex(UINT *i) { if (res.empty()) return real->GetFileTypeIndex(i); if (!i) return E_POINTER; *i = indice; return S_OK; }
  STDMETHODIMP Advise(IFileDialogEvents *e, DWORD *c) { HRESULT r = real->Advise(e, c); if (SUCCEEDED(r)) { Ouve o = {e, *c}; e->AddRef(); ouve.push_back(o); } return r; }
  STDMETHODIMP Unadvise(DWORD c) { for (size_t i = 0; i < ouve.size(); i++) if (ouve[i].c == c) { ouve[i].e->Release(); ouve.erase(ouve.begin() + i); break; } return real->Unadvise(c); }
  STDMETHODIMP SetOptions(FILEOPENDIALOGOPTIONS o) { return real->SetOptions(o); } STDMETHODIMP GetOptions(FILEOPENDIALOGOPTIONS *o) { return real->GetOptions(o); }
  STDMETHODIMP SetDefaultFolder(IShellItem *i) { padrao = Caminho(i); return real->SetDefaultFolder(i); } STDMETHODIMP SetFolder(IShellItem *i) { pasta = Caminho(i); return real->SetFolder(i); }
  STDMETHODIMP GetFolder(IShellItem **i) { if (res.empty()) return real->GetFolder(i); return Item(PathDe(res[0]), IID_IShellItem, (void **)i); }
  STDMETHODIMP GetCurrentSelection(IShellItem **i) { return res.empty() ? real->GetCurrentSelection(i) : GetResult(i); }
  STDMETHODIMP SetFileName(LPCWSTR s) { nome = Texto(s); return real->SetFileName(s); } STDMETHODIMP GetFileName(LPWSTR *s) { if (res.empty()) return real->GetFileName(s); return Copia(PathFindFileNameW(res[0].c_str()), s); }
  STDMETHODIMP SetTitle(LPCWSTR s) { titulo = Texto(s); return real->SetTitle(s); }
  STDMETHODIMP SetOkButtonLabel(LPCWSTR s) { wstring b = Texto(s); botao.clear(); for (size_t i = 0; i < b.size(); i++) if (b[i] != L'&') botao += b[i]; return real->SetOkButtonLabel(s); } STDMETHODIMP SetFileNameLabel(LPCWSTR s) { return real->SetFileNameLabel(s); }
  STDMETHODIMP GetResult(IShellItem **i) { if (res.empty()) return real->GetResult(i); return Item(res[0], IID_IShellItem, (void **)i); }
  STDMETHODIMP AddPlace(IShellItem *i, FDAP f) { return real->AddPlace(i, f); } STDMETHODIMP SetDefaultExtension(LPCWSTR s) { ext = Texto(s); return real->SetDefaultExtension(s); }
  STDMETHODIMP Close(HRESULT h) { return real->Close(h); } STDMETHODIMP SetClientGuid(REFGUID g) { wchar_t b[40]; StringFromGUID2(g, b, 40); chave = b; return real->SetClientGuid(g); } STDMETHODIMP ClearClientData() { return real->ClearClientData(); } STDMETHODIMP SetFilter(IShellItemFilter *f) { return real->SetFilter(f); }
};
class Abre : public Base<IFileOpenDialog> { public: Abre(IFileOpenDialog *r) : Base(r, false) {}
  STDMETHODIMP GetResults(IShellItemArray **a) { if (res.empty()) return real->GetResults(a); if (!a) return E_POINTER; *a = NULL; std::vector<LPITEMIDLIST> p; HRESULT r = S_OK; for (size_t i = 0; i < res.size(); i++) { IShellItem *s = NULL; LPITEMIDLIST q = NULL; r = Item(res[i], IID_IShellItem, (void **)&s); if (SUCCEEDED(r)) { r = SHGetIDListFromObject(s, &q); s->Release(); } if (FAILED(r)) break; p.push_back(q); } if (SUCCEEDED(r)) r = SHCreateShellItemArrayFromIDLists((UINT)p.size(), (LPCITEMIDLIST *)&p[0], a); for (size_t i = 0; i < p.size(); i++) ILFree(p[i]); return r; }
  STDMETHODIMP GetSelectedItems(IShellItemArray **a) { return res.empty() ? real->GetSelectedItems(a) : GetResults(a); } };
class Salva : public Base<IFileSaveDialog> { public: Salva(IFileSaveDialog *r) : Base(r, true) {}
  STDMETHODIMP SetSaveAsItem(IShellItem *i) { wstring c = Caminho(i); if (!c.empty()) { pasta = PathDe(c); nome = PathFindFileNameW(c.c_str()); } return real->SetSaveAsItem(i); }
  STDMETHODIMP SetProperties(IPropertyStore *s) { return real->SetProperties(s); } STDMETHODIMP SetCollectedProperties(IPropertyDescriptionList *l, BOOL b) { return real->SetCollectedProperties(l, b); } STDMETHODIMP GetProperties(IPropertyStore **s) { return real->GetProperties(s); } STDMETHODIMP ApplyProperties(IShellItem *i, IPropertyStore *s, HWND h, IFileOperationProgressSink *k) { return real->ApplyProperties(i, s, h, k); } };

class Fab : public IClassFactory { bool salvar; public: Fab(bool s) : salvar(s) {} virtual ~Fab() {}
  STDMETHODIMP QueryInterface(REFIID i, void **o) { if (i == IID_IUnknown || i == IID_IClassFactory) { *o = this; return S_OK; } *o = NULL; return E_NOINTERFACE; } STDMETHODIMP_(ULONG) AddRef() { return 2; } STDMETHODIMP_(ULONG) Release() { return 1; } STDMETHODIMP LockServer(BOOL) { return S_OK; }
  STDMETHODIMP CreateInstance(IUnknown *fora, REFIID i, void **o) {
    if (!o) return E_POINTER; *o = NULL; REFCLSID c = salvar ? ID_SALVAR : ID_ABRIR; if (fora) return Original(c, fora, i, o); IUnknown *u; HRESULT r; if (salvar) { IFileSaveDialog *d = NULL; r = Original(c, NULL, IID_IFileSaveDialog, (void **)&d); if (FAILED(r)) return r; u = new Salva(d); } else { IFileOpenDialog *d = NULL; r = Original(c, NULL, IID_IFileOpenDialog, (void **)&d); if (FAILED(r)) return r; u = new Abre(d); } r = u->QueryInterface(i, o); u->Release(); return r;
  } };
static Fab *fabAbre, *fabSalva;
extern "C" HRESULT WINAPI DllGetClassObject(REFCLSID c, REFIID i, void **o) { if (!o) return E_POINTER; *o = NULL; if (c == ID_ABRIR) return fabAbre->QueryInterface(i, o); if (c == ID_SALVAR) return fabSalva->QueryInterface(i, o); return CLASS_E_CLASSNOTAVAILABLE; }
extern "C" HRESULT WINAPI DllCanUnloadNow() { return S_FALSE; }
extern "C" BOOL WINAPI DllMain(HINSTANCE h, DWORD r, LPVOID) { if (r == DLL_PROCESS_ATTACH) { inst = h; DisableThreadLibraryCalls(h); fabAbre = new Fab(false); fabSalva = new Fab(true); } return TRUE; }
