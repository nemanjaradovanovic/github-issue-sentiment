using Akka.Actor;
using Akka.Event;
using GitHubIssueSentiment.Messages;
using GitHubIssueSentiment.Models;
using VaderSharp2;

namespace GitHubIssueSentiment.Actors;


public class IssueActor : UntypedActor
{
    private readonly ILoggingAdapter _log = Context.GetLogger();

    private readonly string _owner;
    private readonly string _repo;
    private readonly int _number;

    // interno stanje aktora
    private readonly Dictionary<long, CommentSentiment> _comments = new();
    private readonly SentimentIntensityAnalyzer _analyzer = new();

    public IssueActor(string owner, string repo, int number)
    {
        _owner = owner;
        _repo = repo;
        _number = number;
    }

    protected override void PreStart() => _log.Info("IssueActor {0}/{1}#{2} pokrenut", _owner, _repo, _number);

    protected override void OnReceive(object message)
    {
        switch (message)
        {
            case NewComment nc:
                HandleNewComment(nc.Comment);
                break;

            case GetIssueReport:
                Sender.Tell(BuildReport());
                break;
        }
    }

    private void HandleNewComment(CommentInfo c)
    {
        if (_comments.ContainsKey(c.Id))
            return; // vec analiziran, preskoci

        var r = _analyzer.PolarityScores(c.Body);
        var label = Label(r.Compound);

        _comments[c.Id] = new CommentSentiment(
            c.Id, c.Author, c.Body, c.CreatedAt,
            r.Positive, r.Negative, r.Neutral, r.Compound, label);

        _log.Info("[{0}/{1}#{2}] Nov komentar @{3} -> {4} (compound={5:F3})",
            _owner, _repo, _number, c.Author, label, r.Compound);
    }

    private IssueReport BuildReport()
    {
        var list = _comments.Values.OrderBy(c => c.CreatedAt).ToList();

        int pos = list.Count(c => c.Label == "Positive");
        int neg = list.Count(c => c.Label == "Negative");
        int neu = list.Count(c => c.Label == "Neutral");
        double avg;
        if (list.Count > 0)
        {
            avg = list.Average(c => c.Compound);
        }
        else
        {
            avg = 0.0;
        }

        return new IssueReport(
            _owner, _repo, _number,
            list.Count, Math.Round(avg, 4),
            pos, neu, neg, Label(avg), list);
    }

    private static string Label(double compound)
    {
        if (compound >= 0.05)
            return "Positive";
        else if (compound <= -0.05)
            return "Negative";
        else
            return "Neutral";
    }

    public static Props Props(string owner, string repo, int number) =>
        Akka.Actor.Props.Create(() => new IssueActor(owner, repo, number));
}