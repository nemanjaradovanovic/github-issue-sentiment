using System.Collections.Concurrent;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Akka.Actor;
using GitHubIssueSentiment.Messages;
using GitHubIssueSentiment.Models;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace GitHubIssueSentiment.Services;


public class GitHubRxService : IDisposable
{
    private readonly IActorRef _coordinator;
    private readonly GitHubClient _client;
    private readonly ILogger _logger;
    private readonly TimeSpan _pollingInterval;


    private readonly System.Reactive.Concurrency.IScheduler _scheduler =
    System.Reactive.Concurrency.TaskPoolScheduler.Default;


    private readonly ConcurrentDictionary<IssueKey, byte> _tracked = new();
    private IDisposable? _intervalSubscription;

    public GitHubRxService(IActorRef coordinator, GitHubClient client, ILogger logger, TimeSpan pollingInterval)
    {
        _coordinator = coordinator;
        _client = client;
        _logger = logger;
        _pollingInterval = pollingInterval;
    }

   
    public void Start()
    {
        _intervalSubscription = Observable
            .Interval(_pollingInterval, _scheduler)
            .Subscribe(_ => PollAllTracked());

        _logger.LogInformation("Rx servis pokrenut. Interval osvezavanja: {Sec}s", _pollingInterval.TotalSeconds);
    }


    public bool EnsureTracked(IssueKey key)
    {
        var added = _tracked.TryAdd(key, 0);
        if (added) _logger.LogInformation("Nova pracena Issue: {Key}", key);
        return added;
    }

   
    public Task FetchOnceAsync(IssueKey key)
    {
        return BuildCommentStream(key)
            .Do(c => _coordinator.Tell(new NewComment(key.Owner, key.Repo, key.Number, c)))
            .DefaultIfEmpty()
            .ToTask();
    }

    private void PollAllTracked()
    {
        foreach (var key in _tracked.Keys)
        {
            BuildCommentStream(key).Subscribe(
                onNext: c => _coordinator.Tell(new NewComment(key.Owner, key.Repo, key.Number, c)),
                onError: ex => _logger.LogError(ex, "Rx greska pri osvezavanju {Key}", key));
        }
    }

 
    private IObservable<CommentInfo> BuildCommentStream(IssueKey key)
    {
        return Observable
            .FromAsync(() => _client.GetIssueCommentsAsync(key))   // IObservable<JArray>
            .SubscribeOn(_scheduler)                               // izvrsavanje na Rx scheduler-u
            .SelectMany(arr => (IEnumerable<JToken>)arr)           // JArray -> pojedinacni komentari
            .Select(Map)                                           // mapiranje sirovog JSON-a u CommentInfo
            .Where(c => !string.IsNullOrWhiteSpace(c.Body));       // filtriranje praznih komentara
    }

    private static CommentInfo Map(JToken t) => new(
        (long)t["id"]!,
        (string?)t["user"]?["login"] ?? "unknown",
        (string?)t["body"] ?? string.Empty,
        (DateTime?)t["created_at"] ?? DateTime.UtcNow);

    public void Dispose() => _intervalSubscription?.Dispose();
}