using Dalamud.Plugin;
using QuickMacroLauncher.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace QuickMacroLauncher;

public class ConfigManager
{
    private readonly IDalamudPluginInterface pluginInterface;
    private PluginConfig config;

    public PluginConfig Config => config;

    public ConfigManager(IDalamudPluginInterface pluginInterface)
    {
        this.pluginInterface = pluginInterface;
        config = Load();
    }

    public PluginConfig Load()
    {
        var loadedConfig = pluginInterface.GetPluginConfig() as PluginConfig;

        if (loadedConfig == null)
        {
            loadedConfig = new PluginConfig();
            // No default groups. Users create their own.
        }
        else
        {
            MigrateIfNeeded(loadedConfig);
        }

        return loadedConfig;
    }

    public void Save()
    {
        pluginInterface.SavePluginConfig(config);
    }

    private void MigrateIfNeeded(PluginConfig cfg)
    {
        // v1 -> v2: ensure null collections are initialized
        if (cfg.Categories == null)
            cfg.Categories = new Dictionary<string, MacroCategory>();
        if (cfg.MacroMappings == null)
            cfg.MacroMappings = new List<MacroEntry>();

        if (cfg.Version < 2)
        {
            // Old configs may have had seeded defaults. Keep them, but treat them as user groups.
            foreach (var cat in cfg.Categories.Values)
            {
                cat.IsCustom = true;
            }

            cfg.Version = 2;
        }
    }

    public void Export(string path)
    {
        var json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json);
    }

    public bool Import(string path)
    {
        if (!File.Exists(path)) return false;

        try
        {
            var json = File.ReadAllText(path);
            var importedConfig = JsonSerializer.Deserialize<PluginConfig>(json);
            if (importedConfig != null)
            {
                config = importedConfig;
                Save();
                return true;
            }
        }
        catch (Exception)
        {
            // Log error
        }

        return false;
    }
}

