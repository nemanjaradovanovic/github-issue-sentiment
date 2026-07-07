using GitHubIssueSentiment.Models;

namespace GitHubIssueSentiment.Messages;

// Poruka koju Rx.NET emituje ka aktorima za svaki prikupljeni komentar.
public record NewComment(string Owner, string Repo, int IssueNumber, CommentInfo Comment);