using Dalamud.Configuration;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace QuickMacroLauncher.Data;

public enum SortOrder
{
    Alphabetical = 0,
    SlotNumber = 1,
    RecentlyUsed = 2
}

[Serializable]
public class PluginConfig : IPluginConfiguration
{
    public int Version { get; set; } = 2;

    // Category storage
    public Dictionary<string, MacroCategory> Categories { get; set; } = new();

    // Macro-to-category mappings
    public List<MacroEntry> MacroMappings { get; set; } = new();

    // Window state
    public bool MainWindowVisible { get; set; } = false;
    public bool ConfigWindowVisible { get; set; } = false;

    // Window positioning
    public Vector2? MainWindowPos { get; set; } = null;
    public Vector2? MainWindowSize { get; set; } = null;
    public bool MainWindowLocked { get; set; } = false;

    // Search state
    public string LastSearchFilter { get; set; } = "";
    public string LastSelectedCategory { get; set; } = "All";

    // Display Settings
    public bool ClearSearchOnClose { get; set; } = false;
    public bool ShowMacroSlotNumbers { get; set; } = false;
    public bool ShowSharedIndicator { get; set; } = true;
    public SortOrder DefaultSortOrder { get; set; } = SortOrder.Alphabetical;
    public int MacroButtonHeight { get; set; } = 28;
}
