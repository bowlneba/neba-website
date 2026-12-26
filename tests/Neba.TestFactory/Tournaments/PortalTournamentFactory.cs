using Bogus;

using Neba.Website.Server.Tournaments.Portal;

namespace Neba.TestFactory.Tournaments;

public static class PortalTournamentFactory
{
    public const string ValidId = "01JSTX1234567890ABCDEFGHIJ";
    public const string ValidName = "Winter Singles";
    public const string ValidTournamentType = "Singles";
    public const string ValidStatus = "Scheduled";
    public const int ValidTeamSize = 1;
    public const string ValidLogoSrc = "/images/neba-singles.jpg";
    public static readonly DateOnly ValidStartDate = new(2027, 1, 16);
    public static readonly DateOnly ValidEndDate = new(2027, 1, 17);

    public static PortalTournament Create(
        string? id = null,
        string? name = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        string? tournamentType = null,
        string? status = null,
        string? logoSrc = null,
        string? bowlingCenterName = null,
        string? bowlingCenterCity = null,
        string? bowlingCenterState = null,
        int? teamSize = null)
        => new()
        {
            Id = id ?? ValidId,
            Name = name ?? ValidName,
            StartDate = startDate ?? ValidStartDate,
            EndDate = endDate ?? ValidEndDate,
            TournamentType = tournamentType ?? ValidTournamentType,
            Status = status ?? ValidStatus,
            TeamSize = teamSize ?? ValidTeamSize,
            LogoSrc = logoSrc ?? ValidLogoSrc,
            BowlingCenterName = bowlingCenterName,
            BowlingCenterCity = bowlingCenterCity,
            BowlingCenterState = bowlingCenterState,
        };

    public static IReadOnlyCollection<PortalTournament> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<PortalTournament>()
            .CustomInstantiator(f =>
            {
                var start = f.Date.SoonDateOnly(365, ValidStartDate);

                return Create(
                    id: f.Random.String2(26, "0123456789ABCDEFGHJKMNPQRSTVWXYZ"),
                    name: f.Company.CompanyName(),
                    startDate: start,
                    endDate: start.AddDays(f.Random.Int(0, 2)),
                    bowlingCenterName: f.Company.CompanyName(),
                    bowlingCenterCity: f.Address.City(),
                    bowlingCenterState: f.Address.StateAbbr());
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}