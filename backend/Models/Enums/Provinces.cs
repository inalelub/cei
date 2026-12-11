using System.Text.Json.Serialization;

namespace backend.Models.Enums
{
    // Sent over the API by code ("GP"), stored in the database as a number.
    [JsonConverter(typeof(JsonStringEnumConverter<Provinces>))]
    public enum Provinces
    {
        LP,
        GP,
        MP,
        KZN,
        EC,
        WC,
        NC,
        NW,
        FS
    }
}