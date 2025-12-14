using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using QuickMacroLauncher.Data;
using QuickMacroLauncher.Services;

namespace QuickMacroLauncher.UI;

public class MainWindow : Window, IDisposable
{
    private readonly Plugin plugin;
    private readonly ConfigManager configManager;
    private readonly MacroService macroService;
    private readonly SearchService searchService;
    private readonly CategoryService categoryService;
    private readonly ShareCodeService shareCodeService;
    private string searchFilter = "";
    private string _selectedCategory = "All"; // Add this field to track selected category locally if needed, or rely on config
    
    // Track execution for visual feedback
    private Dictionary<int, DateTime> recentExecutions = new();

    // New Category Popup state
    private bool showNewCategoryPopup = false;
    private string newCategoryName = "";
    private MacroEntry? newCategoryForMacro = null;

    // Import/Export state
    private bool _showImportModal = false;
    private string _importCode = "";
    private string _importTargetCategory = "";
    private string _importError = "";
    private string _importSuccess = "";
    private float _statusMessageTimer = 0f;

    // Group management UI
    private string newGroupName = "";
    private bool showRenameGroupPopup = false;
    private string renameGroupName = "";
    private bool showDeleteGroupPopup = false;

    public MainWindow(Plugin plugin) : base("Quick Macro Launcher##QMLMain", ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(280, 300),
            MaximumSize = new Vector2(800, 1000)
        };

        Size = new Vector2(350, 500);
        SizeCondition = ImGuiCond.FirstUseEver;

        this.plugin = plugin;
        this.configManager = plugin.ConfigManager;
        this.macroService = plugin.MacroService;
        this.searchService = plugin.SearchService;
        this.categoryService = plugin.CategoryService;
        this.shareCodeService = plugin.ShareCodeService;
        
        // Initialize from config
        searchFilter = configManager.Config.LastSearchFilter;
        _selectedCategory = configManager.Config.LastSelectedCategory;
    }

    public void Dispose() 
    {
        // Save state on close
        configManager.Config.LastSearchFilter = searchFilter;
        configManager.Save();
    }

    public override void PreDraw()
    {
        if (configManager.Config.MainWindowLocked)
        {
            Flags |= ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize;
        }
        else
        {
            Flags &= ~(ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize);
        }
    }

    public override void Draw()
    {
        DrawHeader();
        ImGui.Separator();
        DrawMacroList();
        DrawFooter();
        DrawNewCategoryPopup();
        DrawImportModal();
    }

    private void DrawHeader()
    {
        // Search bar (with padding)
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(8, 6));

        DrawSearchBar();

        ImGui.PopStyleVar();

        ImGui.Spacing();

        // Group filter with Rename/Delete aligned on the right of the dropdown
        ImGui.Text("Group:");
        ImGui.SameLine();

        var showGroupActions = IsRealGroupSelected(out _);
        float actionWidth = 0;
        const float actionSpacing = 6f;
        if (showGroupActions)
        {
            // Rough widths for "Rename" and "Delete" buttons
            actionWidth = 70f + 70f + actionSpacing;
        }

        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X - actionWidth);
        DrawCategoryFilter();

        if (showGroupActions)
        {
            ImGui.SameLine(0, actionSpacing);
            if (ImGui.Button("Rename##renameGroup"))
            {
                renameGroupName = configManager.Config.LastSelectedCategory;
                showRenameGroupPopup = true;
                ImGui.OpenPopup("Rename Group##QMLRenameGroup");
            }

            ImGui.SameLine();
            if (ImGui.Button("Delete##deleteGroup"))
            {
                showDeleteGroupPopup = true;
                ImGui.OpenPopup("Delete Group##QMLDeleteGroup");
            }
        }

        ImGui.Spacing();

        DrawGroupManagementRow();
        ImGui.Spacing();

        DrawExportImportButtons();
        
        ImGui.Spacing();
        
        DrawStatusMessage();
    }

    private void DrawSearchBar()
    {
        // Full-width search input
        ImGui.SetNextItemWidth(-1);

        if (ImGui.InputTextWithHint("##MacroSearch",
            "Search macros...",
            ref searchFilter,
            256,
            ImGuiInputTextFlags.AutoSelectAll))
        {
            // Search text changed - trigger filter update
            OnSearchChanged();
        }
    }

    private void DrawCategoryFilter()
    {
        string selectedCategory = configManager.Config.LastSelectedCategory;

        if (ImGui.BeginCombo("##CategoryFilter", selectedCategory))
        {
            var categories = searchService.GetAvailableCategories();
            foreach (var category in categories)
            {
                bool isSelected = selectedCategory == category;
                if (ImGui.Selectable(category, isSelected))
                {
                    configManager.Config.LastSelectedCategory = category;
                    _selectedCategory = category;
                    OnCategoryChanged();
                }
            }
            ImGui.EndCombo();
        }
    }

    private void DrawGroupManagementRow()
    {
        // Add Group
        ImGui.Text("Add Group:");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(200);
        ImGui.InputText("##newGroupName", ref newGroupName, 64);
        ImGui.SameLine();
        if (ImGui.Button("Add Group##addGroup") && !string.IsNullOrWhiteSpace(newGroupName))
        {
            if (categoryService.CreateCategory(newGroupName))
            {
                newGroupName = "";
                ShowStatus("Group created.", false);
            }
            else
            {
                ShowStatus("Failed to create group (duplicate or empty).", true);
            }
        }

        DrawRenameGroupPopup();
        DrawDeleteGroupPopup();
    }

    private void DrawExportImportButtons()
    {
        // Export group (shareable code)
        if (ImGui.Button("Export Group"))
        {
            if (IsRealGroupSelected(out var groupName))
            {
                var code = shareCodeService.ExportGroupAsCode(groupName);
                if (code != null)
                {
                    ImGui.SetClipboardText(code);
                    ShowStatus("Group code copied to clipboard!", false);
                }
                else
                {
                    ShowStatus("Failed to export group.", true);
                }
            }
            else
            {
                ShowStatus("Select a specific group to export.", true);
            }
        }

        ImGui.SameLine();

        // Import button
        if (ImGui.Button("Import from Code"))
        {
            _showImportModal = true;
            _importCode = "";
            _importTargetCategory = "";
            _importError = "";
            ImGui.OpenPopup("Import Group/Macro##modal");
        }
    }

    private void DrawMacroList()
    {
        // If there are no groups, prompt user to create one.
        if (configManager.Config.Categories.Count == 0)
        {
            DrawNoGroupsEmptyState();
            return;
        }

        // Calculate available height (window height minus header/footer)
        var availableHeight = ImGui.GetContentRegionAvail().Y;
        // Leave space for footer
        availableHeight -= ImGui.GetFrameHeightWithSpacing();

        if (ImGui.BeginChild("MacroListScroll", new Vector2(-1, availableHeight), false))
        {
            var results = searchService.GetFilteredMacros(searchFilter, configManager.Config.LastSelectedCategory);

            if (!results.Any())
            {
                DrawEmptyState();
            }
            else
            {
                // Draw pinned macros first
                var pinned = results.Where(r => r.Entry.IsPinned).ToList();
                var unpinned = results.Where(r => !r.Entry.IsPinned).ToList();

                if (pinned.Any())
                {
                    DrawMacroSection("★ Pinned", pinned);
                    ImGui.Spacing();
                    ImGui.Separator();
                    ImGui.Spacing();
                }

                DrawMacroSection(null, unpinned);
            }

            ImGui.EndChild();
        }
    }

    private void DrawMacroSection(string? title, List<MacroSearchResult> results)
    {
        if (!string.IsNullOrEmpty(title))
        {
            ImGui.TextDisabled(title);
        }

        foreach (var result in results)
        {
            DrawMacroItem(result.Entry, result.GameMacro);
        }
    }

    private void DrawMacroItem(MacroEntry entry, GameMacro? gameMacro)
    {
        var macroName = gameMacro?.Name ?? entry.CachedName ?? $"Macro {entry.MacroId}";
        var execId = $"##macroExec{entry.MacroId}{(entry.IsShared ? "s" : "")}";

        // Row layout: [Execute Button][Export][Edit]
        var availableWidth = ImGui.GetContentRegionAvail().X;
        const float iconButtonWidth = 28f;
        const float spacing = 4f;
        var actionButtonWidth = iconButtonWidth * 2.2f; // "Export"/"Edit"
        var executeButtonWidth = availableWidth - (actionButtonWidth * 2) - (spacing * 2);
        if (executeButtonWidth < 50) executeButtonWidth = 50;

        // Visual feedback - highlight on recent execution
        bool wasRecentlyExecuted = IsRecentlyExecuted(entry.MacroId);
        if (wasRecentlyExecuted)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.2f, 0.6f, 0.2f, 1.0f));
        }

        if (ImGui.Button($"{macroName}{execId}", new Vector2(executeButtonWidth, 28)))
        {
            macroService.ExecuteMacro(entry.MacroId, entry.IsShared);
            MarkAsRecentlyExecuted(entry.MacroId);
        }

        if (wasRecentlyExecuted)
        {
            ImGui.PopStyleColor();
        }

        // Hover tooltip with preview
        if (ImGui.IsItemHovered() && gameMacro != null)
        {
            ImGui.SetTooltip(gameMacro.GetPreview());
        }

        // Right-click context menu anchored to the main execute button (works from anywhere via item context)
        if (ImGui.BeginPopupContextItem($"MacroContext##{entry.MacroId}{(entry.IsShared ? "s" : "")}"))
        {
            DrawMacroContextMenu(entry);
            ImGui.EndPopup();
        }

        ImGui.SameLine(0, spacing);

        // Export macro code
        if (ImGui.Button($"Export##exportMacro{entry.MacroId}{(entry.IsShared ? "s" : "")}", new Vector2(actionButtonWidth, 28)))
        {
            var code = shareCodeService.ExportMacroAsCode(entry, gameMacro);
            ImGui.SetClipboardText(code);
            ShowStatus("Macro code copied to clipboard!", false);
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Export macro (copy code)");

        ImGui.SameLine(0, spacing);

        // Edit macro text (stored in config for now)
        if (ImGui.Button($"Edit##editMacro{entry.MacroId}{(entry.IsShared ? "s" : "")}", new Vector2(actionButtonWidth, 28)))
        {
            plugin.MacroEditorWindow.Open(entry, gameMacro);
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Edit macro text");
    }

    private void DrawMacroContextMenu(MacroEntry entry)
    {
        // Pin/Unpin
        if (ImGui.MenuItem(entry.IsPinned ? "★ Unpin" : "☆ Pin to Top"))
        {
            categoryService.SetMacroPinned(entry, !entry.IsPinned);
        }

        ImGui.Separator();

        // Add to Group: show all groups (add only)
        if (ImGui.BeginMenu("Add to Group"))
        {
            foreach (var group in configManager.Config.Categories.Values.OrderBy(c => c.DisplayOrder))
            {
                bool inGroup = entry.Categories.Contains(group.Name);
                ImGui.BeginDisabled(inGroup);
                if (ImGui.MenuItem(group.Name))
                {
                    categoryService.AddMacroToCategory(entry, group.Name);
                }
                ImGui.EndDisabled();
            }
            
            ImGui.Separator();

            // Quick add to new group
            if (ImGui.MenuItem("+ New Group..."))
            {
                showNewCategoryPopup = true;
                newCategoryForMacro = entry;
            }

            ImGui.EndMenu();
        }

        // Remove from Group: only groups the macro is currently in
        if (entry.Categories.Count > 0 && ImGui.BeginMenu("Remove from Group"))
        {
            foreach (var groupName in entry.Categories.OrderBy(x => x))
            {
                if (ImGui.MenuItem(groupName))
                {
                    categoryService.RemoveMacroFromCategory(entry, groupName);
                }
            }
            ImGui.EndMenu();
        }
        
        ImGui.Separator();

        if (ImGui.MenuItem("Copy Name"))
        {
            ImGui.SetClipboardText(entry.CachedName);
        }
    }

    private void DrawNewCategoryPopup()
    {
        if (!showNewCategoryPopup) return;

        ImGui.OpenPopup("New Group##popup");

        if (ImGui.BeginPopupModal("New Group##popup", ref showNewCategoryPopup, ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.Text("Group name:");
            ImGui.SetNextItemWidth(200);
            ImGui.InputText("##newGroupNamePopup", ref newCategoryName, 64);

            ImGui.Spacing();

            if (ImGui.Button("Create", new Vector2(95, 0)))
            {
                if (categoryService.CreateCategory(newCategoryName))
                {
                    if (newCategoryForMacro != null)
                    {
                        categoryService.AddMacroToCategory(newCategoryForMacro, newCategoryName);
                    }
                    newCategoryName = "";
                    newCategoryForMacro = null;
                    showNewCategoryPopup = false;
                }
            }

            ImGui.SameLine();

            if (ImGui.Button("Cancel", new Vector2(95, 0)))
            {
                newCategoryName = "";
                newCategoryForMacro = null;
                showNewCategoryPopup = false;
            }

            ImGui.EndPopup();
        }
    }

    private void DrawImportModal()
    {
        if (!_showImportModal) return;

        ImGui.SetNextWindowSize(new Vector2(450, 350), ImGuiCond.FirstUseEver);

        if (ImGui.BeginPopupModal("Import Group/Macro##modal", ref _showImportModal, ImGuiWindowFlags.NoResize))
        {
            ImGui.Text("Paste a group or macro code below:");
            ImGui.Spacing();

            // Large text input for code
            ImGui.InputTextMultiline("##importCode", ref _importCode, 100000,
                new Vector2(-1, 150), ImGuiInputTextFlags.None);

            ImGui.Spacing();

            // Target group dropdown
            ImGui.Text("Import to group:");
            ImGui.SetNextItemWidth(200);

            // Fetch available categories names
            var categories = configManager.Config.Categories.Keys.ToList();
            categories.Insert(0, "(Create New from Code)");

            if (ImGui.BeginCombo("##targetCategory",
                string.IsNullOrEmpty(_importTargetCategory) ? "(Create New from Code)" : _importTargetCategory))
            {
                foreach (var cat in categories)
                {
                    bool selected = cat == _importTargetCategory ||
                        (cat == "(Create New from Code)" && string.IsNullOrEmpty(_importTargetCategory));
                    if (ImGui.Selectable(cat, selected))
                    {
                        _importTargetCategory = cat == "(Create New from Code)" ? "" : cat;
                    }
                }
                ImGui.EndCombo();
            }

            ImGui.Spacing();

            // Error message
            if (!string.IsNullOrEmpty(_importError))
            {
                ImGui.TextColored(new Vector4(1, 0.3f, 0.3f, 1), _importError);
                ImGui.Spacing();
            }

            // Buttons
            if (ImGui.Button("Import", new Vector2(100, 0)))
            {
                var result = shareCodeService.ImportFromCode(_importCode, _importTargetCategory);
                if (result.Success)
                {
                    var msg = $"Imported {result.MacrosImported} macros to '{result.CategoryName}'";
                    if (result.MacrosSkipped > 0)
                        msg += $" ({result.MacrosSkipped} duplicates skipped)";
                    ShowStatus(msg, false);
                    _showImportModal = false;
                    ImGui.CloseCurrentPopup();
                }
                else
                {
                    _importError = result.ErrorMessage ?? "Unknown error";
                }
            }

            ImGui.SameLine();

            if (ImGui.Button("Cancel", new Vector2(100, 0)))
            {
                _showImportModal = false;
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }
    }

    private void ShowStatus(string message, bool isError)
    {
        if (isError)
            _importError = message; // Just reuse this field for now or add general status
        else
            _importSuccess = message;
        _statusMessageTimer = 3.0f; // Show for 3 seconds
    }

    private void DrawStatusMessage()
    {
        if (_statusMessageTimer > 0)
        {
            _statusMessageTimer -= ImGui.GetIO().DeltaTime;

            if (!string.IsNullOrEmpty(_importSuccess))
            {
                ImGui.TextColored(new Vector4(0.3f, 1, 0.3f, 1), _importSuccess);
            }
            // Error handling for main window status can be added if needed
            
            if (_statusMessageTimer <= 0)
            {
                _importSuccess = "";
                _importError = ""; // Clear import error too if reused
            }
        }
    }

    private void DrawEmptyState()
    {
        var windowWidth = ImGui.GetContentRegionAvail().X;
        var text = string.IsNullOrEmpty(searchFilter)
            ? "No macros found.\nCreate macros in-game first."
            : "No macros match your search.";

        var textSize = ImGui.CalcTextSize(text);
        ImGui.SetCursorPosX((windowWidth - textSize.X) / 2);
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 50);

        ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1), text);
    }

    private void DrawNoGroupsEmptyState()
    {
        ImGui.Spacing();
        ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1f), "No groups yet.");
        ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1f), "Create your first group to start organizing macros.");
        ImGui.Spacing();

        ImGui.Text("Group name:");
        ImGui.SetNextItemWidth(240);
        ImGui.InputText("##firstGroupName", ref newGroupName, 64);
        ImGui.SameLine();
        if (ImGui.Button("Add Group##firstAdd") && !string.IsNullOrWhiteSpace(newGroupName))
        {
            if (categoryService.CreateCategory(newGroupName))
            {
                configManager.Config.LastSelectedCategory = newGroupName.Trim();
                _selectedCategory = configManager.Config.LastSelectedCategory;
                newGroupName = "";
                configManager.Save();
                ShowStatus("Group created.", false);
            }
            else
            {
                ShowStatus("Failed to create group (duplicate or empty).", true);
            }
        }
    }

    private void DrawFooter()
    {
        ImGui.Separator();
        if (ImGui.Button("Settings"))
        {
            plugin.ToggleConfigUi();
        }
        ImGui.SameLine();
        ImGui.TextDisabled("?");
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("Quick Macro Launcher Help");
        }
    }

    private void OnSearchChanged()
    {
        configManager.Config.LastSearchFilter = searchFilter;
    }

    private void OnCategoryChanged()
    {
        configManager.Save();
    }

    private bool HasPinnedMacros()
    {
        return configManager.Config.MacroMappings.Any(m => m.IsPinned);
    }

    private void MarkAsRecentlyExecuted(int macroId)
    {
        recentExecutions[macroId] = DateTime.Now;
    }

    private bool IsRecentlyExecuted(int macroId)
    {
        if (recentExecutions.TryGetValue(macroId, out var time))
        {
            if ((DateTime.Now - time).TotalMilliseconds < 500)
            {
                return true;
            }
            recentExecutions.Remove(macroId);
        }
        return false;
    }

    private bool IsRealGroupSelected(out string groupName)
    {
        groupName = configManager.Config.LastSelectedCategory;
        if (string.IsNullOrWhiteSpace(groupName)) return false;
        if (groupName is "All" or "Favorites" or "Uncategorized") return false;
        return configManager.Config.Categories.ContainsKey(groupName);
    }

    private void DrawRenameGroupPopup()
    {
        if (!showRenameGroupPopup) return;
        var open = showRenameGroupPopup;
        if (ImGui.BeginPopupModal("Rename Group##QMLRenameGroup", ref open, ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.Text("New group name:");
            ImGui.SetNextItemWidth(240);
            ImGui.InputText("##renameGroupName", ref renameGroupName, 64);
            ImGui.Spacing();

            if (ImGui.Button("Rename", new Vector2(90, 0)))
            {
                var oldName = configManager.Config.LastSelectedCategory;
                if (categoryService.RenameCategory(oldName, renameGroupName))
                {
                    configManager.Config.LastSelectedCategory = renameGroupName.Trim();
                    _selectedCategory = configManager.Config.LastSelectedCategory;
                    configManager.Save();
                    ShowStatus("Group renamed.", false);
                    open = false;
                    ImGui.CloseCurrentPopup();
                }
                else
                {
                    ShowStatus("Failed to rename group (duplicate or empty).", true);
                }
            }
            ImGui.SameLine();
            if (ImGui.Button("Cancel", new Vector2(90, 0)))
            {
                open = false;
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }
        showRenameGroupPopup = open;
    }

    private void DrawDeleteGroupPopup()
    {
        if (!showDeleteGroupPopup) return;
        var open = showDeleteGroupPopup;
        if (ImGui.BeginPopupModal("Delete Group##QMLDeleteGroup", ref open, ImGuiWindowFlags.AlwaysAutoResize))
        {
            var name = configManager.Config.LastSelectedCategory;
            ImGui.Text($"Delete group \"{name}\"?");
            ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1f), "Macros will not be deleted; they will just be ungrouped.");
            ImGui.Spacing();

            if (ImGui.Button("Delete", new Vector2(90, 0)))
            {
                categoryService.DeleteCategory(name);
                configManager.Config.LastSelectedCategory = "All";
                _selectedCategory = "All";
                configManager.Save();
                ShowStatus("Group deleted.", false);
                open = false;
                ImGui.CloseCurrentPopup();
            }
            ImGui.SameLine();
            if (ImGui.Button("Cancel", new Vector2(90, 0)))
            {
                open = false;
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }
        showDeleteGroupPopup = open;
    }
}
