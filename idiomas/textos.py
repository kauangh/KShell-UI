import re,glob,sys
sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from literais import lits
SOLTAS=set('''Painel Automotivo Jogos Internet Desenvolvimento Produtividade Outro Detalhes Nome Downloads Data Tamanho Tipo Voltar Acima Atualizar Documentos Imagens Propriedades Recentes Abrir Ejetar Pasta Novo Recortar Copiar Colar Renomear Excluir Classificar Exibir Restaurar Local Esvaziar Crescente Decrescente Blocos Iniciar Pesquisar Aplicativo Sistema Terminal Executar Ligar/Desligar Desinstalar Fixado Categoria Grade Lista Todos Agora Aplicativos Mais Fraco Personalizar Arquivo Arquivos Interface Fechar Cancelar Bluetooth Bateria Brilho Silenciar Conectada Segura Aberta Desconectar Senha Conectar Conectado Emparelhado Ativado Desativado Computador Telefone Imagem Foco Armazenamento Multitarefas Ethernet Mouse Teclado Touchpad Proxy Cores Temas Fontes Contas Fala Capturas Lupa Narrador Legendas Moderado Estrito Aplicar Nunca Encaixado Lente Microfone Contatos Tarefas Procurar Remover Emparelhar Definir Imprimir Esquerdo Direito Reabrir Alinhamento Centro Esquerda Verificando Administrador Desabilitado Limpar Redefinir Desconectado Processador Escala Paisagem Retrato Reverter Entrada Volume Energia Equilibrado Hibernar Desligar Suspender Bloquear Sair Reiniciar Sempre Embutido Ativo Inativo Pausado Baixando Instalando Recomendada Opcional Instalar Fim Claro Escuro Personalizado Preencher Ajustar Ampliar Estender Sons Layout Ocultar Widgets Regular Relacionado Alterar Adicionar Esquecer Manual Editar Gateway Velocidade Salvar Ver Servidor Offline Usuário Uma Atalhos Aguardando Desinstalando Removido Instalando Interativo Default_ Restam Som Tela Rede Calculadora Aplica Segundos Rolagem_ Monitores Trabalhando... Pesquisando... Carregando... Compactando... Extraindo... Preparando... Copiado. Salvo. Agora'''.split())
TEC=re.compile(r'^[\\/%*]|\\\\|[{}<>=@]|^[A-Z][a-z]+([A-Z][a-z]*)+\w*$|\.(exe|xaml|dll|cpl|lnk|ttf|msc|txt|xml|log|json)\b|^https?:|^ms-|^\w+:[\w\\]|^(select|root|config|stop|start|netsh|SELECT|/)\b|^[A-F0-9]{4}$|S-1-|^index=|InitializeSecurity')
PULAR=re.compile(r'(==|!=|\bcase|const string \w+ =|DllImport\(|Guid\(|StructLayout|Assembly\w+\(|FindName\(|F<\w+>\(|SetResourceReference\([^,]*,|Reg\.\w+\(|Reg\.\w+\([^()]*,|\.(?:Op|Por)\((?:"\w+",\s*)?|Modo\(|Tipo_\(|Tx\.G\(@?|Num\(|Ler\(|GetValue\(|SetValue\(|OpenSubKey\(|CreateSubKey\(|E\(|Recurso\(|Mutex\(\w+,|ToString\(|StartsWith\(|EndsWith\(|IndexOf\(|Contains\(|Exec\.\w+\(|Rodar\(|GetProcAddress|WqL|Wmi\w*\(|TargetFramework\()\s*$')
FORA=set('''KShell UI|@kauan_prog Lightweight Solutions|Painel|Windows 10|Windows 11|Segoe UI Variable Text, Segoe UI|Segoe UI Variable Display, Segoe UI|Segoe Fluent Icons, Segoe MDL2 Assets|1 KB|Preferred DropEffect|msgina: ShellReadyEvent|Interface Ajudante|Mouse MX|Galaxy de Teste|Fone JBL|Caixa de som|Alto-falantes (Realtek)|Microfone interno|Placa de teste|Bluetooth|Bluetooth LE|Bluetooth LE |PCSystemDisplay PCSystemDisplayRemote|Audio AppsVolume|SharedExperiences SharedExperiences2|AdvancedSystemSettings Developers|PCSystemBluetooth PCSystemDevices Devices|Start Start2|OtherUsers AccountsUsers|RestoreOneBackup AccountsSync|WorkAccess NetworkWorkplace|TimeRegionKeyboard TimeRegionSpelling|EaseOfAccessNarrator EaseOfAccessNarratorNS|DeviceEncryption DeviceEncryption2|SearchPermissionsAndHistory SearchIndex RationalizedSearchSettings|PrivacyAppDiagnostics PrivacyAppDiagnostics2|Windows Update|Ethernet|Mouse|Touchpad|Proxy|Widgets|Xbox Game Bar|Windows + Ctrl + O|Google (8.8.8.8)|Cloudflare (1.1.1.1)|interface ipv4 set dnsservers |interface ipv4 add dnsservers |enable-feature /all|Wi-Fi (|dd/MM/yyyy HH:mm|Universal Store|Interface|Regular|Offline|Gateway|start= |Layout|Variable Display|Variable Text|Segoe UI Variable Display, '''.split('|'))
def visivel(t):
    s=t.strip()
    if not re.search(r'[A-Za-zÀ-ú]{2}',s): return False
    if '|' in t:
        p=t.split('|')[0]
        return bool(re.match(r'^[A-ZÀ-Ú]',t)) and p not in FORA and visivel(p)
    if re.match(r'^[0-9A-F]{6} ',t): return False
    if TEC.search(t): return False
    if s in SOLTAS: return True
    if re.search(r'[à-úÀ-Ú]',t): return True
    return ' ' in s and bool(re.match(r'^[A-ZÀ-Úa-z0-9(·]',s))
MAIS=set('''item|itens|itens?|selecionado|selecionados|segura|aberta|Conectada,|, salva|(Recomendado)|segundos.|minuto|minutos|hora|horas|livre|usado|liberados.|dias|de|Acessibilidade|Automaticamente|Idioma|Servidor:|ligado|desligado|Sobre|Dispositivos|Lixeira|Email|Sinal|Desinstalar?|Assinatura'''.split('|'))
def achar(src):
    for a,b,t,v in lits(src):
        if v or src[max(0,a-5):a]=='/*~*/' or t in FORA or t=='hora' or not (visivel(t) or t.strip() in MAIS): continue
        if PULAR.search(src[max(0,a-70):a]): continue
        yield a,b,t

def desc(t):
    return t.replace('\\"','"').replace('\\n','\n').replace('\\\\','\\').replace('\\u2039','\u2039')
def chave(t):
    t=desc(t); t=t.split('|')[0] if '|' in t else t
    return t.strip().replace('\n','\\n')
