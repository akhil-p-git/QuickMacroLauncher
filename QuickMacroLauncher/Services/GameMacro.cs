using System.Collections.Generic;
using System.Linq;

namespace QuickMacroLauncher.Services;

public class GameMacro
{
    public int Slot { get; set; }
    public bool IsShared { get; set; }
    public string Name { get; set; } = "";
    public uint IconId { get; set; }
    public List<string> Lines { get; set; } = new();

    /// <summary>
    /// Get display ID (0-99 for individual, 100-199 for shared)
    /// </summary>
    public int DisplayId => IsShared ? Slot + 100 : Slot;

    /// <summary>
    /// Get preview text (first N lines)
    /// </summary>
    public string GetPreview(int lineCount = 3)
    {
        return string.Join("\n", Lines.Take(lineCount));
    }
}

