using System;
using System.Collections.Generic;

namespace Config {
  class Pag { public string Id, Pai, Titulo, Sub, Icone, Uri, Win; public Action<Pg> Montar; }

  static class Mapa {
    public static readonly List<Pag> Todas = new List<Pag>(); static readonly Dictionary<string, Pag> id = new Dictionary<string, Pag>(), win = new Dictionary<string, Pag>();
    public static Pag Por(string i) { return id[i]; } public static bool Tem(string i) { return id.ContainsKey(i); }
    public static Pag PorWin(string w) { Pag p; return win.TryGetValue(w, out p) ? p : null; }
    public static IEnumerable<Pag> Filhas(string pai) { foreach (var p in Todas) if (p.Pai == pai) yield return p; }
    static string pai;
    // Páginas que não existem no Windows 10, e as que têm outro endereço nele. Conferido na versão 21H2.
    static readonly HashSet<string> So11 = new HashSet<string> { /*~*/"componentes", /*~*/"ia", /*~*/"iluminacao", /*~*/"entrada", /*~*/"appsavancado", /*~*/"acoes", /*~*/"chaves", /*~*/"modoxbox", /*~*/"tonalidade", /*~*/"auditivos", "p_downloadsFolder", "p_musicLibrary", "p_graphicsCaptureWithoutBorder", "p_graphicsCaptureProgrammatic", "p_systemAIModels" };
    static readonly Dictionary<string, string> No10 = new Dictionary<string, string> { { /*~*/"dispositivos", "connecteddevices" }, { /*~*/"acessibilidade", "easeofaccess-display" }, { /*~*/"cameras", "connecteddevices" }, { /*~*/"teclado", "typing" }, { /*~*/"redeavancada", "network-status" }, { /*~*/"instalados", "appsfeatures" }, { /*~*/"efeitos", "easeofaccess-display" } };
    static string Uri10(string i, string u) { string r; return !Win.Onze && No10.TryGetValue(i, out r) ? r : u; }
    static void Secao(string i, string t, string uri, Action<Pg> m = null) { uri = Uri10(i, uri); var p = new Pag { Id = i, Titulo = t, Sub = "", Uri = "ms-settings:" + uri, Montar = m ?? (g => Listar(g, i)) }; Todas.Add(p); id[i] = p; pai = i; }
    static void P(string i, string t, string s, string ic, string uri, string w, Action<Pg> m = null) { if (!Win.Onze && So11.Contains(i)) return; uri = Uri10(i, uri); var p = new Pag { Id = i, Pai = pai, Titulo = t, Sub = s, Icone = ic, Uri = uri.Contains(":") ? uri : "ms-settings:" + uri, Win = w, Montar = m }; Todas.Add(p); id[i] = p; foreach (var x in w.Split(' ')) if (x != "") win[x] = p; }
    public static void Listar(Pg g, string i) { foreach (var p in Filhas(i)) g.Ir(p.Id); }

    static Mapa() {
      Secao("inicio", "Início", "home", Sistema.Inicio);

      Secao("sistema", "Sistema", "", Sistema.Raiz);
      P("tela", "Tela", "Monitores, brilho, resolução, escala", "S:E770/E7F4", "display", "PCSystemDisplay PCSystemDisplayRemote", Sistema.PgTela);
      P("som", "Som", "Níveis de volume, saída, entrada, dispositivos de som", "E767", "sound", "Audio AppsVolume", Sistema.PgSom);
      P("notificacoes", "Notificações", "Alertas de aplicativos e do sistema", "EA8F", "notifications", "AppsNotifications", Sistema.Notificacoes);
      P("foco", "Foco", "Reduza as distrações", "S:E5C4/E708", "quiethours", "Focus");
      P("energia", "Energia e bateria", "Tela e suspensão, modo de energia, economia de energia", "E7E8", "powersleep", "PowerAndBattery", Sistema.PgEnergia);
      P("armazenamento", "Armazenamento", "Espaço de armazenamento, unidades, limpeza", "EDA2", "storagesense", "StorageSenseStorageOverview", Sistema.Armazenamento);
      P("proximidade", "Compartilhamento por proximidade", "Quem pode enviar conteúdo para este computador", "E72D", "crossdevice", "SharedExperiences SharedExperiences2", Sistema.Proximidade);
      P("multitarefas", "Multitarefas", "Ajustar janelas, áreas de trabalho, mudança de tarefas", "EE40", "multitasking", "MultiTasking", Sistema.Multitarefas);
      P("avancado", "Avançado", "Explorador de Arquivos, recursos de desenvolvedor", "EC7A", "developers", "AdvancedSystemSettings Developers", Sistema.Avancado);
      P("ativacao", "Ativação", "Estado de ativação, chave do produto", "E930", "activation", "Activate", Sistema.Ativacao);
      P("problemas", "Solução de Problemas", "Soluções de problemas recomendadas, histórico", "E90F", "troubleshoot", "Troubleshoot");
      P("recuperacao", "Recuperação", "Redefinir, inicialização avançada, restauração", "E777", "recovery", "RestoreRestore", Sistema.Recuperacao);
      P("projecao", "Projeção para este computador", "Permissões, PIN de emparelhamento, detectabilidade", "EBC6", "project", "Continuum");
      P("remota", "Área de Trabalho Remota", "Permissões de conexão", "E8AF", "remotedesktop", "RemoteDesktop", Sistema.Remota);
      P("transferencia", "Área de Transferência", "Histórico de recortar e copiar, limpar", "E77F", "clipboard", "Clipboard", Sistema.Transferencia);
      P("componentes", "Componentes do sistema", "Componentes pré-instalados no Windows", "ED35", "system-components", "SystemComponents");
      P("ia", "Componentes de IA", "Componentes de IA instalados no computador", "F4A5", "aicomponents", "AIComponents");
      P("recursos", "Recursos opcionais", "Funcionalidade extra para seu dispositivo", "S:F775/ECAA", "optionalfeatures", "OptionalFeatures", Sistema.Recursos);
      P("sobre", "Sobre", "Especificações do dispositivo, renomear computador", "E946", "about", "About", Sistema.Sobre);

      Secao("dispositivos", "Bluetooth e dispositivos", "devices", Dispositivos.Raiz);
      P("bluetooth", "Dispositivos", "Dispositivos Bluetooth, adicionar e remover", "EBDE", "bluetooth", "PCSystemBluetooth PCSystemDevices Devices", Dispositivos.Bluetooth);
      P("impressoras", "Impressoras e scanners", "Impressora padrão, fila, remover", "E749", "printers", "DevicesPrinters", Dispositivos.Impressoras);
      P("moveis", "Dispositivos móveis", "Acesse seus dispositivos móveis pelo computador", "E8EA", "mobile-devices", "DevicesMobileDevices");
      P("cameras", "Câmeras", "Câmeras conectadas", "E722", "camera", "DevicesCameras", Dispositivos.Cameras);
      P("mouse", "Mouse", "Botões, velocidade do ponteiro do mouse, rolagem", "E962", "mousetouchpad", "PCSystemDeviceSettings", Dispositivos.Mouse);
      P("teclado", "Teclado", "Repetição de caracteres", "E765", "devices-keyboard", "DevicesKeyboard", Dispositivos.Teclado);
      P("touchpad", "Touchpad", "Toques, gestos, rolagem, zoom", "EFA5", "devices-touchpad", "DevicesTouchpad");
      P("autoplay", "Reprodução Automática", "Padrões para unidades removíveis e cartões de memória", "EC57", "autoplay", "PCSystemAutoPlay", g => g.Chave("EC57", "Usar a Reprodução Automática em todas as mídias e dispositivos", null, Reg.Num(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers", "DisableAutoplay") == 0, v => Reg.Gravar(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers", "DisableAutoplay", v ? 0 : 1)));
      P("usb", "USB", "Notificações de conexão e carregador", "E88E", "usb", "Usb", g => { g.RegT("E88E", "Notificações de conexão", "Avisar se houver problemas ao conectar dispositivos USB", @"HKCU\Software\Microsoft\Shell\USB", "NotifyOnUsbErrors", 1); g.RegT("E945", "Mostrar uma notificação se o computador estiver carregando lentamente via USB", null, @"HKCU\Software\Microsoft\Shell\USB", "NotifyOnWeakCharger", 1); });

      Secao("rede", "Rede e Internet", "network-status", Conexoes.Raiz);
      P("wifi", "Wi-Fi", "Conectar, gerenciar redes conhecidas", "E701", "network-wifi", "NetworkWiFi", Conexoes.PgWifi);
      P("ethernet", "Ethernet", "Endereço IP, DNS, propriedades", "E839", "network-ethernet", "NetworkEthernet", Conexoes.Ethernet);
      P("vpn", "VPN", "Adicionar, conectar, gerenciar", "E705", "network-vpn", "NetworkVPN", Conexoes.Vpn);
      P("hotspot", "Hotspot móvel", "Compartilhar sua conexão com a Internet", "E704", "network-mobilehotspot", "NetworkMobileHotspot", Conexoes.Hotspot);
      P("aviao", "Modo avião", "Parar a comunicação sem fio", "E709", "network-airplanemode", "NetworkAirplaneMode", Conexoes.Aviao);
      P("proxy", "Proxy", "Servidor proxy para conexões Wi-Fi e Ethernet", "E968", "network-proxy", "NetworkProxy", Conexoes.Proxy);
      P("discada", "Conexão discada", "Configurar uma conexão discada com a Internet", "E83C", "network-dialup", "NetworkDialup");
      P("redeavancada", "Configurações avançadas de rede", "Adaptadores de rede, DNS, redefinir a rede", "EDA3", "network-advancedsettings", "NetworkManageAdapterOptions", Conexoes.Avancada);

      Secao("personalizacao", "Personalização", "personalization", Visual.Raiz);
      P("interface", "KShell UI", "Barra de tarefas, Iniciar, arquivos e início com o Windows", "E737", "personalization", "", Propria.Pagina);
      P("fundo", "Tela de fundo", "Imagem de tela de fundo, cor, ajuste", "EB9F", "personalization-background", "Background", Visual.Fundo);
      P("cores", "Cores", "Cor de destaque, efeitos de transparência, tema de cor", "E790", "personalization-colors", "Colors", Visual.Cores);
      P("temas", "Temas", "Aplicar temas instalados", "E771", "themes", "Themes", Visual.Temas);
      P("iluminacao", "Iluminação Dinâmica", "Dispositivos conectados, efeitos", "E706", "personalization-lighting", "");
      P("bloqueio", "Tela de bloqueio", "Imagens da tela de bloqueio, aplicativos", "EE3F", "lockscreen", "LockScreen");
      P("entrada", "Entrada de texto", "Teclado virtual, digitação por voz, emojis", "E765", "personalization-textinput", "PersonalizationTextInput");
      P("iniciar", "Iniciar", "Itens e aplicativos recentes, layout", "S:E8FC/E8A9", "personalization-start", "Start Start2", Visual.Iniciar);
      P("barra", "Barra de Tarefas", "Comportamentos da barra de tarefas, itens fixados do sistema", "E90E", "taskbar", "Taskbar", Visual.Barra);
      P("fontes", "Fontes", "Instalar, ver", "E8D2", "fonts", "Fonts", Visual.Fontes);

      Secao("apps", "Aplicativos", "appsfeatures");
      P("instalados", "Aplicativos instalados", "Desinstalar e gerenciar aplicativos no computador", "E71D", "installed-apps", "InstalledApps", Programas.Instalados);
      P("appsavancado", "Configurações avançadas dos aplicativos", "Onde obter aplicativos, arquivar aplicativos", "S:EFDD/E7B8", "advanced-apps", "AdvancedApps");
      P("padrao", "Aplicativos padrão", "Padrões para tipos de arquivos e de links", "S:E42A/ECAA", "defaultapps", "AppsDefaults");
      P("acoes", "Ações", "O Windows pode recomendar ações desses aplicativos", "S:F277/E945", "appactions", "AppActions");
      P("mapas", "Mapas offline", "Downloads, local de armazenamento", "E826", "maps", "Maps");
      P("sites", "Aplicativos para sites", "Sites que podem ser abertos em um aplicativo", "E774", "appsforwebsites", "AppsForWebsites");
      P("video", "Reprodução de vídeo", "Ajustes de vídeo, streaming HDR", "E714", "videoplayback", "Video");
      P("inicializacao", "Inicialização", "Aplicativos iniciados automaticamente quando você entra", "E7B5", "startupapps", "Startup", Programas.Inicializacao);

      Secao("contas", "Contas", "yourinfo", Programas.Contas);
      P("info", "Suas informações", "Foto do perfil", "E77B", "yourinfo", "AccountsPicture");
      P("emails", "Suas contas", "Adicionar ou gerenciar contas usadas no Windows", "E779", "emailandaccounts", "AccountsEmailApp");
      P("entrar", "Opções de entrada", "Windows Hello, chave de segurança, senha", "E8D7", "signinoptions", "SignInOptions");
      P("familia", "Família", "Gerencie o grupo da sua família", "E716", "family-group", "YourFamilyGroup");
      P("usuarios", "Outros usuários", "Contas que têm acesso a este dispositivo", "E8FA", "otherusers", "OtherUsers AccountsUsers", Programas.Usuarios);
      P("backup", "Backup do Windows", "Faça backup de arquivos, aplicativos, preferências", "E11C", "backup", "RestoreOneBackup AccountsSync");
      P("trabalho", "Acessar trabalho ou escola", "Recursos da organização", "E821", "workplace", "WorkAccess NetworkWorkplace");
      P("chaves", "Chaves de acesso", "Entrar em aplicativos e sites com rosto, digital ou PIN", "E8D7", "savedpasskeys", "PasskeysManagement");

      Secao("hora", "Hora e idioma", "dateandtime", Programas.Hora);
      P("data", "Data e hora", "Fuso horário, relógio automático", "EC92", "dateandtime", "TimeRegionDateTime", Programas.Data);
      P("idioma", "Idioma e região", "Idioma de exibição, idiomas preferenciais, formatos regionais", "F2B7", "regionlanguage", "TimeRegionLanguage", Programas.Idioma);
      P("digitacao", "Digitação", "Teclado virtual, sugestões de texto", "E765", "typing", "TimeRegionKeyboard TimeRegionSpelling", g => {
        const string t = @"HKCU\Software\Microsoft\TabletTip\1.7", i = @"HKCU\Software\Microsoft\Input\Settings";
        g.RegT("E765", "Mostrar sugestões de texto ao digitar no teclado físico", null, i, "EnableHwkbTextPrediction", 0); g.RegT("E765", "Sugestões de texto multilíngues", null, i, "MultilingualEnabled", 0); g.RegT("E8C8", "Corrigir palavras com erros de ortografia automaticamente", null, t, "EnableAutocorrection", 1); g.RegT("E7BA", "Realçar palavras com erros de ortografia", null, t, "EnableSpellchecking", 1); g.NoWindows("Mais opções de digitação", "ms-settings:typing"); });
      P("fala", "Fala", "Idioma de fala, microfone, vozes", "EFA9", "speech", "Speech");

      Secao("jogos", "Jogos", "gaming-gamebar");
      P("modoxbox", "Modo Xbox", "Experiência em tela cheia para jogar com controle", "E990", "gaming-fullscreen", "GamingPosture");
      P("gamebar", "Xbox Game Bar", "Atalhos de teclado e controle", "E7FC", "gaming-gamebar", "GameBar", g => g.RegT("E7FC", "Permitir que seu controle abra a Game Bar", "O botão Xbox do controle abre a Game Bar", @"HKCU\Software\Microsoft\GameBar", "UseNexusForGameBarEnabled", 1));
      P("capturas", "Capturas", "Gravação de jogos em segundo plano", "E722", "gaming-gamedvr", "GameDVR", g => { const string k = @"HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR"; g.Chave("E722", "Gravação de jogos", "Permitir capturas pela Game Bar", Reg.Num(k, "AppCaptureEnabled", 1) == 1, v => { Reg.Gravar(k, "AppCaptureEnabled", v ? 1 : 0); Reg.Gravar(@"HKCU\System\GameConfigStore", "GameDVR_Enabled", v ? 1 : 0); }); g.RegT("E823", "Gravar o que aconteceu", "Manter os últimos momentos do jogo em segundo plano. Usa mais o processador.", k, "HistoricalCaptureEnabled", 0); g.RegT("E720", "Capturar áudio ao gravar um jogo", null, k, "AudioCaptureEnabled", 1); g.RegT("E962", "Capturar o cursor do mouse", null, k, "CursorCaptureEnabled", 1); });
      P("modojogo", "Modo de Jogo", "Otimize seu computador para jogar", "E7FC", "gaming-gamemode", "GameMode", g => { g.RegT("E7FC", "Modo de Jogo", "Desativa tarefas em segundo plano enquanto você joga", @"HKCU\Software\Microsoft\GameBar", "AutoGameModeEnabled", 1); g.RegL("E950", "Agendamento de GPU acelerado por hardware", "Reinicie o computador para aplicar. Só funciona se a placa de vídeo aceitar.", @"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 1, new[] { "Desativado", "Ativado" }, new[] { 1, 2 }); g.NoWindows("Configurações de elementos gráficos", "ms-settings:display-advancedgraphics", "Escolher a placa de vídeo de cada aplicativo"); });

      Secao("acessibilidade", "Acessibilidade", "easeofaccess", Acesso.Raiz);
      P("texto", "Tamanho do texto", "Tamanho do texto em todo o Windows e nos aplicativos", "E8E9", "easeofaccess-display", "EaseOfAccessTextSize", Acesso.TextoPg);
      P("efeitos", "Efeitos visuais", "Barras de rolagem, transparência, animações, tempo das notificações", "E706", "easeofaccess-visualeffects", "EaseOfAccessVisualEffects", Acesso.Efeitos);
      P("ponteiro", "Ponteiro do mouse e entrada por toque", "Cor e tamanho do ponteiro do mouse", "E7C9", "easeofaccess-mousepointer", "EaseOfAccessMousePointer");
      P("cursor", "Cursor de texto", "Espessura do cursor", "E8AC", "easeofaccess-cursor", "EaseOfAccessTextCursor", Acesso.Cursor);
      P("lupa", "Lupa", "Leitura da lupa, incremento de zoom", "E8A3", "easeofaccess-magnifier", "EaseOfAccessMagnifier", Acesso.Lupa);
      P("filtros", "Filtros de cor", "Filtros para daltonismo, escala de cinza, invertido", "E790", "easeofaccess-colorfilter", "EaseOfAccessColorFilter");
      P("tonalidade", "Tonalidade da tela", "Sobreposição de cor sutil para a tela", "E81E", "easeofaccess-screentint", "EaseOfAccessScreenTint");
      P("contraste", "Temas de contraste", "Temas de cor para baixa visão", "E793", "easeofaccess-highcontrast", "EaseOfAccessHighContrast");
      P("narrador", "Narrador", "Voz, detalhamento, teclado, braille", "ED4D", "easeofaccess-narrator", "EaseOfAccessNarrator EaseOfAccessNarratorNS");
      P("audioacc", "Áudio", "Áudio mono, avisos visuais", "E995", "easeofaccess-audio", "EaseOfAccessAudio", Acesso.AudioPg);
      P("auditivos", "Dispositivos auditivos", "Predefinições, controle de som ambiente", "F27F", "easeofaccess-hearingaids", "EaseOfAccessHearingAids");
      P("legendas", "Legendas", "Estilos, legendas ao vivo", "E7F0", "easeofaccess-closedcaptioning", "EaseOfAccessClosedCaptioning");
      P("falaacc", "Fala", "Acesso por voz, digitação por voz", "E720", "easeofaccess-speechrecognition", "EaseOfAccessSpeechRecognition");
      P("tecladoacc", "Teclado", "Teclas de Aderência, Alternância e Filtragem", "E765", "easeofaccess-keyboard", "EaseOfAccessKeyboard", Acesso.Teclado);
      P("mouseacc", "Mouse", "Teclas do mouse", "E962", "easeofaccess-mouse", "EaseOfAccessMouse", Acesso.MousePg);
      P("olhos", "Controle com os olhos", "Rastreador ocular, conversão de texto em fala", "F19D", "easeofaccess-eyecontrol", "EaseOfAccessEyeGaze");

      Secao("privacidade", "Privacidade e segurança", "privacy", Acesso.Privacidade);
      P("seguranca", "Segurança do Windows", "Antivírus, navegador, firewall e proteção de rede", "EA18", "windowsdefender", "WindowsDefender", Acesso.Seguranca);
      P("localizar", "Localizar meu dispositivo", "Rastreie seu dispositivo se você acha que o perdeu", "E707", "findmydevice", "FindMyDevice");
      P("cripto", "Criptografia de dispositivo", "BitLocker", "E72E", "deviceencryption", "DeviceEncryption DeviceEncryption2");
      P("geral", "Recomendações e ofertas", "ID de anúncio, inicializações de aplicativos, sugestões", "E72E", "privacy-general", "PrivacyGeneral", Acesso.Geral);
      P("voz", "Controle por Voz", "Reconhecimento de fala online", "EFA9", "privacy-speech", "PrivacySpeech", g => g.RegT("EFA9", "Reconhecimento de fala online", "Usar a tecnologia de reconhecimento de fala online da Microsoft", @"HKCU\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 0));
      P("tinta", "Personalização de escrita à tinta e digitação", "Dicionário personalizado", "E8D3", "privacy-speechtyping", "PrivacyPersonalization", g => { const string k = @"HKCU\Software\Microsoft\InputPersonalization"; g.Chave("E8D3", "Dicionário personalizado de escrita à tinta e digitação", "Usa seu histórico de digitação para criar um dicionário", Reg.Num(k, "RestrictImplicitTextCollection") == 0, v => { Reg.Gravar(k, "RestrictImplicitTextCollection", v ? 0 : 1); Reg.Gravar(k, "RestrictImplicitInkCollection", v ? 0 : 1); Reg.Gravar(k + @"\TrainedDataStore", "HarvestContacts", v ? 1 : 0); }); });
      P("diagnostico", "Diagnóstico e comentários", "Dados de diagnóstico, frequência de comentários", "E9D9", "privacy-feedback", "PrivacySIUFSettings", Acesso.Diagnostico);
      P("pesquisa", "Pesquisar", "Histórico de pesquisa, conteúdo na nuvem", "E721", "search-permissions", "SearchPermissionsAndHistory SearchIndex RationalizedSearchSettings", g => { const string k = @"HKCU\Software\Microsoft\Windows\CurrentVersion\SearchSettings"; g.RegL("EA18", "SafeSearch", "Filtrar conteúdo adulto nas prévias da Web", k, "SafeSearchMode", 1, new[] { "Desativado", "Moderado", "Estrito" }, new[] { 0, 1, 2 }); g.RegT("E77B", "Pesquisar conteúdo na nuvem: conta Microsoft", null, k, "IsMSACloudSearchEnabled", 1); g.RegT("E821", "Pesquisar conteúdo na nuvem: conta corporativa", null, k, "IsAADCloudSearchEnabled", 1); g.RegT("E81C", "Histórico de pesquisa neste dispositivo", null, k, "IsDeviceSearchHistoryEnabled", 1); g.RegT("E706", "Mostrar destaques da pesquisa", null, k, "IsDynamicSearchBoxEnabled", 1); });
      foreach (var c in Acesso.Permissoes) { var q = c; P("p_" + c[0], c[1], c[2], c[3], c[4], c[5], g => Acesso.Permissao(g, q)); }

      Secao("update", "Windows Update", "windowsupdate", Atualizacao.Raiz);
      P("historico", "Histórico de atualização", "Atualizações instaladas neste computador", "E81C", "windowsupdate-history", "RestoreMusUpdateHistory", Atualizacao.Historico);
      P("wuavancado", "Opções avançadas", "Horário ativo, notificações, outros produtos", "E90F", "windowsupdate-options", "RestoreMusUpdate", Atualizacao.Avancado);
      // Nomes que a pesquisa do Windows 10 usa para as mesmas páginas.
      foreach (var x in new[] { "ScreenPowerAndSleep|energia", "BatterySaver|energia", "PCSystemInfo|sobre", "QuietHours|foco", "EaseOfAccessDisplay|texto", "TimeRegionRegion|idioma", "RestoreDeveloperOptions|avancado", "AppsSizes|instalados", "NetworkStatus|rede", "ManagePhone|moveis", "SearchPermissionsAndHistoryObsolete|pesquisa" }) { var p = x.Split('|'); if (!win.ContainsKey(p[0]) && id.ContainsKey(p[1])) win[p[0]] = id[p[1]]; }
    }
  }
}
