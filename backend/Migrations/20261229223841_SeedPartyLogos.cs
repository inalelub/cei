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
                value: "https://acdp.org.za/wp-content/uploads/2023/10/cropped-ACDP-favicon-192x192.png");

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 3,
                column: "LogoUrl",
                value: "https://www.actionsa.org.za/wp-content/uploads/2020/12/cropped-ActionSA_ICON_06-1-192x192.png");

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "https://www.aljama.co.za/wp-content/uploads/2020/03/cropped-aljama-logo-192x192.jpg", "https://www.aljama.co.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 5,
                column: "LogoUrl",
                value: "https://www.anc1912.org.za/wp-content/uploads/2022/05/cropped-ANC-Header-Logo-1.png");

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
                values: new object[] { "https://bosa.co.za/wp-content/uploads/2026/09/cropped-fav-icon-192x192.png", "https://bosa.co.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 9,
                column: "LogoUrl",
                value: "https://www.vfplus.org.za/wp-content/uploads/2022/11/cropped-vfplus-logo-01-192x192.png");

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "https://forgood.org.za/wp-content/uploads/2020/07/cropped-GOODLOGO-192x192.webp", "https://forgood.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 11,
                column: "LogoUrl",
                value: "https://ifp.org.za/wp-content/uploads/2024/02/ifp-logo.webp");

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 12,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "https://www.nationalcolouredcongress.org.za/assets/images/200x200.jpg", "https://www.nationalcolouredcongress.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "https://mypa.org.za/wp-content/uploads/2024/02/Favicon-41.png", "https://mypa.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 14,
                column: "LogoUrl",
                value: "https://pac.org.za/wp-content/themes/pac-azania/assets/images/logo.jpg");

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "https://cdn.prod.website-files.com/6512abc58b1468c2e0784360/6542558ad4daeb87dc342d16_Webclip.svg", "https://risemzansi.co.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 16,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "https://www.mkparty.org.za/brand/mk-party-logo.png", "https://www.mkparty.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 17,
                columns: new[] { "LogoUrl", "PartyUrl" },
                values: new object[] { "https://www.uat2023.org.za/sitepad-data/uploads/2024/09/cropped-UAT-Party-Logo.jpg", "https://www.uat2023.org.za" });

            migrationBuilder.UpdateData(
                table: "Parties",
                keyColumn: "Id",
                keyValue: 18,
                column: "LogoUrl",
                value: "https://www.udm.org.za/home_modal/logo.png");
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
