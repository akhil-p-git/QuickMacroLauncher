using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using QuickMacroLauncher.Data;

namespace QuickMacroLauncher.Services;

public sealed class ShareCodeService
{
    private const int MaxImportSizeBytes = 100 * 1024; // 100KB limit

    private readonly ConfigManager configManager;
    private readonly MacroService macroService;
    private readonly CategoryService categoryService;

    public ShareCodeService(ConfigManager configManager, MacroService macroService, CategoryService categoryService)
    {
        this.configManager = configManager;
        this.macroService = macroService;
        this.categoryService = categoryService;
    }

    public string? ExportGroupAsCode(string groupName)
    {
        if (string.IsNullOrWhiteSpace(groupName)) return null;
        if (!configManager.Config.Categories.TryGetValue(groupName, out var group)) return null;

        var payload = new GroupShareCode
        {
            Version = 2,
            Type = "group",
            GroupName = group.Name,
            DisplayOrder = group.DisplayOrder,
            Macros = group.MacroIds
                .Distinct()
                .Select(ExportMacroPayloadByUnifiedId)
                .Where(p => p != null)
                .Cast<MacroSharePayload>()
                .ToList()
        };

        return Encode(payload);
    }

    public string ExportMacroAsCode(MacroEntry entry, GameMacro? gameMacro)
    {
        var unifiedId = entry.IsShared ? entry.MacroId + 100 : entry.MacroId;
        var payload = ExportMacroPayload(unifiedId, entry, gameMacro);

        var code = new MacroShareCode
        {
            Version = 2,
            Type = "macro",
            Macro = payload
        };

        return Encode(code) ?? string.Empty;
    }

    /// <summary>
    /// Imports either a group-share code or a macro-share code. (Also supports legacy v1 group codes.)
    /// </summary>
    public ImportResult ImportFromCode(string base64Code, string targetGroupName)
    {
        if (string.IsNullOrWhiteSpace(base64Code))
            return ImportResult.Error("Import code cannot be empty.");

        if (base64Code.Length > MaxImportSizeBytes)
            return ImportResult.Error($"Import code is too large. Maximum size is {MaxImportSizeBytes / 1024}KB.");

        var json = DecodeToJson(base64Code);
        if (json == null)
            return ImportResult.Error("Invalid code format. The code appears to be corrupted or incomplete.");

        // Peek type/version
        try
        {
            var peek = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
            if (peek != null && peek.TryGetValue("t", out var typeObj))
            {
                var type = typeObj?.ToString();
                if (string.Equals(type, "group", StringComparison.OrdinalIgnoreCase))
                {
                    var group = JsonConvert.DeserializeObject<GroupShareCode>(json);
                    if (group == null) return ImportResult.Error("Invalid group code structure.");
                    return ImportGroup(group, targetGroupName);
                }

                if (string.Equals(type, "macro", StringComparison.OrdinalIgnoreCase))
                {
                    var macro = JsonConvert.DeserializeObject<MacroShareCode>(json);
                    if (macro == null) return ImportResult.Error("Invalid macro code structure.");
                    return ImportMacro(macro, targetGroupName);
                }
            }
        }
        catch
        {
            // fallthrough to legacy v1
        }

        // Legacy support: old v1 group code (ExportData)
        return categoryService.ImportCategoryFromCode(base64Code, targetGroupName);
    }

    private ImportResult ImportGroup(GroupShareCode groupCode, string targetGroupName)
    {
        var finalName = string.IsNullOrWhiteSpace(targetGroupName) ? groupCode.GroupName : targetGroupName;
        if (string.IsNullOrWhiteSpace(finalName))
            return ImportResult.Error("Group name cannot be empty.");

        var cfg = configManager.Config;

        if (!cfg.Categories.TryGetValue(finalName, out var group))
        {
            // create
            categoryService.CreateCategory(finalName);
            group = cfg.Categories[finalName];
        }

        int imported = 0;
        int skipped = 0;

        foreach (var macroPayload in groupCode.Macros)
        {
            var isShared = macroPayload.UnifiedId >= 100;
            var slot = isShared ? macroPayload.UnifiedId - 100 : macroPayload.UnifiedId;

            var entry = cfg.MacroMappings.FirstOrDefault(m => m.MacroId == slot && m.IsShared == isShared);
            if (entry == null)
            {
                entry = new MacroEntry
                {
                    MacroId = slot,
                    IsShared = isShared,
                    CachedName = macroPayload.Name,
                    Categories = new List<string>()
                };
                cfg.MacroMappings.Add(entry);
            }

            entry.CachedName = string.IsNullOrWhiteSpace(macroPayload.Name) ? entry.CachedName : macroPayload.Name;
            if (macroPayload.Lines.Count > 0)
            {
                entry.StoredText = string.Join("\n", macroPayload.Lines);
                entry.StoredTextUpdatedAt = DateTime.UtcNow;
            }

            if (!entry.Categories.Contains(finalName))
            {
                entry.Categories.Add(finalName);
                imported++;
            }
            else
            {
                skipped++;
            }

            if (!group.MacroIds.Contains(macroPayload.UnifiedId))
            {
                group.MacroIds.Add(macroPayload.UnifiedId);
            }
        }

        configManager.Save();
        return ImportResult.Ok(finalName, imported, skipped);
    }

    private ImportResult ImportMacro(MacroShareCode macroCode, string targetGroupName)
    {
        var cfg = configManager.Config;
        var macro = macroCode.Macro;

        if (macro == null)
            return ImportResult.Error("Macro code is missing macro payload.");

        var isShared = macro.UnifiedId >= 100;
        var slot = isShared ? macro.UnifiedId - 100 : macro.UnifiedId;

        var finalName = string.IsNullOrWhiteSpace(targetGroupName) ? "(Imported)" : targetGroupName;
        if (!cfg.Categories.TryGetValue(finalName, out var group))
        {
            categoryService.CreateCategory(finalName);
            group = cfg.Categories[finalName];
        }

        var entry = cfg.MacroMappings.FirstOrDefault(m => m.MacroId == slot && m.IsShared == isShared);
        if (entry == null)
        {
            entry = new MacroEntry
            {
                MacroId = slot,
                IsShared = isShared,
                CachedName = macro.Name,
                Categories = new List<string>()
            };
            cfg.MacroMappings.Add(entry);
        }

        entry.CachedName = string.IsNullOrWhiteSpace(macro.Name) ? entry.CachedName : macro.Name;
        if (macro.Lines.Count > 0)
        {
            entry.StoredText = string.Join("\n", macro.Lines);
            entry.StoredTextUpdatedAt = DateTime.UtcNow;
        }

        int imported = 0;
        int skipped = 0;
        if (!entry.Categories.Contains(finalName))
        {
            entry.Categories.Add(finalName);
            imported++;
        }
        else
        {
            skipped++;
        }

        if (!group.MacroIds.Contains(macro.UnifiedId))
        {
            group.MacroIds.Add(macro.UnifiedId);
        }

        configManager.Save();
        return ImportResult.Ok(finalName, imported, skipped);
    }

    private MacroSharePayload? ExportMacroPayloadByUnifiedId(int unifiedId)
    {
        var isShared = unifiedId >= 100;
        var slot = isShared ? unifiedId - 100 : unifiedId;

        var entry = configManager.Config.MacroMappings.FirstOrDefault(m => m.MacroId == slot && m.IsShared == isShared);
        var gameMacro = macroService.GetMacroCached(slot, isShared);

        if (entry == null && gameMacro == null)
            return null;

        entry ??= new MacroEntry { MacroId = slot, IsShared = isShared, CachedName = gameMacro?.Name ?? $"Macro {slot}" };

        return ExportMacroPayload(unifiedId, entry, gameMacro);
    }

    private static MacroSharePayload ExportMacroPayload(int unifiedId, MacroEntry entry, GameMacro? gameMacro)
    {
        var lines =
            gameMacro?.Lines?.ToList()
            ?? (entry.StoredText != null ? MacroValidator.SplitLines(entry.StoredText) : new List<string>());

        // Ensure <= 15 lines and trim trailing empty lines
        lines = lines.Take(MacroValidator.MaxLines).ToList();
        while (lines.Count > 0 && string.IsNullOrEmpty(lines[^1]))
            lines.RemoveAt(lines.Count - 1);

        return new MacroSharePayload
        {
            UnifiedId = unifiedId,
            Name = gameMacro?.Name ?? entry.CachedName ?? "",
            IconId = gameMacro?.IconId ?? 0,
            Lines = lines
        };
    }

    private static string? Encode<T>(T obj)
    {
        try
        {
            var json = JsonConvert.SerializeObject(obj, Formatting.None);
            var bytes = Encoding.UTF8.GetBytes(json);
            return Convert.ToBase64String(bytes);
        }
        catch
        {
            return null;
        }
    }

    private static string? DecodeToJson(string base64Code)
    {
        try
        {
            var cleaned = base64Code.Trim().Replace("\n", "").Replace("\r", "").Replace(" ", "");
            var bytes = Convert.FromBase64String(cleaned);
            return Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            return null;
        }
    }
}


