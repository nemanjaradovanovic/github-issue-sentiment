namespace GitHubIssueSentiment.Messages;

// Poruka koju web server salje aktorima kada korisnik trazi rezultate za dati Issue.
public record GetIssueReport(string Owner, string Repo, int IssueNumber);