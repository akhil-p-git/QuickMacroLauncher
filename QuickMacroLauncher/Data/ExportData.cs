using System.Collections.Generic;
using Newtonsoft.Json;

namespace QuickMacroLauncher.Data;

public class ExportData
{
    [JsonProperty("v")]
    public int Version { get; set; } = 1;

    [JsonProperty("name")]
    public string CategoryName { get; set; } = "";

    [JsonProperty("macros")]
    public List<int> MacroIds { get; set; } = new();

    [JsonProperty("order")]
    public int DisplayOrder { get; set; } = 0;

    [JsonProperty("ts")]
    public long Timestamp { get; set; } = 0;
}
