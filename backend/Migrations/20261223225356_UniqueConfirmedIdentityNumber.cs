using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class UniqueConfirmedIdentityNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The index can't be created while two confirmed accounts share an ID number, so keep one of them: the one that has voted,
            // so that person can't vote again, otherwise any one (Users has no creation date to tell which is newer).
            // Unconfirmed accounts are left alone, as the index doesn't cover them. Addresses don't cascade, so they go first;
            // the other user tables cascade, and votes stay, as they aren't linked to users.
            migrationBuilder.Sql(
                """
                WITH [Ranked] AS (
                    SELECT [Id], ROW_NUMBER() OVER (PARTITION BY [IdentityNumber] ORDER BY [HasVoted] DESC, [Id]) AS [Position]
                    FROM [Users]
                    WHERE [EmailConfirmed] = 1)
                SELECT [Id] INTO #Duplicates FROM [Ranked] WHERE [Position] > 1;

                DELETE FROM [Addresses] WHERE [ApplicationUserId] IN (SELECT [Id] FROM #Duplicates);
                DELETE FROM [Users] WHERE [Id] IN (SELECT [Id] FROM #Duplicates);
                DROP TABLE #Duplicates;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Users_IdentityNumber_Confirmed",
                table: "Users",
                column: "IdentityNumber",
                unique: true,
                filter: "[EmailConfirmed] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The duplicate accounts Up deleted can't be brought back.
            migrationBuilder.DropIndex(
                name: "IX_Users_IdentityNumber_Confirmed",
                table: "Users");
        }
    }
}
