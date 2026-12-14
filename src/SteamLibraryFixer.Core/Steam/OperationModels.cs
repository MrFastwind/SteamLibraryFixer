namespace SteamLibraryFixer.Core.Steam;

/// <summary>A single human-readable step in an operation plan.</summary>
public sealed record OperationStep(string Description, string? Source = null, string? Target = null);

/// <summary>Dry-run description of a maintenance operation.</summary>
public sealed class OperationPlan
{
    public string Title { get; init; } = "";
    public List<OperationStep> Steps { get; } = new();
    public List<string> Warnings { get; } = new();
    public List<string> Errors { get; } = new();
    public bool CanApply => Errors.Count == 0 && Steps.Count > 0;
}

/// <summary>Outcome of applying an operation plan.</summary>
public sealed class OperationResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = "";
    public List<string> Log { get; init; } = new();

    public static OperationResult Ok(string message, IEnumerable<string>? log = null) =>
        new() { Success = true, Message = message, Log = log?.ToList() ?? new List<string>() };

    public static OperationResult Fail(string message, IEnumerable<string>? log = null) =>
        new() { Success = false, Message = message, Log = log?.ToList() ?? new List<string>() };
}
