using System.Collections.Generic;
using Newtonsoft.Json;

namespace QuickMacroLauncher.Data;

public class MacroSharePayload
{
    [JsonProperty("id")]
    public int UnifiedId { get; set; } // 0-199 (0-99 individual, 100-199 shared)

    [JsonProperty("name")]
    public string Name { get; set; } = "";

    [JsonProperty("icon")]
    public uint IconId { get; set; }

    [JsonProperty("lines")]
    public List<string> Lines { get; set; } = new();
}

public class GroupShareCode
{
    [JsonProperty("v")]
    public int Version { get; set; } = 2;

    [JsonProperty("t")]
    public string Type { get; set; } = "group";

    [JsonProperty("name")]
    public string GroupName { get; set; } = "";

    [JsonProperty("order")]
    public int DisplayOrder { get; set; } = 0;

    [JsonProperty("macros")]
    public List<MacroSharePayload> Macros { get; set; } = new();
}

public class MacroShareCode
{
    [JsonProperty("v")]
    public int Version { get; set; } = 2;

    [JsonProperty("t")]
    public string Type { get; set; } = "macro";

    [JsonProperty("macro")]
    public MacroSharePayload Macro { get; set; } = new();
}



