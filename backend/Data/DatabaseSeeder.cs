using backend.Models;
using backend.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace backend.Data
{
    public static class DatabaseSeeder
    {
        // LogoUrl is a path on the website: the files are in frontend/public/party-logos. They are served by the site
        // itself, not loaded from the parties' websites, so a voter's browser never tells a party server that the
        // ballot is open (or which party is being confirmed), and a party changing its site can't break a logo.
        // The logos were copied from each party's own website in December 2026 and scaled down to 128 px.
        // No logo yet: the EFF website refuses automated requests, the ATM website loads its logo from a domain that
        // no longer exists, and the DA logo is drawn inline in its page rather than served as an image.
        public static void SeedParties(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Party>().HasData(
                new Party { Id = 1, PartyName = "African Christian Democratic Party", PartyAbbreviation = Parties.ACDP, PartyUrl = "https://www.acdp.org.za", LogoUrl = "/party-logos/acdp.png" },
                new Party { Id = 2, PartyName = "Economic Freedom Fighters", PartyAbbreviation = Parties.EFF, PartyUrl = "https://www.effonline.org" },
                new Party { Id = 3, PartyName = "ActionSA", PartyAbbreviation = Parties.ACTION_SA, PartyUrl = "https://www.actionsa.org.za", LogoUrl = "/party-logos/actionsa.png" },
                new Party { Id = 4, PartyName = "Al Jama-ah", PartyAbbreviation = Parties.ALJAMA, PartyUrl = "https://www.aljama.co.za", LogoUrl = "/party-logos/aljamaah.png" },
                new Party { Id = 5, PartyName = "African National Congress", PartyAbbreviation = Parties.ANC, PartyUrl = "https://www.anc1912.org.za", LogoUrl = "/party-logos/anc.png" },
                new Party { Id = 6, PartyName = "African Transformation Movement", PartyAbbreviation = Parties.ATM, PartyUrl = "https://atm-sa.co.za" },
                new Party { Id = 7, PartyName = "Build One South Africa", PartyAbbreviation = Parties.BOSA, PartyUrl = "https://bosa.co.za", LogoUrl = "/party-logos/bosa.png" },
                new Party { Id = 8, PartyName = "Democratic Alliance", PartyAbbreviation = Parties.DA, PartyUrl = "https://www.da.org.za" },
                new Party { Id = 9, PartyName = "Freedom Front Plus", PartyAbbreviation = Parties.FFP, PartyUrl = "https://www.vfplus.org.za", LogoUrl = "/party-logos/ffp.png" },
                new Party { Id = 10, PartyName = "GOOD", PartyAbbreviation = Parties.GOOD, PartyUrl = "https://forgood.org.za", LogoUrl = "/party-logos/good.png" },
                new Party { Id = 11, PartyName = "Inkatha Freedom Party", PartyAbbreviation = Parties.IFP, PartyUrl = "https://www.ifp.org.za", LogoUrl = "/party-logos/ifp.png" },
                new Party { Id = 12, PartyName = "National Coloured Congress", PartyAbbreviation = Parties.NCC, PartyUrl = "https://www.nationalcolouredcongress.org.za", LogoUrl = "/party-logos/ncc.png" },
                new Party { Id = 13, PartyName = "Patriotic Alliance", PartyAbbreviation = Parties.PA, PartyUrl = "https://mypa.org.za", LogoUrl = "/party-logos/pa.png" },
                new Party { Id = 14, PartyName = "Pan Africanist Congress", PartyAbbreviation = Parties.PAC, PartyUrl = "https://www.pac.org.za", LogoUrl = "/party-logos/pac.png" },
                new Party { Id = 15, PartyName = "Rise Mzansi", PartyAbbreviation = Parties.RISE, PartyUrl = "https://risemzansi.co.za", LogoUrl = "/party-logos/rise.svg" },
                new Party { Id = 16, PartyName = "Umkhonto We Sizwe", PartyAbbreviation = Parties.MK, PartyUrl = "https://www.mkparty.org.za", LogoUrl = "/party-logos/mk.png" },
                new Party { Id = 17, PartyName = "United African Transformation", PartyAbbreviation = Parties.UAT, PartyUrl = "https://www.uat2023.org.za", LogoUrl = "/party-logos/uat.png" },
                new Party { Id = 18, PartyName = "United Democratic Movement", PartyAbbreviation = Parties.UDM, PartyUrl = "https://www.udm.org.za", LogoUrl = "/party-logos/udm.png" }
            );
        }
    }
}
