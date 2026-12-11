namespace Sinyalio.Dtos.Signals;

/// <summary>What a moderator writes on a signal: a clearer title than its first report's, and a summary.</summary>
public class UpdateSignalTextDto
{
    public string Title { get; set; } = default!;

    /// <summary>Empty clears it.</summary>
    public string? Summary { get; set; }
}
