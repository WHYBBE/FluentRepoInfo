namespace FluentRepoInfo.Models;

public record RepositoryItem
{
    public string Name { get; init; } = "";
    public string Path { get; init; } = "";
    public string? Description { get; init; }
    public string? PrimaryLanguage { get; init; }
    public string? License { get; init; }
    public string? Version { get; init; }
    public string? LastChange { get; init; }
}
