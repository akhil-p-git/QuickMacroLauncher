using System;
using System.Collections.Generic;

namespace QuickMacroLauncher.Data;

[Serializable]
public class MacroCategory
{
    /// <summary>
    /// Display name of the category (e.g., "Healing", "DPS")
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// List of macro IDs assigned to this category
    /// Individual macros: 0-99, Shared macros: 100-199
    /// </summary>
    public List<int> MacroIds { get; set; } = new();

    /// <summary>
    /// True if this is a user-created category, false for defaults
    /// </summary>
    public bool IsCustom { get; set; } = false;

    /// <summary>
    /// Sort order for display (lower = higher in list)
    /// </summary>
    public int DisplayOrder { get; set; } = 0;

    /// <summary>
    /// Optional icon ID from game assets
    /// </summary>
    public uint? IconId { get; set; } = null;

    /// <summary>
    /// Add macro if not already present
    /// </summary>
    public void AddMacro(int macroId)
    {
        if (!MacroIds.Contains(macroId))
        {
            MacroIds.Add(macroId);
        }
    }

    /// <summary>
    /// Remove macro from category
    /// </summary>
    public void RemoveMacro(int macroId)
    {
        MacroIds.Remove(macroId);
    }

    /// <summary>
    /// Check if macro is in category
    /// </summary>
    public bool ContainsMacro(int macroId)
    {
        return MacroIds.Contains(macroId);
    }
}

