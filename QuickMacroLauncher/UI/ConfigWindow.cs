using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using QuickMacroLauncher.Data;
using QuickMacroLauncher.Services;

namespace QuickMacroLauncher.UI;

public class ConfigWindow : Window, IDisposable
{
    private readonly ConfigManager configManager;
    private readonly CategoryService categoryService;
    private readonly PluginConfig config;

    // UI state
    private string newCategoryName = "";
    private string? renamingCategory = null;
    private string renameCategoryName = "";
    private string? deletingCategory = null;
    private bool showResetPopup = false;

    public ConfigWindow(Plugin plugin) : base("Quick Macro Launcher Settings##QMLConfig", ImGuiWindowFlags.NoScrollbar)
    {
        Size = new Vector2(450, 500);
        SizeCondition = ImGuiCond.FirstUseEver;

        configManager = plugin.ConfigManager;
        categoryService = plugin.CategoryService;
        config = configManager.Config;
    }

    public void Dispose() { }

    public override void Draw()
    {
        if (ImGui.BeginTabBar("ConfigTabs"))
        {
            if (ImGui.BeginTabItem("Groups"))
            {
                DrawCategoriesTab();
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("Display"))
            {
                DrawDisplayTab();
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("Import/Export"))
            {
                DrawImportExportTab();
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("About"))
            {
                DrawAboutTab();
                ImGui.EndTabItem();
            }

            ImGui.EndTabBar();
        }
    }

    private void DrawCategoriesTab()
    {
        // Add new group section
        ImGui.Text("Add Group:");
        ImGui.SetNextItemWidth(200);
        ImGui.InputText("##newCat", ref newCategoryName, 64);
        ImGui.SameLine();
        if (ImGui.Button("Add##addGroup") && !string.IsNullOrWhiteSpace(newCategoryName))
        {
            if (categoryService.CreateCategory(newCategoryName))
            {
                newCategoryName = "";
            }
        }

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        // Group list
        ImGui.Text("Groups:");
        ImGui.SameLine();
        ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1), $"({config.Categories.Count})");

        if (ImGui.BeginChild("CategoryList", new Vector2(-1, 300), true))
        {
            var categories = config.Categories.Values
                .OrderBy(c => c.DisplayOrder)
                .ToList();

            for (int i = 0; i < categories.Count; i++)
            {
                var category = categories[i];
                DrawCategoryRow(category, i, categories.Count);
            }

            ImGui.EndChild();
        }

        // Delete confirmation popup
        DrawDeleteConfirmPopup();

        // Rename popup
        DrawRenamePopup();
    }

    private void DrawCategoryRow(MacroCategory category, int index, int totalCount)
    {
        ImGui.PushID(category.Name);

        // Group name
        ImGui.Text(category.Name);

        // Macro count
        ImGui.SameLine(200);
        var macroCount = config.MacroMappings.Count(m => m.Categories.Contains(category.Name));
        ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1), $"{macroCount} macros");

        // Move up button
        ImGui.SameLine(280);
        ImGui.BeginDisabled(index == 0);
        if (ImGui.SmallButton("▲##up"))
        {
            categoryService.MoveCategoryUp(category.Name);
        }
        ImGui.EndDisabled();

        // Move down button
        ImGui.SameLine();
        ImGui.BeginDisabled(index == totalCount - 1);
        if (ImGui.SmallButton("▼##down"))
        {
            categoryService.MoveCategoryDown(category.Name);
        }
        ImGui.EndDisabled();

        // Rename button
        ImGui.SameLine();
        if (ImGui.SmallButton("✎##rename"))
        {
            renamingCategory = category.Name;
            renameCategoryName = category.Name;
            ImGui.OpenPopup("Rename Category##popup");
        }

        // Delete button
        ImGui.SameLine();
        if (ImGui.SmallButton("✕##delete"))
        {
            deletingCategory = category.Name;
            ImGui.OpenPopup("Delete Category##popup");
        }

        ImGui.PopID();
    }

    private void DrawDisplayTab()
    {
        ImGui.Text("Window Settings:");
        ImGui.Spacing();

        // Lock window position
        var locked = config.MainWindowLocked;
        if (ImGui.Checkbox("Lock window position", ref locked))
        {
            config.MainWindowLocked = locked;
            configManager.Save();
        }

        ImGui.Spacing();

        // Clear search on close
        var clearSearch = config.ClearSearchOnClose;
        if (ImGui.Checkbox("Clear search when window closes", ref clearSearch))
        {
            config.ClearSearchOnClose = clearSearch;
            configManager.Save();
        }

        ImGui.Spacing();

        // Show macro slot numbers
        var showSlots = config.ShowMacroSlotNumbers;
        if (ImGui.Checkbox("Show macro slot numbers", ref showSlots))
        {
            config.ShowMacroSlotNumbers = showSlots;
            configManager.Save();
        }

        ImGui.Spacing();

        // Show shared macro indicator
        var showShared = config.ShowSharedIndicator;
        if (ImGui.Checkbox("Show [S] indicator for shared macros", ref showShared))
        {
            config.ShowSharedIndicator = showShared;
            configManager.Save();
        }

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        ImGui.Text("Macro List:");
        ImGui.Spacing();

        // Sort order
        ImGui.Text("Default sort:");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(150);
        var sortOptions = new[] { "Alphabetical", "Slot Number", "Recently Used" };
        var currentSort = (int)config.DefaultSortOrder;
        if (ImGui.Combo("##sortOrder", ref currentSort, sortOptions, sortOptions.Length))
        {
            config.DefaultSortOrder = (SortOrder)currentSort;
            configManager.Save();
        }

        ImGui.Spacing();

        // Button height
        ImGui.Text("Button height:");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(100);
        var buttonHeight = config.MacroButtonHeight;
        if (ImGui.SliderInt("##buttonHeight", ref buttonHeight, 24, 40))
        {
            config.MacroButtonHeight = buttonHeight;
            configManager.Save();
        }
    }

    private void DrawImportExportTab()
    {
        ImGui.Text("Backup and restore your category assignments.");
        ImGui.Spacing();

        // Export
        if (ImGui.Button("Export to File...", new Vector2(150, 0)))
        {
            // Simple approach: export to desktop for now, or use a specific folder
            // Realistically we'd want a file dialog, but we'll stick to a default location for simplicity or todo later
            var path = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "QuickMacroLauncher_Backup.json");
            categoryService.ExportConfig(path);
            // ShowMessage($"Exported to {path}"); // Need a way to show feedback
        }
        ImGui.SameLine();
        ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1), "Save categories to Documents");

        ImGui.Spacing();

        // Import
        if (ImGui.Button("Import from File...", new Vector2(150, 0)))
        {
            var path = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "QuickMacroLauncher_Backup.json");
            if (System.IO.File.Exists(path) && categoryService.ImportConfig(path))
            {
                // ShowMessage("Import successful!");
            }
        }
        ImGui.SameLine();
        ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1), "Load categories from Documents");

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        // Reset
        ImGui.Text("Reset:");
        ImGui.Spacing();

        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.6f, 0.2f, 0.2f, 1));
        if (ImGui.Button("Reset to Defaults", new Vector2(150, 0)))
        {
            ImGui.OpenPopup("Confirm Reset##popup");
        }
        ImGui.PopStyleColor();
        ImGui.SameLine();
        ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1), "Remove all custom categories");

        // Reset confirmation popup
        if (ImGui.BeginPopupModal("Confirm Reset##popup", ref showResetPopup,
            ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.Text("This will delete all custom categories and assignments.");
            ImGui.Text("Are you sure?");
            ImGui.Spacing();

            if (ImGui.Button("Yes, Reset", new Vector2(100, 0)))
            {
                categoryService.ResetToDefaults();
                ImGui.CloseCurrentPopup();
            }
            ImGui.SameLine();
            if (ImGui.Button("Cancel", new Vector2(100, 0)))
            {
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }
    }

    private void DrawAboutTab()
    {
        ImGui.Text("Quick Macro Launcher");
        ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1), "Version 1.0.0");

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        ImGui.TextWrapped("Organize and launch your FFXIV macros by category.");

        ImGui.Spacing();

        ImGui.Text("Commands:");
        ImGui.BulletText("/qml - Toggle main window");
        ImGui.BulletText("/qmlconfig - Open settings");

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        ImGui.Text("Links:");
        if (ImGui.Button("GitHub"))
        {
            try {
                 // Using Process.Start for cross-platform URL opening is standard in .NET Core
                 System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                 {
                     FileName = "https://github.com/yourusername/QuickMacroLauncher",
                     UseShellExecute = true
                 });
            } catch {}
        }
        ImGui.SameLine();
        if (ImGui.Button("Report Issue"))
        {
             try {
                 System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                 {
                     FileName = "https://github.com/yourusername/QuickMacroLauncher/issues",
                     UseShellExecute = true
                 });
            } catch {}
        }
    }

    private void DrawDeleteConfirmPopup()
    {
        bool open = deletingCategory != null;
        if (ImGui.BeginPopupModal("Delete Category##popup", ref open,
            ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.Text($"Delete category \"{deletingCategory}\"?");
            ImGui.Text("Macros will not be deleted, only uncategorized.");
            ImGui.Spacing();

            if (ImGui.Button("Delete", new Vector2(80, 0)))
            {
                categoryService.DeleteCategory(deletingCategory!);
                deletingCategory = null;
                ImGui.CloseCurrentPopup();
            }
            ImGui.SameLine();
            if (ImGui.Button("Cancel", new Vector2(80, 0)))
            {
                deletingCategory = null;
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }
        if (!open) deletingCategory = null;
    }

    private void DrawRenamePopup()
    {
        bool open = renamingCategory != null;
        if (ImGui.BeginPopupModal("Rename Category##popup", ref open,
            ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.Text("New name:");
            ImGui.SetNextItemWidth(200);
            ImGui.InputText("##renameCat", ref renameCategoryName, 64);

            ImGui.Spacing();

            if (ImGui.Button("Rename", new Vector2(80, 0)))
            {
                if (categoryService.RenameCategory(renamingCategory!, renameCategoryName))
                {
                    renamingCategory = null;
                    ImGui.CloseCurrentPopup();
                }
            }
            ImGui.SameLine();
            if (ImGui.Button("Cancel", new Vector2(80, 0)))
            {
                renamingCategory = null;
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }
        if (!open) renamingCategory = null;
    }
}
