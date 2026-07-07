namespace GitHubIssueSentiment.Models;

// Osnovno mapiran komentar (rezultat Rx mapiranja sirovog JSON-a sa GitHub-a).
public record CommentInfo(long Id, string Author, string Body, DateTime CreatedAt);