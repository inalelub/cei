using backend.Models;
using backend.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace backend.Data
{
    public static class DatabaseSeeder
    {
        // Logo URLs are taken from each party's own website (its site icon, or the logo in its page header) and
        // loaded from there, so a party that changes its site can break one. Checked in December 2026.
        // No logo: the EFF website refuses automated requests, the ATM website loads its logo from a domain that
        // no longer exists, and the DA logo is drawn inline in its page rather than served as an image.
        public static void SeedParties(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Party>().HasData(
                new Party { Id = 1, PartyName = "African Christian Democratic Party", PartyAbbreviation = Parties.ACDP, PartyUrl = "https://www.acdp.org.za", LogoUrl = "https://acdp.org.za/wp-content/uploads/2023/10/cropped-ACDP-favicon-192x192.png" },
                new Party { Id = 2, PartyName = "Economic Freedom Fighters", PartyAbbreviation = Parties.EFF, PartyUrl = "https://www.effonline.org" },
                new Party { Id = 3, PartyName = "ActionSA", PartyAbbreviation = Parties.ACTION_SA, PartyUrl = "https://www.actionsa.org.za", LogoUrl = "https://www.actionsa.org.za/wp-content/uploads/2020/12/cropped-ActionSA_ICON_06-1-192x192.png" },
                new Party { Id = 4, PartyName = "Al Jama-ah", PartyAbbreviation = Parties.ALJAMA, PartyUrl = "https://www.aljama.co.za", LogoUrl = "https://www.aljama.co.za/wp-content/uploads/2020/03/cropped-aljama-logo-192x192.jpg" },
                new Party { Id = 5, PartyName = "African National Congress", PartyAbbreviation = Parties.ANC, PartyUrl = "https://www.anc1912.org.za", LogoUrl = "https://www.anc1912.org.za/wp-content/uploads/2022/05/cropped-ANC-Header-Logo-1.png" },
                new Party { Id = 6, PartyName = "African Transformation Movement", PartyAbbreviation = Parties.ATM, PartyUrl = "https://atm-sa.co.za" },
                new Party { Id = 7, PartyName = "Build One South Africa", PartyAbbreviation = Parties.BOSA, PartyUrl = "https://bosa.co.za", LogoUrl = "https://bosa.co.za/wp-content/uploads/2026/09/cropped-fav-icon-192x192.png" },
                new Party { Id = 8, PartyName = "Democratic Alliance", PartyAbbreviation = Parties.DA, PartyUrl = "https://www.da.org.za" },
                new Party { Id = 9, PartyName = "Freedom Front Plus", PartyAbbreviation = Parties.FFP, PartyUrl = "https://www.vfplus.org.za", LogoUrl = "https://www.vfplus.org.za/wp-content/uploads/2022/11/cropped-vfplus-logo-01-192x192.png" },
                new Party { Id = 10, PartyName = "GOOD", PartyAbbreviation = Parties.GOOD, PartyUrl = "https://forgood.org.za", LogoUrl = "https://forgood.org.za/wp-content/uploads/2020/07/cropped-GOODLOGO-192x192.webp" },
                new Party { Id = 11, PartyName = "Inkatha Freedom Party", PartyAbbreviation = Parties.IFP, PartyUrl = "https://www.ifp.org.za", LogoUrl = "https://ifp.org.za/wp-content/uploads/2024/02/ifp-logo.webp" },
                new Party { Id = 12, PartyName = "National Coloured Congress", PartyAbbreviation = Parties.NCC, PartyUrl = "https://www.nationalcolouredcongress.org.za", LogoUrl = "https://www.nationalcolouredcongress.org.za/assets/images/200x200.jpg" },
                new Party { Id = 13, PartyName = "Patriotic Alliance", PartyAbbreviation = Parties.PA, PartyUrl = "https://mypa.org.za", LogoUrl = "https://mypa.org.za/wp-content/uploads/2024/02/Favicon-41.png" },
                new Party { Id = 14, PartyName = "Pan Africanist Congress", PartyAbbreviation = Parties.PAC, PartyUrl = "https://www.pac.org.za", LogoUrl = "https://pac.org.za/wp-content/themes/pac-azania/assets/images/logo.jpg" },
                new Party { Id = 15, PartyName = "Rise Mzansi", PartyAbbreviation = Parties.RISE, PartyUrl = "https://risemzansi.co.za", LogoUrl = "https://cdn.prod.website-files.com/6512abc58b1468c2e0784360/6542558ad4daeb87dc342d16_Webclip.svg" },
                new Party { Id = 16, PartyName = "Umkhonto We Sizwe", PartyAbbreviation = Parties.MK, PartyUrl = "https://www.mkparty.org.za", LogoUrl = "https://www.mkparty.org.za/brand/mk-party-logo.png" },
                new Party { Id = 17, PartyName = "United African Transformation", PartyAbbreviation = Parties.UAT, PartyUrl = "https://www.uat2023.org.za", LogoUrl = "https://www.uat2023.org.za/sitepad-data/uploads/2024/09/cropped-UAT-Party-Logo.jpg" },
                new Party { Id = 18, PartyName = "United Democratic Movement", PartyAbbreviation = Parties.UDM, PartyUrl = "https://www.udm.org.za", LogoUrl = "https://www.udm.org.za/home_modal/logo.png" }
            );
        }
    }
}
