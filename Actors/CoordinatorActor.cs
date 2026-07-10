using Akka.Actor;
using Akka.Event;
using GitHubIssueSentiment.Messages;

namespace GitHubIssueSentiment.Actors;


public class CoordinatorActor : UntypedActor
{
    private readonly ILoggingAdapter _log = Context.GetLogger();
    private readonly Dictionary<string, IActorRef> _issueActors = new();

    protected override void OnReceive(object message)
    {
        switch (message)
        {
            case NewComment nc:
                GetOrCreate(nc.Owner, nc.Repo, nc.IssueNumber).Forward(nc);
                break;

            case GetIssueReport gr:
                GetOrCreate(gr.Owner, gr.Repo, gr.IssueNumber).Forward(gr);
                break;
        }
    }

    private IActorRef GetOrCreate(string owner, string repo, int number)
    {
        var key = $"{owner}/{repo}#{number}";
        if (_issueActors.TryGetValue(key, out var actor))
            return actor;

        var name = "issue-" + Sanitize($"{owner}-{repo}-{number}");
        actor = Context.ActorOf(
            IssueActor.Props(owner, repo, number).WithDispatcher("issue-dispatcher"),
            name);

        _issueActors[key] = actor;
        _log.Info("Kreiran IssueActor za {0}", key);
        return actor;
    }

    private static string Sanitize(string s)
    {
        var result = new System.Text.StringBuilder();

        foreach (char c in s)
        {
            if (char.IsLetterOrDigit(c) || c == '-')
            {
                result.Append(c);
            }
            else
            {
                result.Append('_');
            }
        }

        return result.ToString();
    }

    public static Props Props() => Akka.Actor.Props.Create(() => new CoordinatorActor());
}