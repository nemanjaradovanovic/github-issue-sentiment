namespace GitHubIssueSentiment.Messages;

// Jedan komentar sa izracunatim sentimentom (VADER rezultati).
public record CommentSentiment(
    long Id, string Author, string Body, DateTime CreatedAt,
    double Positive, double Negative, double Neutral, double Compound, string Label);

// Kompletan izvestaj za jedan Issue koji aktor vraca web serveru.
public record IssueReport(
    string Owner, string Repo, int IssueNumber,
    int CommentCount, double AverageCompound,
    int PositiveCount, int NeutralCount, int NegativeCount,
    string OverallLabel,
    IReadOnlyList<CommentSentiment> Comments);