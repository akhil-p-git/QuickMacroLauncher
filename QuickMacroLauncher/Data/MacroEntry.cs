using System;
using System.Collections.Generic;

namespace QuickMacroLauncher.Data;

[Serializable]
public class MacroEntry
{
    /// <summary>
    /// Game macro ID (0-99 individual, 100-199 shared)
    /// </summary>
    public int MacroId { get; set; }

    /// <summary>
    /// Whether this is a shared macro (true) or individual (false)
    /// </summary>
    public bool IsShared { get; set; }

    /// <summary>
    /// Cached macro name from game (for display when game data unavailable)
    /// </summary>
    public string CachedName { get; set; } = "";

    /// <summary>
    /// Categories this macro belongs to (can be multiple)
    /// </summary>
    public List<string> Categories { get; set; } = new();

    /// <summary>
    /// Whether this macro is pinned/favorited
    /// </summary>
    public bool IsPinned { get; set; } = false;

    /// <summary>
    /// Custom display order within categories (for manual sorting)
    /// </summary>
    public int CustomOrder { get; set; } = 0;

    /// <summary>
    /// Cached preview text (first few lines of macro)
    /// </summary>
    public string? CachedPreview { get; set; } = null;

    /// <summary>
    /// When the preview was last cached
    /// </summary>
    public DateTime? PreviewCachedAt { get; set; }

    /// <summary>
    /// Optional stored macro text (used by the in-plugin editor and share codes).
    /// When present, this is treated as the source of truth for exports/previews.
    /// </summary>
    public string? StoredText { get; set; } = null;

    /// <summary>
    /// When StoredText was last updated.
    /// </summary>
    public DateTime? StoredTextUpdatedAt { get; set; }

    /// <summary>
    /// Returns user-friendly ID (considering shared offset)
    /// </summary>
    public int GetDisplayId()
    {
        return IsShared ? MacroId + 100 : MacroId;
    }

    /// <summary>
    /// Add to category list
    /// </summary>
    public void AddCategory(string category)
    {
        if (!Categories.Contains(category))
        {
            Categories.Add(category);
        }
    }

    /// <summary>
    /// Remove from category list
    /// </summary>
    public void RemoveCategory(string category)
    {
        Categories.Remove(category);
    }
}

public enum MacroSlot
{
    Individual = 0,  // Slots 0-99
    Shared = 1       // Slots 0-99 (displayed as 100-199)
}
