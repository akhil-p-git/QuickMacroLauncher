using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using QuickMacroLauncher.Data;
using QuickMacroLauncher.Services;

namespace QuickMacroLauncher.UI;

public sealed class MacroEditorWindow : Window, IDisposable
{
    private readonly ConfigManager configManager;

    private MacroEntry? entry;
    private GameMacro? gameMacro;

    private string buffer = string.Empty;
    private bool showValidationPopup = false;
    private bool allowOverrideSave = false;
    private MacroValidationIssue[] lastIssues = Array.Empty<MacroValidationIssue>();

    public MacroEditorWindow(ConfigManager configManager)
        : base("Macro Editor##QMLMacroEditor", ImGuiWindowFlags.NoScrollbar)
    {
        this.configManager = configManager;
        Size = new Vector2(650, 450);
        SizeCondition = ImGuiCond.FirstUseEver;
        IsOpen = false;
    }

    public void Dispose() { }

    public void Open(MacroEntry entry, GameMacro? gameMacro)
    {
        this.entry = entry;
        this.gameMacro = gameMacro;

        var name = gameMacro?.Name ?? entry.CachedName ?? $"Macro {entry.MacroId}";
        WindowName = $"Edit Macro: {name}##QMLMacroEditor";

        buffer = entry.StoredText
                 ?? (gameMacro != null ? string.Join("\n", gameMacro.Lines) : string.Empty);

        allowOverrideSave = false;
        lastIssues = Array.Empty<MacroValidationIssue>();
        IsOpen = true;
    }

    public override void Draw()
    {
        if (entry == null)
        {
            ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1f), "No macro selected.");
            return;
        }

        ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1f),
            "FFXIV macro limit: 15 lines, 180 characters per line.");

        ImGui.Spacing();

        var avail = ImGui.GetContentRegionAvail();
        avail.Y -= 40; // room for buttons

        ImGui.InputTextMultiline("##macroEditorText", ref buffer, 50000, avail,
            ImGuiInputTextFlags.AllowTabInput);

        ImGui.Spacing();

        if (ImGui.Button("Save", new Vector2(100, 0)))
        {
            AttemptSave();
        }

        ImGui.SameLine();

        if (ImGui.Button("Cancel", new Vector2(100, 0)))
        {
            IsOpen = false;
        }

        ImGui.SameLine();
        ImGui.TextColored(new Vector4(0.6f, 0.6f, 0.6f, 1f), allowOverrideSave ? "Override enabled" : "");

        DrawValidationPopup();
    }

    private void AttemptSave()
    {
        var issues = MacroValidator.Validate(buffer);
        lastIssues = issues.ToArray();

        var hasErrors = issues.Any(i => i.Severity == MacroValidationSeverity.Error);
        if (hasErrors && !allowOverrideSave)
        {
            showValidationPopup = true;
            ImGui.OpenPopup("Macro Validation##QMLMacroValidation");
            return;
        }

        entry!.StoredText = buffer;
        entry.StoredTextUpdatedAt = DateTime.UtcNow;
        configManager.Save();
        IsOpen = false;
    }

    private void DrawValidationPopup()
    {
        if (!showValidationPopup) return;

        var open = showValidationPopup;
        if (ImGui.BeginPopupModal("Macro Validation##QMLMacroValidation", ref open, ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.TextColored(new Vector4(1f, 0.85f, 0.2f, 1f), "Macro validation found issues:");
            ImGui.Spacing();

            if (lastIssues.Length == 0)
            {
                ImGui.Text("No issues.");
            }
            else
            {
                foreach (var issue in lastIssues)
                {
                    var color = issue.Severity == MacroValidationSeverity.Error
                        ? new Vector4(1f, 0.3f, 0.3f, 1f)
                        : new Vector4(1f, 0.85f, 0.2f, 1f);

                    var prefix = issue.LineNumber.HasValue ? $"Line {issue.LineNumber}: " : "";
                    ImGui.TextColored(color, $"{issue.Severity}: {prefix}{issue.Message}");
                }
            }

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            if (ImGui.Button("Back to Editor", new Vector2(140, 0)))
            {
                showValidationPopup = false;
                ImGui.CloseCurrentPopup();
            }

            ImGui.SameLine();

            if (ImGui.Button("Save Anyway", new Vector2(140, 0)))
            {
                allowOverrideSave = true;
                showValidationPopup = false;
                ImGui.CloseCurrentPopup();
                AttemptSave();
            }

            ImGui.EndPopup();
        }

        showValidationPopup = open;
    }
}



