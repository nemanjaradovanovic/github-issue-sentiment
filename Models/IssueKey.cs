namespace GitHubIssueSentiment.Models;

public record IssueKey(string Owner, string Repo, int Number)
{
    public override string ToString() => $"{Owner}/{Repo}#{Number}";
}



