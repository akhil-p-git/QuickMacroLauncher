using Dalamud.Game.Command;
using Dalamud.Plugin;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using QuickMacroLauncher.Data;
using QuickMacroLauncher.Services;
using QuickMacroLauncher.UI;

namespace QuickMacroLauncher;

public sealed class Plugin : IDalamudPlugin
{
    public string Name => "Quick Macro Launcher";

    internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    internal static ICommandManager CommandManager { get; private set; } = null!;
    internal static IPluginLog Log { get; private set; } = null!;
    internal static IDataManager DataManager { get; private set; } = null!;
    internal static IGameGui GameGui { get; private set; } = null!;

    private const string CommandName = "/qml";
    private const string ConfigCommandName = "/qmlconfig";

    public ConfigManager ConfigManager { get; init; }
    public MacroService MacroService { get; init; }
    public SearchService SearchService { get; init; }
    public CategoryService CategoryService { get; init; }
    public ShareCodeService ShareCodeService { get; init; }
    public MacroEditorWindow MacroEditorWindow { get; init; }
    public readonly WindowSystem WindowSystem = new("QuickMacroLauncher");
    
    private ConfigWindow ConfigWindow { get; init; }
    private MainWindow MainWindow { get; init; }

    public Plugin(
        IDalamudPluginInterface pluginInterface,
        ICommandManager commandManager,
        IPluginLog log,
        IDataManager dataManager,
        IGameGui gameGui)
    {
        PluginInterface = pluginInterface;
        CommandManager = commandManager;
        Log = log;
        DataManager = dataManager;
        GameGui = gameGui;

        ConfigManager = new ConfigManager(PluginInterface);
        CategoryService = new CategoryService(ConfigManager);

        MacroService = new MacroService(DataManager, GameGui, Log);
        SearchService = new SearchService(ConfigManager, MacroService);
        ShareCodeService = new ShareCodeService(ConfigManager, MacroService, CategoryService);

        ConfigWindow = new ConfigWindow(this);
        MainWindow = new MainWindow(this);
        MacroEditorWindow = new MacroEditorWindow(ConfigManager);

        WindowSystem.AddWindow(ConfigWindow);
        WindowSystem.AddWindow(MainWindow);
        WindowSystem.AddWindow(MacroEditorWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Opens the Quick Macro Launcher main window"
        });

        CommandManager.AddHandler(ConfigCommandName, new CommandInfo(OnConfigCommand)
        {
            HelpMessage = "Opens the Quick Macro Launcher settings"
        });

        PluginInterface.UiBuilder.Draw += WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleConfigUi;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
    }

    public void Dispose()
    {
        PluginInterface.UiBuilder.Draw -= WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleConfigUi;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;

        WindowSystem.RemoveAllWindows();
        
        ConfigWindow.Dispose();
        MainWindow.Dispose();
        MacroEditorWindow.Dispose();

        MacroService.Dispose();
        ConfigManager.Save();

        CommandManager.RemoveHandler(CommandName);
        CommandManager.RemoveHandler(ConfigCommandName);
    }

    private void OnCommand(string command, string args)
    {
        MainWindow.Toggle();
    }

    private void OnConfigCommand(string command, string args)
    {
        ConfigWindow.Toggle();
    }

    public void ToggleConfigUi() => ConfigWindow.Toggle();
    public void ToggleMainUi() => MainWindow.Toggle();
}
