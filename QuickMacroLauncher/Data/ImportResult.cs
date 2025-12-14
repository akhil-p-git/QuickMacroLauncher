namespace QuickMacroLauncher.Data;

public class ImportResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int MacrosImported { get; set; }
    public int MacrosSkipped { get; set; }
    public string? CategoryName { get; set; }

    public static ImportResult Ok(string categoryName, int imported, int skipped)
    {
        return new ImportResult
        {
            Success = true,
            CategoryName = categoryName,
            MacrosImported = imported,
            MacrosSkipped = skipped
        };
    }

    public static ImportResult Error(string message)
    {
        return new ImportResult
        {
            Success = false,
            ErrorMessage = message
        };
    }
}

