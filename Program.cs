using Akka.Actor;
using Akka.Configuration;
using GitHubIssueSentiment.Actors;
using GitHubIssueSentiment.Messages;
using GitHubIssueSentiment.Models;
using GitHubIssueSentiment.Services;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5000");
builder.Logging.AddFilter("Microsoft", LogLevel.Warning); // manje buke

var app = builder.Build();
var logger = app.Logger;

// 1) Ucitavanje GitHub tokena iz .env
DotNetEnv.Env.TraversePath().Load();
var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN");

if (string.IsNullOrWhiteSpace(token))
{
    logger.LogInformation("GITHUB_TOKEN nije pronadjen - neautentifikovani pristup (limit 60 zahteva/h).");
}
else
{
    logger.LogInformation("GITHUB_TOKEN ucitan - autentifikovani pristup (limit 5000 zahteva/h).");
}

// 2) Akka.NET aktorski sistem 
var config = ConfigurationFactory.ParseString(@"
akka {
  loglevel = INFO
  stdout-loglevel = INFO
}
issue-dispatcher {
  type = Dispatcher
  executor = ""thread-pool-executor""
  throughput = 1
}");
var system = ActorSystem.Create("github-sentiment", config);
var coordinator = system.ActorOf(CoordinatorActor.Props(), "coordinator");

// 3) pokretanje Rx servisa
var client = new GitHubClient(token);
var rx = new GitHubRxService(coordinator, client, logger, TimeSpan.FromSeconds(30));
rx.Start();

// 4) web server
app.MapGet("/", () => Results.Content(HtmlHelp(), "text/html; charset=utf-8"));

app.MapGet("/analyze", async (string owner, string repo, int issue) =>
{
    logger.LogInformation("Primljen zahtev: owner={Owner} repo={Repo} issue={Issue}", owner, repo, issue);
    var key = new IssueKey(owner, repo, issue);
    try
    {
        rx.EnsureTracked(key);          // prati se ovaj issue
        await rx.FetchOnceAsync(key);   // povlace se komentari sa tog issue-a

        var report = await coordinator.Ask<IssueReport>(
            new GetIssueReport(owner, repo, issue), TimeSpan.FromSeconds(15));

        logger.LogInformation("Zahtev uspesno obradjen: {Count} komentara, ukupni sentiment = {Label}",
            report.CommentCount, report.OverallLabel);

        // Lepo formatiran (uvucen) JSON kao odgovor
        var json = System.Text.Json.JsonSerializer.Serialize(report,
            new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

        return Results.Content(json, "application/json; charset=utf-8");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Greska pri obradi zahteva za {Key}", key);
        return Results.Problem($"Greska pri obradi zahteva: {ex.Message}");
    }
});

logger.LogInformation("Web server pokrenut na http://localhost:5000");
app.Run();

static string HtmlHelp() => """
<!doctype html>
<html lang="sr"><head><meta charset="utf-8"><title>GitHub Issue Sentiment</title></head>
<body style="font-family:sans-serif;max-width:640px;margin:40px auto">
<h2>GitHub Issue Sentiment</h2>
<p>Unesi podatke o projektu i Issue-u:</p>
<form action="/analyze" method="get">
  <p>Owner: <input name="owner"></p>
  <p>Repo:&nbsp; <input name="repo"></p>
  <p>Issue #: <input name="issue"></p>
  <button type="submit">Analiziraj</button>
</form>
<p>Ili direktno preko URL-a: <code>/analyze?owner=ollama&repo=ollama&issue=17065</code></p>
</body></html>
""";