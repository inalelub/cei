using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using backend.Data;
using backend.Models;
using backend.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace backend.Tests.integration;

/// <summary>
/// One confirmed account per ID number. Runs on SQL Server, because the in-memory provider ignores unique indexes.
/// </summary>
public sealed class IdentityNumberUniquenessTests(SqlServerApiFactory factory) : IClassFixture<SqlServerApiFactory>
{
    private const string Password = "CorrectHorse1!";

    [Fact]
    public async Task Register_AnswersATakenIdNumberLikeAFreeOne()
    {
        var takenIdNumber = TestIdentityNumbers.Next();
        await CreateConfirmedUser(UniqueEmail(), takenIdNumber);
        var takenEmail = UniqueEmail();
        var freeEmail = UniqueEmail();
        using var client = factory.CreateTestClient();

        var taken = await Register(client, takenEmail, takenIdNumber);
        var free = await Register(client, freeEmail, TestIdentityNumbers.Next());

        Assert.Equal(HttpStatusCode.OK, free.StatusCode);
        Assert.Equal(free.StatusCode, taken.StatusCode);
        Assert.Equal(await free.Content.ReadAsStringAsync(), await taken.Content.ReadAsStringAsync());
        // Both inboxes get the same confirmation email, so the inbox doesn't tell either.
        Assert.Equal("Confirm your email", Assert.Single(factory.EmailSender.Messages, message => message.To == takenEmail).Subject);
        Assert.Equal("Confirm your email", Assert.Single(factory.EmailSender.Messages, message => message.To == freeEmail).Subject);
    }

    [Fact]
    public async Task ConfirmEmail_RefusesAnIdNumberAConfirmedAccountHasAndDeletesTheNewAccount()
    {
        var idNumber = TestIdentityNumbers.Next();
        var ownerEmail = UniqueEmail();
        await CreateConfirmedUser(ownerEmail, idNumber);
        var email = UniqueEmail();
        using var client = factory.CreateTestClient();
        await Register(client, email, idNumber);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userId = await db.Users.Where(user => user.Email == email).Select(user => user.Id).SingleAsync();
        Assert.True(await db.Addresses.AnyAsync(address => address.ApplicationUserId == userId));

        var response = await Confirm(client, email);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("IdentityNumberTaken", await response.Content.ReadAsStringAsync());
        var remaining = await db.Users.Where(user => user.IdentityNumber == idNumber).Select(user => user.Email).ToListAsync();
        Assert.Equal([ownerEmail], remaining);
        Assert.False(await db.Addresses.AnyAsync(address => address.ApplicationUserId == userId));
    }

    [Fact]
    public async Task ConfirmEmail_RegisteringSomeoneElsesIdNumberFirstDoesNotBlockThem()
    {
        var idNumber = TestIdentityNumbers.Next();
        var squatterEmail = UniqueEmail();
        var ownerEmail = UniqueEmail();
        using var client = factory.CreateTestClient();
        await Register(client, squatterEmail, idNumber);
        await Register(client, ownerEmail, idNumber);

        var owner = await Confirm(client, ownerEmail);
        var squatter = await Confirm(client, squatterEmail);

        Assert.Equal(HttpStatusCode.OK, owner.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, squatter.StatusCode);
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.True((await userManager.FindByEmailAsync(ownerEmail))?.EmailConfirmed);
        Assert.Null(await userManager.FindByEmailAsync(squatterEmail));
    }

    [Fact]
    public async Task ConfirmEmail_SimultaneousConfirmationsLeaveOneConfirmedAccount()
    {
        const int accounts = 5;
        var idNumber = TestIdentityNumbers.Next();
        var emails = Enumerable.Range(0, accounts).Select(_ => UniqueEmail()).ToList();
        using var client = factory.CreateTestClient();
        foreach (var email in emails) await Register(client, email, idNumber);

        // Release all confirmations together so they race to be the first confirmed account
        using var start = new SemaphoreSlim(0);
        var confirmations = emails.Select(async email =>
        {
            await start.WaitAsync();
            return (await Confirm(client, email)).StatusCode;
        }).ToList();
        start.Release(accounts);
        var statuses = await Task.WhenAll(confirmations);

        Assert.Equal(1, statuses.Count(status => status == HttpStatusCode.OK));
        Assert.Equal(accounts - 1, statuses.Count(status => status == HttpStatusCode.Conflict));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var remaining = await db.Users.SingleAsync(user => user.IdentityNumber == idNumber);
        Assert.True(remaining.EmailConfirmed);
    }

    [Fact]
    public async Task Migration_KeepsOneConfirmedAccountPerIdNumberPreferringTheOneThatVoted()
    {
        var connectionString = await SqlServerApiFactory.NewDatabaseConnectionString();
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options);
        var migrator = db.GetService<IMigrator>();
        // The schema just before the unique index, when duplicates could still be saved
        await migrator.MigrateAsync("MakeVotesAnonymous");
        var shared = TestIdentityNumbers.Next();
        var other = TestIdentityNumbers.Next();
        db.Users.AddRange(
            User("not-voted@example.test", shared, confirmed: true, withAddress: true),
            User("voted@example.test", shared, confirmed: true, hasVoted: true),
            User("unconfirmed@example.test", shared, confirmed: false),
            User("other@example.test", other, confirmed: true));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await migrator.MigrateAsync();

        var remaining = await db.Users.Select(user => user.Email).ToListAsync();
        Assert.Equal(["other@example.test", "unconfirmed@example.test", "voted@example.test"], remaining.Order());
        Assert.Empty(await db.Addresses.ToListAsync());
    }

    private static ApplicationUser User(string email, string idNumber, bool confirmed, bool hasVoted = false, bool withAddress = false) => new()
    {
        UserName = email,
        Email = email,
        EmailConfirmed = confirmed,
        HasVoted = hasVoted,
        FirstName = "Test",
        LastName = "Voter",
        IdentityNumber = idNumber,
        PhoneNumber = "0123456789",
        Address = withAddress
            ? new Address { Street = "1 Church Street", Suburb = "Arcadia", City = "Pretoria", Province = Provinces.GP, ZipCode = "0083" }
            : null
    };

    private async Task CreateConfirmedUser(string email, string idNumber)
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var result = await userManager.CreateAsync(User(email, idNumber, confirmed: true), Password);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(error => error.Description)));
    }

    private static async Task<HttpResponseMessage> Register(HttpClient client, string email, string idNumber)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            userName = email,
            firstName = "Test",
            lastName = "Voter",
            identityNumber = idNumber,
            phoneNumber = "0123456789",
            password = Password,
            address = new { street = "1 Church Street", suburb = "Arcadia", city = "Pretoria", province = "GP", postalCode = "0083" }
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return response;
    }

    // Follows the link in the confirmation email sent to this address.
    private Task<HttpResponseMessage> Confirm(HttpClient client, string email)
    {
        var message = Assert.Single(factory.EmailSender.Messages, sent => sent.To == email && sent.Subject == "Confirm your email");
        var link = WebUtility.HtmlDecode(Regex.Match(message.HtmlMessage, "href=\"([^\"]+)\"").Groups[1].Value);
        var query = QueryHelpers.ParseQuery(new Uri(link).Query);
        return client.GetAsync($"/api/auth/confirm-email?email={Uri.EscapeDataString(query["email"]!)}&token={Uri.EscapeDataString(query["token"]!)}");
    }

    private static string UniqueEmail() => $"id-{Guid.NewGuid():N}@example.test";
}
