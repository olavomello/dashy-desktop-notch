namespace Dashy.App;

/// <summary>Every text shown to the user.</summary>
internal static class Strings
{
    /// <summary>Language of the texts, for dates written in words. Hours follow the Windows format.</summary>
    public static readonly System.Globalization.CultureInfo Culture = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");

    public const string EmptyPanel = "Nada por aqui agora.";
    public const string Music = "Música";
    public const string UntitledTrack = "Sem título";
    public const string Play = "Tocar";
    public const string Pause = "Pausar";
    public const string PreviousTrack = "Faixa anterior";
    public const string NextTrack = "Próxima faixa";
    public const string Focus = "Foco e tarefas";
    public const string FocusPeriod = "Foco";
    public const string ShortBreak = "Pausa";
    public const string LongBreak = "Pausa longa";
    public const string CustomTimer = "Timer";
    public const string StartFocus = "Foco 25 min";
    public const string StartBreak = "Pausa 5 min";
    public const string LessMinutes = "Menos minutos";
    public const string MoreMinutes = "Mais minutos";
    public const string PauseTimer = "Pausar timer";
    public const string ResumeTimer = "Continuar timer";
    public const string StopTimer = "Parar timer";
    public const string TimerFinished = "fim";
    public const string Dismiss = "Dispensar";
    public const string NewTask = "Nova tarefa";
    public const string RemoveTask = "Remover tarefa";
    public const string Shelf = "Prateleira";
    public const string ShelfEmpty = "Arraste arquivos para cá";
    public const string ShelfOneFile = "1 item";
    public const string ShelfManyFiles = "{0} itens";
    public const string ShelfClear = "Limpar";
    public const string ShelfRemove = "Tirar da prateleira";
    public const string ShelfMissing = "não encontrado";
    public const string TimerData = "Timer";
    public const string TaskData = "Tarefas";
    public const string DataWasInvalid = "o arquivo estava inválido. Guardei uma cópia e comecei do zero.";
    public const string DataUnreadable = "não foi possível ler o arquivo. As mudanças de agora não serão salvas.";
    public const string DataNotSaved = "não foi possível salvar. As mudanças valem só até fechar o Dashy.";
    public const string ModuleFailed = "Indisponível neste computador";
    public const string OpenSettings = "Configurações";
    public const string StartWithWindows = "Iniciar com o Windows";
    public const string Exit = "Sair";
    public const string PrimaryMonitor = "Monitor principal (automático)";
    public const string UnavailableMonitor = "Monitor escolhido (desconectado)";
    public const string ShortcutHint = "Clique no campo e pressione a nova combinação.";
    public const string ShortcutNeedsModifier = "Use pelo menos uma tecla Ctrl, Alt, Shift ou Win.";
    public const string ShortcutTaken = "Outro aplicativo já usa essa combinação.";
    public const string SaveFailed = "Não foi possível salvar. A mudança vale só até fechar o Dashy.";
    public const string StartupFailed = "Não foi possível mudar o início com o Windows.";
    public const string SettingsWereInvalid = "O arquivo de configurações estava inválido. Guardei uma cópia e voltei ao padrão.";
    public const string SettingsUnreadable = "Não foi possível ler as configurações. O Dashy abriu com o padrão.";
}
