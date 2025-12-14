using System;
using System.Collections.Generic;
using System.Linq;
using QuickMacroLauncher.Data;

namespace QuickMacroLauncher.Services;

public class MacroSearchResult
{
    public MacroEntry Entry { get; set; } = null!;
    public GameMacro GameMacro { get; set; } = null!;
    public int SearchScore { get; set; }
}

public class SearchService
{
    private readonly PluginConfig config;
    private readonly MacroService macroService;

    public SearchService(ConfigManager configManager, MacroService macroService)
    {
        this.config = configManager.Config;
        this.macroService = macroService;
    }

    /// <summary>
    /// Get filtered list of macros based on search term and category
    /// </summary>
    public List<MacroSearchResult> GetFilteredMacros(string searchTerm, string category)
    {
        var allMacros = macroService.GetAllMacros();
        var results = new List<MacroSearchResult>();

        foreach (var gameMacro in allMacros)
        {
            var entry = GetOrCreateMacroEntry(gameMacro);

            // Apply category filter
            if (!MatchesCategory(entry, category))
                continue;

            // Apply search filter
            if (!MatchesSearch(gameMacro, entry, searchTerm))
                continue;

            results.Add(new MacroSearchResult
            {
                Entry = entry,
                GameMacro = gameMacro,
                SearchScore = CalculateSearchScore(gameMacro, searchTerm)
            });
        }

        // Sort results
        return results
            .OrderByDescending(r => r.Entry.IsPinned)      // Pinned first
            .ThenByDescending(r => r.SearchScore)          // Best matches
            .ThenBy(r => r.GameMacro.Name)                 // Alphabetical
            .ToList();
    }

    /// <summary>
    /// Check if macro matches the selected category
    /// </summary>
    private bool MatchesCategory(MacroEntry entry, string category)
    {
        // "All" shows everything
        if (string.IsNullOrEmpty(category) || category == "All")
            return true;

        // "Favorites" shows pinned macros
        if (category == "Favorites")
            return entry.IsPinned;

        // "Uncategorized" shows macros with no categories
        if (category == "Uncategorized")
            return entry.Categories.Count == 0;

        // Check if macro belongs to the category
        return entry.Categories.Contains(category, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Check if macro matches search term
    /// </summary>
    private bool MatchesSearch(GameMacro macro, MacroEntry entry, string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return true;

        var term = searchTerm.Trim().ToLowerInvariant();

        // Match by name
        if (macro.Name.ToLowerInvariant().Contains(term))
            return true;

        // Match by cached name
        if (entry.CachedName?.ToLowerInvariant().Contains(term) == true)
            return true;

        // Match by macro content (optional - can be slow)
        if (MatchesMacroContent(macro, term))
            return true;

        // Match by slot number (e.g., searching "42" finds macro 42)
        if (int.TryParse(term, out var slotNum))
        {
            if (macro.Slot == slotNum || macro.DisplayId == slotNum)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Check if search term appears in macro content
    /// </summary>
    private bool MatchesMacroContent(GameMacro macro, string term)
    {
        foreach (var line in macro.Lines)
        {
            if (line.ToLowerInvariant().Contains(term))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Calculate search relevance score (higher = better match)
    /// </summary>
    private int CalculateSearchScore(GameMacro macro, string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return 0;

        var term = searchTerm.Trim().ToLowerInvariant();
        var name = macro.Name.ToLowerInvariant();
        int score = 0;

        // Exact match
        if (name == term)
            score += 100;

        // Starts with search term
        else if (name.StartsWith(term))
            score += 75;

        // Contains search term
        else if (name.Contains(term))
            score += 50;

        // Word boundary match (e.g., "heal" matches "Party Heal")
        var words = name.Split(' ', '-', '_');
        if (words.Any(w => w.StartsWith(term)))
            score += 25;

        // Content match (lower priority)
        if (MatchesMacroContent(macro, term))
            score += 10;

        return score;
    }

    /// <summary>
    /// Get existing MacroEntry or create a new one
    /// </summary>
    private MacroEntry GetOrCreateMacroEntry(GameMacro gameMacro)
    {
        var existing = config.MacroMappings.FirstOrDefault(m =>
            m.MacroId == gameMacro.Slot && m.IsShared == gameMacro.IsShared);

        if (existing != null)
        {
            // Update cached name if changed
            existing.CachedName = gameMacro.Name;
            return existing;
        }

        // Create new entry for unmapped macro
        var entry = new MacroEntry
        {
            MacroId = gameMacro.Slot,
            IsShared = gameMacro.IsShared,
            CachedName = gameMacro.Name,
            Categories = new List<string>()
        };

        config.MacroMappings.Add(entry);
        return entry;
    }

    /// <summary>
    /// Get all available categories including virtual ones
    /// </summary>
    public List<string> GetAvailableCategories()
    {
        var categories = new List<string> { "All" };

        // Add Favorites if any pinned macros exist
        if (config.MacroMappings.Any(m => m.IsPinned))
            categories.Add("Favorites");

        // Add user categories
        categories.AddRange(
            config.Categories.Values
                .OrderBy(c => c.DisplayOrder)
                .Select(c => c.Name)
        );

        // Add Uncategorized if any macros have no category
        if (config.MacroMappings.Any(m => m.Categories.Count == 0))
            categories.Add("Uncategorized");

        return categories;
    }

    /// <summary>
    /// Get count of macros matching current filters
    /// </summary>
    public int GetFilteredCount(string searchTerm, string category)
    {
        return GetFilteredMacros(searchTerm, category).Count;
    }
}

