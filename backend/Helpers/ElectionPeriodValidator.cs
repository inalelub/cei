using backend.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace backend.Helpers;

public static class ElectionPeriodValidator
{
    /// <summary>The refusal for a vote outside the voting period, or <c>null</c> while voting is open.</summary>
    public static ProblemHttpResult? Validate(ElectionSettings election, DateTimeOffset now)
    {
        if (!election.HasStarted(now))
            return Refusal("ElectionNotStarted", "Voting has not opened yet.", election);

        return election.HasEnded(now) ? Refusal("ElectionEnded", "Voting has closed.", election) : null;
    }

    // The code tells clients which side of the voting period they are on.
    private static ProblemHttpResult Refusal(string code, string detail, ElectionSettings election) => TypedResults.Problem(
        detail: detail,
        statusCode: StatusCodes.Status403Forbidden,
        extensions: new Dictionary<string, object?> { ["codes"] = new[] { code }, ["start"] = election.Start, ["end"] = election.End });
}
