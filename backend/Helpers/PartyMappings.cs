using backend.Models;
using backend.Models.DTOs;

namespace backend.Helpers;

public static class PartyMappings
{
    public static PartyDto ToDto(this Party party) =>
        new(party.Id, party.PartyName, party.PartyAbbreviation.ToString(), party.PartyUrl, party.LogoUrl);
}
