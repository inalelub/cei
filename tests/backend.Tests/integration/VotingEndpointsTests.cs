using System.Net;
using System.Net.Http.Json;
using backend.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace backend.Tests.integration;

public sealed class VotingEndpointsTests : IClassFixture<SqlServerApiFactory>
{
    private const string Password = "CorrectHorse1!";
    private readonly SqlServerApiFactory _factory;

    public VotingEndpointsTests(SqlServerApiFactory factory) => _factory = factory;

    [Theory]
    [InlineData("/api/voting/parties")]
    [InlineData("/api/voting/parties/1")]
    [InlineData("/api/voting/status")]
    public async Task ProtectedEndpoints_RejectAnonymousRequests(string url)
    {
        using var client = _factory.CreateTestClient();

        var response = await client.GetAsync(url);

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Vote_RejectsAnonymousRequests()
    {
        using var client = _factory.CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/voting/vote", new { partyId = 1 });

        Assert.NotEqual(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task GetParties_ReturnsSeededParties()
    {
        using var client = await LoggedInClient();

        var parties = await client.GetFromJsonAsync<List<PartyResponse>>("/api/voting/parties");

        Assert.NotNull(parties);
        Assert.Equal(18, parties.Count);
        Assert.Contains(parties, p => p.PartyAbbreviation == "ANC");
    }

    [Fact]
    public async Task GetPartyById_ReturnsParty()
    {
        using var client = await LoggedInClient();

        var party = await client.GetFromJsonAsync<PartyResponse>("/api/voting/parties/5");

        Assert.NotNull(party);
        Assert.Equal(5, party.Id);
        Assert.Equal("ANC", party.PartyAbbreviation);
    }

    [Fact]
    public async Task GetPartyById_ReturnsNotFoundForUnknownParty()
    {
        using var client = await LoggedInClient();

        var response = await client.GetAsync("/api/voting/parties/9999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Vote_RecordsAnonymousVoteAndMarksUserAsVoted()
    {
        // Fresh database so the single vote row is this test's
        await using var factory = new SqlServerApiFactory();
        var email = UniqueEmail();
        using var client = await LoggedInClient(factory, email);
        var before = DateTime.UtcNow;

        var response = await client.PostAsJsonAsync("/api/voting/vote", new { partyId = 5 });

        var after = DateTime.UtcNow;
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == email);
        var vote = await db.Votes.SingleAsync();
        Assert.True(user.HasVoted);
        Assert.Equal(5, vote.PartyId);
        // CastAt is stored rounded down to the hour so it can't be matched to the voter by timing
        Assert.Equal(0, vote.CastAt.Ticks % TimeSpan.TicksPerHour);
        Assert.InRange(vote.CastAt, before.AddHours(-1), after);
        // A random (version 4) key, not a counter or a sequential GUID, so rows don't keep the order votes were cast in
        Assert.Equal(4, vote.Id.Version);
    }

    [Fact]
    public async Task VotesTable_HasNoColumnLinkingAVoteToAUser()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var columns = await db.Database
            .SqlQuery<string>($"SELECT COLUMN_NAME AS [Value] FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Votes'")
            .ToListAsync();

        Assert.Equal(["CastAt", "Id", "PartyId"], columns.Order());
    }

    [Fact]
    public async Task Vote_ConcurrentRequestsFromSameUser_RecordExactlyOneVote()
    {
        await using var factory = new SqlServerApiFactory();
        var email = UniqueEmail();
        using var client = await LoggedInClient(factory, email);
        const int attempts = 10;

        // Release all requests together so they race past the HasVoted check at the same time
        using var start = new SemaphoreSlim(0);
        var requests = Enumerable.Range(0, attempts).Select(async _ =>
        {
            await start.WaitAsync();
            return (await client.PostAsJsonAsync("/api/voting/vote", new { partyId = 5 })).StatusCode;
        }).ToList();
        start.Release(attempts);
        var statuses = await Task.WhenAll(requests);

        Assert.Equal(1, statuses.Count(s => s == HttpStatusCode.Created));
        Assert.Equal(attempts - 1, statuses.Count(s => s == HttpStatusCode.Conflict));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(1, await db.Votes.CountAsync());
        Assert.True((await db.Users.SingleAsync(u => u.Email == email)).HasVoted);
    }

    [Fact]
    public async Task Vote_WorksWhenUserNameDiffersFromEmail()
    {
        var email = UniqueEmail();
        using var client = await LoggedInClient(email, userName: $"user-{Guid.NewGuid():N}");

        var response = await client.PostAsJsonAsync("/api/voting/vote", new { partyId = 5 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Vote_ReturnsConflictWhenUserVotesTwice()
    {
        using var client = await LoggedInClient();
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/voting/vote", new { partyId = 5 })).StatusCode);

        var second = await client.PostAsJsonAsync("/api/voting/vote", new { partyId = 8 });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Theory]
    [InlineData("/api/voting/vote", 9999)]
    [InlineData("/api/voting/vote", null)]
    [InlineData("/api/voting/vote?partyId=5", null)] // the party is read from the body only, never the URL
    public async Task Vote_ReturnsNotFoundForMissingOrUnknownParty_AndDoesNotConsumeVote(string url, int? partyId)
    {
        using var client = await LoggedInClient();

        var response = await client.PostAsJsonAsync(url, new { partyId });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var status = await client.GetFromJsonAsync<StatusResponse>("/api/voting/status");
        Assert.NotNull(status);
        Assert.False(status.HasVoted);
    }

    [Fact]
    public async Task Status_ReflectsVotingState()
    {
        using var client = await LoggedInClient();

        var before = await client.GetFromJsonAsync<StatusResponse>("/api/voting/status");
        await client.PostAsJsonAsync("/api/voting/vote", new { partyId = 2 });
        var after = await client.GetFromJsonAsync<StatusResponse>("/api/voting/status");

        Assert.False(before!.HasVoted);
        Assert.True(after!.HasVoted);
    }

    [Fact]
    public async Task Results_ArePublic_IncludeZeroVoteParties_AndCalculatePercentages()
    {
        // Use a fresh host so counts are not affected by other tests
        await using var factory = new SqlServerApiFactory();
        await VoteAs(factory, UniqueEmail(), partyId: 5);
        await VoteAs(factory, UniqueEmail(), partyId: 5);
        await VoteAs(factory, UniqueEmail(), partyId: 5);
        await VoteAs(factory, UniqueEmail(), partyId: 8);
        using var anonymous = factory.CreateTestClient();

        var results = await anonymous.GetFromJsonAsync<ResultsResponse>("/api/voting/results");

        Assert.NotNull(results);
        Assert.Equal(4, results.TotalVotes);
        Assert.Equal(18, results.Parties.Count);
        var anc = results.Parties.Single(p => p.PartyId == 5);
        Assert.Equal(3, anc.VoteCount);
        Assert.Equal(75, anc.VotePercentage);
        Assert.Equal(25, results.Parties.Single(p => p.PartyId == 8).VotePercentage);
        Assert.Equal(0, results.Parties.Single(p => p.PartyId == 1).VoteCount);
        Assert.Equal(5, results.Parties[0].PartyId); // ordered by votes, descending
    }

    [Fact]
    public async Task Results_WithNoVotes_ReturnZeroPercentages()
    {
        await using var factory = new SqlServerApiFactory();
        using var anonymous = factory.CreateTestClient();

        var results = await anonymous.GetFromJsonAsync<ResultsResponse>("/api/voting/results");

        Assert.NotNull(results);
        Assert.Equal(0, results.TotalVotes);
        Assert.All(results.Parties, p => Assert.Equal(0, p.VotePercentage));
    }

    [Fact]
    public async Task Stats_ArePublic_AndReportTurnout()
    {
        await using var factory = new SqlServerApiFactory();
        await VoteAs(factory, UniqueEmail(), partyId: 5);
        await CreateUser(factory, UniqueEmail());
        using var anonymous = factory.CreateTestClient();

        var stats = await anonymous.GetFromJsonAsync<StatsResponse>("/api/voting/stats");

        Assert.NotNull(stats);
        Assert.Equal(1, stats.TotalVotes);
        Assert.Equal(2, stats.TotalUsers);
        Assert.Equal(1, stats.TotalVotedUsers);
        Assert.Equal(1, stats.TotalNonVotedUsers);
        Assert.Equal(50, stats.TurnoutPercentage);
    }

    [Fact]
    public async Task Stats_WithNoUsers_ReturnZeroTurnout()
    {
        await using var factory = new SqlServerApiFactory();
        using var anonymous = factory.CreateTestClient();

        var stats = await anonymous.GetFromJsonAsync<StatsResponse>("/api/voting/stats");

        Assert.NotNull(stats);
        Assert.Equal(0, stats.TurnoutPercentage);
    }

    [Theory]
    [InlineData(1, 2, "ElectionNotStarted")] // before
    [InlineData(-2, -1, "ElectionEnded")] // after
    public async Task Vote_OutsideElectionPeriod_IsRejected_AndDoesNotConsumeVote(int startsInDays, int endsInDays, string expectedCode)
    {
        await using var factory = new SqlServerApiFactory();
        await using var election = WithElectionPeriod(factory, startsInDays, endsInDays);
        var email = UniqueEmail();
        using var client = await LoggedInClient(election, email);

        var response = await client.PostAsJsonAsync("/api/voting/vote", new { partyId = 5 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        Assert.Equal([expectedCode], problem!.Codes);
        using var scope = election.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(0, await db.Votes.CountAsync());
        Assert.False((await db.Users.SingleAsync(u => u.Email == email)).HasVoted);
    }

    [Fact]
    public async Task Vote_DuringElectionPeriod_IsAccepted()
    {
        await using var factory = new SqlServerApiFactory();
        await using var election = WithElectionPeriod(factory, startsInDays: -1, endsInDays: 1);
        using var client = await LoggedInClient(election, UniqueEmail());

        var response = await client.PostAsJsonAsync("/api/voting/vote", new { partyId = 5 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // The same test host, with a voting period placed relative to now.
    private static WebApplicationFactory<Program> WithElectionPeriod(SqlServerApiFactory factory, int startsInDays, int endsInDays) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Election:Start"] = DateTime.UtcNow.AddDays(startsInDays).ToString("O"),
                ["Election:End"] = DateTime.UtcNow.AddDays(endsInDays).ToString("O")
            })));

    private Task<HttpClient> LoggedInClient(string? email = null, string? userName = null) =>
        LoggedInClient(_factory, email ?? UniqueEmail(), userName);

    private static async Task<HttpClient> LoggedInClient(WebApplicationFactory<Program> factory, string email, string? userName = null)
    {
        userName ??= email;
        await CreateUser(factory, email, userName);
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.PostAsJsonAsync("/api/auth/login", new { userName, password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    private static async Task VoteAs(SqlServerApiFactory factory, string email, int partyId)
    {
        using var client = await LoggedInClient(factory, email);
        var response = await client.PostAsJsonAsync("/api/voting/vote", new { partyId });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task CreateUser(WebApplicationFactory<Program> factory, string email, string? userName = null)
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            UserName = userName ?? email,
            Email = email,
            EmailConfirmed = true,
            FirstName = "Test",
            LastName = "Voter",
            IdentityNumber = TestIdentityNumbers.Next(),
            PhoneNumber = "0123456789"
        };

        var result = await userManager.CreateAsync(user, Password);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(e => e.Description)));
    }

    private static string UniqueEmail() => $"vote-{Guid.NewGuid():N}@example.test";

    private sealed record ProblemResponse(string[] Codes);
    private sealed record PartyResponse(int Id, string PartyName, string PartyAbbreviation);
    private sealed record StatusResponse(string UserId, bool HasVoted);
    private sealed record PartyResultResponse(int PartyId, string PartyName, string PartyAbbreviation, int VoteCount, double VotePercentage);
    private sealed record ResultsResponse(int TotalVotes, List<PartyResultResponse> Parties);
    private sealed record StatsResponse(int TotalVotes, int TotalUsers, int TotalVotedUsers, int TotalNonVotedUsers, double TurnoutPercentage);
}
