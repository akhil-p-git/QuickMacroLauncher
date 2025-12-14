using System;
using System.Linq;
using System.Collections.Generic;
using QuickMacroLauncher.Data;
using System.Text.Json;
using System.IO;
using Newtonsoft.Json;
using System.Text;

namespace QuickMacroLauncher.Services;

public class CategoryService
{
    private readonly PluginConfig config;
    private readonly ConfigManager configManager;
    private readonly Action saveConfig;

    // Constants for Base64 Import
    private const int MaxImportSizeBytes = 100 * 1024; // 100KB limit
    private const int MinMacroId = 0;
    private const int MaxMacroId = 199; // 0-99 individual, 100-199 shared

    public CategoryService(ConfigManager configManager)
    {
        this.configManager = configManager;
        this.config = configManager.Config;
        this.saveConfig = configManager.Save;
    }

    /// <summary>
    /// Create a new category
    /// </summary>
    public bool CreateCategory(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        name = name.Trim();

        if (config.Categories.ContainsKey(name))
            return false;  // Already exists

        var maxOrder = config.Categories.Values
            .Select(c => c.DisplayOrder)
            .DefaultIfEmpty(-1)
            .Max();

        config.Categories[name] = new MacroCategory
        {
            Name = name,
            IsCustom = true,
            DisplayOrder = maxOrder + 1,
            MacroIds = new List<int>()
        };

        saveConfig();
        return true;
    }

    /// <summary>
    /// Rename a category
    /// </summary>
    public bool RenameCategory(string oldName, string newName)
    {
        if (!config.Categories.ContainsKey(oldName))
            return false;

        if (config.Categories.ContainsKey(newName))
            return false;  // New name already exists

        newName = newName.Trim();
        var category = config.Categories[oldName];
        category.Name = newName;

        config.Categories.Remove(oldName);
        config.Categories[newName] = category;

        // Update all macro mappings
        foreach (var entry in config.MacroMappings)
        {
            var index = entry.Categories.IndexOf(oldName);
            if (index >= 0)
            {
                entry.Categories[index] = newName;
            }
        }

        saveConfig();
        return true;
    }

    /// <summary>
    /// Delete a category
    /// </summary>
    public bool DeleteCategory(string name)
    {
        if (!config.Categories.ContainsKey(name))
            return false;

        config.Categories.Remove(name);

        // Remove from all macro mappings
        foreach (var entry in config.MacroMappings)
        {
            entry.Categories.Remove(name);
        }

        saveConfig();
        return true;
    }

    /// <summary>
    /// Reorder categories
    /// </summary>
    public void SetCategoryOrder(string name, int newOrder)
    {
        if (!config.Categories.TryGetValue(name, out var category))
            return;

        category.DisplayOrder = newOrder;
        saveConfig();
    }

    /// <summary>
    /// Move category up in display order
    /// </summary>
    public void MoveCategoryUp(string name)
    {
        var sorted = config.Categories.Values
            .OrderBy(c => c.DisplayOrder)
            .ToList();

        var index = sorted.FindIndex(c => c.Name == name);
        if (index <= 0) return;

        // Swap orders
        var temp = sorted[index].DisplayOrder;
        sorted[index].DisplayOrder = sorted[index - 1].DisplayOrder;
        sorted[index - 1].DisplayOrder = temp;

        saveConfig();
    }

    /// <summary>
    /// Move category down in display order
    /// </summary>
    public void MoveCategoryDown(string name)
    {
        var sorted = config.Categories.Values
            .OrderBy(c => c.DisplayOrder)
            .ToList();

        var index = sorted.FindIndex(c => c.Name == name);
        if (index < 0 || index >= sorted.Count - 1) return;

        // Swap orders
        var temp = sorted[index].DisplayOrder;
        sorted[index].DisplayOrder = sorted[index + 1].DisplayOrder;
        sorted[index + 1].DisplayOrder = temp;

        saveConfig();
    }

    /// <summary>
    /// Add macro to a category
    /// </summary>
    public void AddMacroToCategory(MacroEntry entry, string categoryName)
    {
        entry.Categories ??= new List<string>();

        if (!entry.Categories.Contains(categoryName))
        {
            entry.Categories.Add(categoryName);
        }

        // Also add to category's MacroIds list
        if (config.Categories.TryGetValue(categoryName, out var category))
        {
            category.MacroIds ??= new List<int>();
            int macroId = entry.IsShared ? entry.MacroId + 100 : entry.MacroId;
            if (!category.MacroIds.Contains(macroId))
            {
                category.MacroIds.Add(macroId);
            }
        }

        saveConfig();
    }

    /// <summary>
    /// Remove macro from a category
    /// </summary>
    public void RemoveMacroFromCategory(MacroEntry entry, string categoryName)
    {
        entry.Categories ??= new List<string>();
        entry.Categories.Remove(categoryName);

        // Also remove from category's MacroIds list
        if (config.Categories.TryGetValue(categoryName, out var category))
        {
            category.MacroIds ??= new List<int>();
            int macroId = entry.IsShared ? entry.MacroId + 100 : entry.MacroId;
            category.MacroIds.Remove(macroId);
        }

        saveConfig();
    }

    /// <summary>
    /// Toggle macro in category
    /// </summary>
    public bool ToggleMacroInCategory(MacroEntry entry, string categoryName)
    {
        if (entry.Categories.Contains(categoryName))
        {
            RemoveMacroFromCategory(entry, categoryName);
            return false;
        }
        else
        {
            AddMacroToCategory(entry, categoryName);
            return true;
        }
    }

    /// <summary>
    /// Set macro's pinned status
    /// </summary>
    public void SetMacroPinned(MacroEntry entry, bool pinned)
    {
        entry.IsPinned = pinned;
        saveConfig();
    }

    /// <summary>
    /// Export configuration to a file
    /// </summary>
    public void ExportConfig(string path)
    {
        configManager.Export(path);
    }

    /// <summary>
    /// Import configuration from a file
    /// </summary>
    public bool ImportConfig(string path)
    {
        return configManager.Import(path);
    }

    /// <summary>
    /// Reset configuration to defaults
    /// </summary>
    public void ResetToDefaults()
    {
        config.Categories.Clear();
        config.MacroMappings.Clear();
        saveConfig();
    }

    /// <summary>
    /// Exports a category to a Base64-encoded string for sharing.
    /// </summary>
    public string? ExportCategoryAsCode(string categoryName)
    {
        // 1. Validate category exists
        if (!config.Categories.TryGetValue(categoryName, out var category))
        {
            return null;
        }

        // 2. Create export data structure
        var exportData = new ExportData
        {
            Version = 1,
            CategoryName = category.Name,
            MacroIds = new List<int>(category.MacroIds),
            DisplayOrder = category.DisplayOrder,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };

        // 3. Serialize to JSON (compact)
        var json = JsonConvert.SerializeObject(exportData, Formatting.None);

        // 4. Encode to Base64
        var bytes = Encoding.UTF8.GetBytes(json);
        var base64 = Convert.ToBase64String(bytes);

        return base64;
    }

    /// <summary>
    /// Imports a category from a Base64-encoded string.
    /// </summary>
    public ImportResult ImportCategoryFromCode(string base64Code, string targetCategory, bool createIfMissing = true)
    {
        // Step 1: Validate input not empty
        if (string.IsNullOrWhiteSpace(base64Code))
            return ImportResult.Error("Import code cannot be empty.");

        // Step 2: Check size limit
        if (base64Code.Length > MaxImportSizeBytes)
            return ImportResult.Error($"Import code is too large. Maximum size is {MaxImportSizeBytes / 1024}KB.");

        // Step 3: Clean whitespace
        base64Code = base64Code.Trim().Replace("\n", "").Replace("\r", "").Replace(" ", "");

        // Step 4: Decode Base64
        byte[] jsonBytes;
        try
        {
            jsonBytes = Convert.FromBase64String(base64Code);
        }
        catch (FormatException)
        {
            return ImportResult.Error("Invalid code format. The code appears to be corrupted or incomplete.");
        }

        // Step 5: Convert to JSON string
        string json;
        try
        {
            json = Encoding.UTF8.GetString(jsonBytes);
        }
        catch
        {
            return ImportResult.Error("Failed to decode the import code.");
        }

        // Step 6: Deserialize JSON
        ExportData? exportData;
        try
        {
            exportData = JsonConvert.DeserializeObject<ExportData>(json);
        }
        catch (Newtonsoft.Json.JsonException)
        {
            return ImportResult.Error("Invalid code structure. The code may be from an incompatible version.");
        }

        if (exportData == null)
            return ImportResult.Error("Failed to parse import code.");

        // Step 7: Validate version
        if (exportData.Version > 1)
            return ImportResult.Error($"This code is from a newer plugin version (v{exportData.Version}). Please update the plugin.");

        // Step 8: Validate macro IDs
        var invalidIds = exportData.MacroIds.Where(id => id < MinMacroId || id > MaxMacroId).ToList();
        if (invalidIds.Any())
            return ImportResult.Error($"Code contains invalid macro IDs: {string.Join(", ", invalidIds)}");

        // Step 9: Determine final category name
        var finalCategoryName = string.IsNullOrWhiteSpace(targetCategory)
            ? exportData.CategoryName
            : targetCategory;

        if (string.IsNullOrWhiteSpace(finalCategoryName))
            return ImportResult.Error("Category name cannot be empty.");

        // Step 10: Get or create target category
        if (!config.Categories.TryGetValue(finalCategoryName, out var category))
        {
            if (!createIfMissing)
                return ImportResult.Error($"Category '{finalCategoryName}' does not exist.");

            // Calculate next order
            var maxOrder = config.Categories.Values
                .Select(c => c.DisplayOrder)
                .DefaultIfEmpty(-1)
                .Max();

            category = new MacroCategory
            {
                Name = finalCategoryName,
                IsCustom = true,
                DisplayOrder = maxOrder + 1,
                MacroIds = new List<int>()
            };
            config.Categories[finalCategoryName] = category;
        }

        // Step 11: Import macros
        int imported = 0;
        int skipped = 0;

        foreach (var macroId in exportData.MacroIds)
        {
            // We need to map this ID to a MacroEntry
            bool isShared = macroId >= 100;
            int gameSlot = isShared ? macroId - 100 : macroId;

            // Find or create entry
            var existingEntry = config.MacroMappings.FirstOrDefault(m => m.MacroId == gameSlot && m.IsShared == isShared);
            
            if (existingEntry == null)
            {
                // Create new basic entry if it doesn't exist
                existingEntry = new MacroEntry 
                { 
                    MacroId = gameSlot, 
                    IsShared = isShared,
                    CachedName = $"Imported Macro {gameSlot}", // Placeholder until game data updates
                    Categories = new List<string>()
                };
                config.MacroMappings.Add(existingEntry);
            }

            // Use AddMacroToCategory logic but without saving every iteration
            if (!existingEntry.Categories.Contains(finalCategoryName))
            {
                existingEntry.Categories.Add(finalCategoryName);
                imported++;
            }
            else
            {
                skipped++;
            }

            if (!category.MacroIds.Contains(macroId))
            {
                category.MacroIds.Add(macroId);
            }
        }

        // Step 12: Save config
        saveConfig();

        return ImportResult.Ok(finalCategoryName, imported, skipped);
    }
}
