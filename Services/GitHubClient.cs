using System.Net.Http.Headers;
using GitHubIssueSentiment.Models;
using Newtonsoft.Json.Linq;

namespace GitHubIssueSentiment.Services;

//omotac oko GitHub REST API-ja 
public class GitHubClient
{
    private readonly HttpClient _http = new();

    public GitHubClient(string? token)
    {
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("GitHubIssueSentiment");
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        _http.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");

        if (!string.IsNullOrWhiteSpace(token))
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<JArray> GetIssueCommentsAsync(IssueKey key)
    {
        var url = $"https://api.github.com/repos/{key.Owner}/{key.Repo}/issues/{key.Number}/comments?per_page=100";
        using var resp = await _http.GetAsync(url);
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadAsStringAsync();
        return JArray.Parse(body);
    }
}