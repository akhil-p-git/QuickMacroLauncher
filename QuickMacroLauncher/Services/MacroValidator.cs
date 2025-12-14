using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace QuickMacroLauncher.Services;

public enum MacroValidationSeverity
{
    Error,
    Warning,
}

public sealed record MacroValidationIssue(
    MacroValidationSeverity Severity,
    int? LineNumber,
    string Message
);

public static class MacroValidator
{
    public const int MaxLines = 15;
    public const int MaxCharsPerLine = 180;
    public const int MinWaitSeconds = 1;
    public const int MaxWaitSeconds = 60;

    private static readonly Regex WaitTokenRegex = new(@"<wait\.(\d+)>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex WaitCommandRegex = new(@"^\s*/wait\s+(\d+)\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // A small allow-list to produce warnings (not hard errors) for unknown commands.
    private static readonly HashSet<string> KnownCommands = new(StringComparer.OrdinalIgnoreCase)
    {
        "/ac", "/action",
        "/micon", "/macroicon",
        "/wait",
        "/echo",
        "/p", "/s", "/sh", "/y", "/fc",
        "/l1", "/l2", "/l3", "/l4", "/l5", "/l6", "/l7", "/l8",
        "/statusoff",
        "/lockon", "/target", "/assist", "/focus",
        "/gs",
    };

    public static IReadOnlyList<MacroValidationIssue> Validate(string text)
    {
        var issues = new List<MacroValidationIssue>();

        var lines = SplitLines(text);

        if (lines.Count > MaxLines)
        {
            issues.Add(new MacroValidationIssue(
                MacroValidationSeverity.Error,
                null,
                $"Macro has {lines.Count} lines; maximum is {MaxLines}."
            ));
        }

        for (int i = 0; i < lines.Count; i++)
        {
            var lineNo = i + 1;
            var line = lines[i] ?? string.Empty;

            if (line.Length > MaxCharsPerLine)
            {
                issues.Add(new MacroValidationIssue(
                    MacroValidationSeverity.Error,
                    lineNo,
                    $"Line {lineNo} has {line.Length} characters; maximum is {MaxCharsPerLine}."
                ));
            }

            // /wait validation (only strict when the line is exactly a /wait command)
            var waitCmd = WaitCommandRegex.Match(line);
            if (waitCmd.Success && int.TryParse(waitCmd.Groups[1].Value, out var waitSeconds))
            {
                if (waitSeconds < MinWaitSeconds || waitSeconds > MaxWaitSeconds)
                {
                    issues.Add(new MacroValidationIssue(
                        MacroValidationSeverity.Error,
                        lineNo,
                        $"/wait value must be {MinWaitSeconds}-{MaxWaitSeconds} seconds (got {waitSeconds})."
                    ));
                }
            }

            // <wait.X> validation; enforce "at end of line" when present.
            var waitTokens = WaitTokenRegex.Matches(line);
            if (waitTokens.Count > 0)
            {
                // Require the LAST token to be at end-of-line (ignoring trailing spaces).
                var trimmed = line.TrimEnd();
                var last = waitTokens[^1];
                if (last.Index + last.Length != trimmed.Length)
                {
                    issues.Add(new MacroValidationIssue(
                        MacroValidationSeverity.Warning,
                        lineNo,
                        $"<wait.X> should appear at the end of the line."
                    ));
                }

                foreach (Match m in waitTokens)
                {
                    if (!int.TryParse(m.Groups[1].Value, out var seconds) ||
                        seconds < MinWaitSeconds || seconds > MaxWaitSeconds)
                    {
                        issues.Add(new MacroValidationIssue(
                            MacroValidationSeverity.Error,
                            lineNo,
                            $"<wait.X> value must be {MinWaitSeconds}-{MaxWaitSeconds} seconds (got '{m.Groups[1].Value}')."
                        ));
                    }
                }
            }

            // Slash command sanity check (warning only)
            var trimmedStart = line.TrimStart();
            if (trimmedStart.StartsWith("/"))
            {
                var cmd = trimmedStart.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? trimmedStart;
                if (!KnownCommands.Contains(cmd))
                {
                    issues.Add(new MacroValidationIssue(
                        MacroValidationSeverity.Warning,
                        lineNo,
                        $"Unknown command '{cmd}'. If this is a valid macro command, you can ignore this warning."
                    ));
                }
            }
        }

        return issues;
    }

    public static List<string> SplitLines(string text)
    {
        text ??= string.Empty;
        // Normalize CRLF/CR to LF, then split.
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
        return normalized.Split('\n').ToList();
    }
}



