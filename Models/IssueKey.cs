namespace GitHubIssueSentiment.Models;

// Jedinstveni identifikator jednog Issue-a 
// Record automatski poredjenje po vrednosti 
public record IssueKey(string Owner, string Repo, int Number)
{
    public override string ToString() => $"{Owner}/{Repo}#{Number}";
}