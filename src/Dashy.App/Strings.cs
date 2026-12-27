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
