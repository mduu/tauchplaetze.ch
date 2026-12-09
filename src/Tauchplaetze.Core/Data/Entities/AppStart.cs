namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Ein Start der App mit dem Commit des Builds (Story 012). Ein neuer Commit ist ein Deploy.</summary>
internal class AppStart
{
    public int Id { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    /// <summary>Ohne Commit (lokaler Build): <c>null</c>.</summary>
    public string? Commit { get; set; }
}
