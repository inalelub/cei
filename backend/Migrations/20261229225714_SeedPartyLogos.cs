using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class SeedPartyLogos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 1,
                column: "LogoUrl",
                value: "/party-logos/acdp.png");

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 3,
                column: "LogoUrl",
                value: "/party-logos/actionsa.png");

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "/party-logos/aljamaah.png", "https://www.aljama.co.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 5,
                column: "LogoUrl",
                value: "/party-logos/anc.png");

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 6,
                column: "PartyUrl",
                value: "https://atm-sa.co.za");

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "/party-logos/bosa.png", "https://bosa.co.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 9,
                column: "LogoUrl",
                value: "/party-logos/ffp.png");

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "/party-logos/good.png", "https://forgood.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 11,
                column: "LogoUrl",
                value: "/party-logos/ifp.png");

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 12,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "/party-logos/ncc.png", "https://www.nationalcolouredcongress.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "/party-logos/pa.png", "https://mypa.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 14,
                column: "LogoUrl",
                value: "/party-logos/pac.png");

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "/party-logos/rise.svg", "https://risemzansi.co.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 16,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "/party-logos/mk.png", "https://www.mkparty.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 17,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "/party-logos/uat.png", "https://www.uat2023.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 18,
                column: "LogoUrl",
                value: "/party-logos/udm.png");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 1,
                column: "LogoUrl",
                value: null);

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 3,
                column: "LogoUrl",
                value: null);

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { null, "https://www.aljama-ah.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 5,
                column: "LogoUrl",
                value: null);

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 6,
                column: "PartyUrl",
                value: "https://www.atm.org.za");

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { null, "https://www.buildsa.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 9,
                column: "LogoUrl",
                value: null);

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { null, "https://www.good.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 11,
                column: "LogoUrl",
                value: null);

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 12,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { null, "https://www.nccsa.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { null, "https://www.pa.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 14,
                column: "LogoUrl",
                value: null);

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { null, "https://www.risemzansi.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 16,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { null, "https://www.umkhontowesizwe.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 17,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { null, "https://www.uat.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 18,
                column: "LogoUrl",
                value: null);
        }
    }
}
