using System;
using System.Collections.Generic;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Client.UI.Shell;

namespace QuickMacroLauncher.Services;

public class MacroService : IDisposable
{
    private readonly IDataManager dataManager;
    private readonly IGameGui gameGui;
    private readonly IPluginLog log;

    // Cache for macro data
    private readonly Dictionary<int, CachedMacro> macroCache = new();
    private DateTime lastCacheUpdate = DateTime.MinValue;
    private readonly TimeSpan cacheExpiry = TimeSpan.FromSeconds(5);

    private class CachedMacro
    {
        public GameMacro Macro { get; set; } = null!;
        public DateTime CachedAt { get; set; }
    }

    public MacroService(IDataManager dataManager, IGameGui gameGui, IPluginLog log)
    {
        this.dataManager = dataManager;
        this.gameGui = gameGui;
        this.log = log;
    }

    public void Dispose()
    {
        macroCache.Clear();
    }

    /// <summary>
    /// Get all non-empty macros from the game
    /// </summary>
    public unsafe List<GameMacro> GetAllMacros()
    {
        var macros = new List<GameMacro>();

        // Individual macros (0-99)
        for (int i = 0; i < 100; i++)
        {
            var macro = GetMacroCached(i, false);
            if (macro != null && !string.IsNullOrWhiteSpace(macro.Name))
            {
                macros.Add(macro);
            }
        }

        // Shared macros (0-99, displayed as 100-199)
        for (int i = 0; i < 100; i++)
        {
            var macro = GetMacroCached(i, true);
            if (macro != null && !string.IsNullOrWhiteSpace(macro.Name))
            {
                macros.Add(macro);
            }
        }

        return macros;
    }

    /// <summary>
    /// Get macro with caching
    /// </summary>
    public GameMacro? GetMacroCached(int slot, bool isShared)
    {
        int key = isShared ? slot + 100 : slot;

        if (macroCache.TryGetValue(key, out var cached))
        {
            if (DateTime.Now - cached.CachedAt < cacheExpiry)
            {
                return cached.Macro;
            }
        }

        var macro = GetMacro(slot, isShared);
        if (macro != null)
        {
            macroCache[key] = new CachedMacro
            {
                Macro = macro,
                CachedAt = DateTime.Now
            };
        }

        return macro;
    }

    /// <summary>
    /// Get a specific macro by slot and type
    /// </summary>
    public unsafe GameMacro? GetMacro(int slot, bool isShared)
    {
        try
        {
            var macroModule = RaptureMacroModule.Instance();
            if (macroModule == null) return null;

            var macro = macroModule->GetMacro(isShared ? 1u : 0u, (uint)slot);
            if (macro == null) return null;

            // Read macro data
            var name = macro->Name.ToString();
            var iconId = macro->IconId;

            // Get macro lines
            var lines = new List<string>();
            for (int i = 0; i < 15; i++)  // Macros have up to 15 lines
            {
                var line = macro->Lines[i].ToString();
                if (!string.IsNullOrEmpty(line))
                    lines.Add(line);
            }

            return new GameMacro
            {
                Slot = slot,
                IsShared = isShared,
                Name = name,
                IconId = iconId,
                Lines = lines
            };
        }
        catch (Exception ex)
        {
            log.Error($"Failed to read macro {slot} (shared={isShared}): {ex}");
            return null;
        }
    }

    /// <summary>
    /// Execute a macro by slot and type
    /// </summary>
    public unsafe void ExecuteMacro(int slot, bool isShared)
    {
        try
        {
            var macroModule = RaptureMacroModule.Instance();
            var shellModule = RaptureShellModule.Instance();

            if (macroModule == null || shellModule == null)
            {
                log.Error("RaptureMacroModule or RaptureShellModule not available");
                return;
            }

            // Get the macro pointer
            var macro = macroModule->GetMacro(isShared ? 1u : 0u, (uint)slot);
            if (macro == null)
            {
                log.Error($"Macro {slot} (shared={isShared}) not found");
                return;
            }

            // Execute the macro via RaptureShellModule
            shellModule->ExecuteMacro(macro);

            log.Information($"Executed macro {slot} (shared={isShared})");
        }
        catch (Exception ex)
        {
            log.Error($"Failed to execute macro {slot}: {ex}");
        }
    }

    /// <summary>
    /// Execute by unified ID (0-99 individual, 100-199 shared)
    /// </summary>
    public void ExecuteMacroById(int unifiedId)
    {
        bool isShared = unifiedId >= 100;
        int slot = isShared ? unifiedId - 100 : unifiedId;
        ExecuteMacro(slot, isShared);
    }

    /// <summary>
    /// Force refresh the cache
    /// </summary>
    public void RefreshCache()
    {
        macroCache.Clear();
        lastCacheUpdate = DateTime.MinValue;
    }
}

