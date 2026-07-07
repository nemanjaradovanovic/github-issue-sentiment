# GitHub Issue Sentiment (Rx.NET + Akka.NET)

Konzolni web server koji pomocu **Rx.NET** i **GitHub REST API-ja** prikuplja komentare
zadatih Issue-a, emituje ih kao poruke **Akka.NET** aktorima, a aktori cuvaju komentare
po Issue-u kao interno stanje i racunaju **Sentiment analizu** (VaderSharp2).

## Arhitektura
- **Rx.NET** (`Services/GitHubRxService.cs`) — periodicno poziva GitHub API, mapira i
  filtrira komentare, pa ih emituje kao `NewComment` poruke aktorima.
- **Akka.NET aktori** (`Actors/`) — `CoordinatorActor` rutira poruke; `IssueActor` cuva
  komentare jednog Issue-a i radi sentiment analizu.
- **Web server** (`Program.cs`) — prima HTTP zahteve, prevodi ih u poruke aktorima
  (`GetIssueReport`) i vraca rezultat. Ne poziva GitHub direktno.

## Pokretanje
1. (Opciono) kopiraj `.env.example` u `.env` i upisi `GITHUB_TOKEN`.
2. `dotnet run` (ili F5 u Visual Studio).
3. U browseru otvori `http://localhost:5000` i popuni formu,
   ili direktno `http://localhost:5000/analyze?owner=dotnet&repo=runtime&issue=1`.

Konzola loguje sve primljene zahteve i detalje obrade.
