using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Contracts.Memberships;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Tournaments.Registration")]
public sealed class RegistrationConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory(DisplayName = "A registration reads back with and without a lane")]
    [InlineData(true, TestDisplayName = "With a lane")]
    [InlineData(false, TestDisplayName = "Without a lane")]
    public async Task Save_ShouldRoundTrip(bool hasLane)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (squadId, bowlerIds) = await SeedSquadAsync(1, ct);
        var lane = hasLane ? LaneAssignmentFactory.Create() : null;
        var registration = RegistrationFactory.Create(
            squadId, bowlerIds[0], status: RegistrationStatus.Reserved, laneAssignment: lane, hasLane: hasLane);

        // Act
        await SaveAsync(ct, registration);
        await using var db = fixture.CreateDbContext();
        var saved = await db.Registrations.SingleAsync(ct);

        // Assert
        saved.Id.ShouldBe(registration.Id);
        saved.SquadId.ShouldBe(squadId);
        saved.BowlerId.ShouldBe(bowlerIds[0]);
        saved.Status.ShouldBe(RegistrationStatus.Reserved);
        saved.LaneAssignment.ShouldBe(lane);
        saved.BowlerMembershipId.ShouldBeNull();
        saved.LegacyId.ShouldBe(RegistrationFactory.ValidLegacyId);
    }

    [Fact(DisplayName = "A second registration for one bowler in one squad is refused")]
    public async Task Save_ShouldRefuseSecondRegistrationForBowlerAndSquad()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (squadId, bowlerIds) = await SeedSquadAsync(1, ct);
        await SaveAsync(ct, RegistrationFactory.Create(squadId, bowlerIds[0], legacyId: 1));

        // Act & Assert
        await Should.ThrowAsync<UniqueConstraintException>(
            () => SaveAsync(ct, RegistrationFactory.Create(squadId, bowlerIds[0], legacyId: 2)));
    }

    [Fact(DisplayName = "A second registration with the same legacy ID is refused")]
    public async Task Save_ShouldRefuseSecondLegacyId()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (squadId, bowlerIds) = await SeedSquadAsync(2, ct);
        await SaveAsync(ct, RegistrationFactory.Create(squadId, bowlerIds[0], legacyId: 7));

        // Act & Assert
        await Should.ThrowAsync<UniqueConstraintException>(
            () => SaveAsync(ct, RegistrationFactory.Create(squadId, bowlerIds[1], legacyId: 7)));
    }

    [Fact(DisplayName = "Two registrations made on the website can both have no legacy ID")]
    public async Task Save_ShouldAllowTwoNullLegacyIds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (squadId, bowlerIds) = await SeedSquadAsync(2, ct);
        await SaveAsync(ct,
            RegistrationFactory.Create(squadId, bowlerIds[0], legacyId: 1),
            RegistrationFactory.Create(squadId, bowlerIds[1], legacyId: 2));
        await using var db = fixture.CreateDbContext();

        // Act
        var updated = await db.Database.ExecuteSqlRawAsync("UPDATE app.registrations SET legacy_id = NULL", ct);

        // Assert
        updated.ShouldBe(2);
    }

    [Fact(DisplayName = "Deleting a membership clears the registration's link to it")]
    public async Task DeleteMembership_ShouldClearTheLink()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (squadId, bowlerIds) = await SeedSquadAsync(1, ct);
        BowlerMembershipId membershipId;

        await using (var db = fixture.CreateDbContext())
        {
            var bowler = await db.Bowlers.Include(b => b.Memberships).SingleAsync(b => b.Id == bowlerIds[0], ct);
            var start = new DateOnly(2026, 1, 15);
            bowler.AddLegacyMembership(1, MembershipType.New, 40m, start, new DateOnly(2026, 12, 31));
            membershipId = bowler.Memberships.Single().Id;
            db.Registrations.Add(RegistrationFactory.Create(squadId, bowlerIds[0], bowlerMembershipId: membershipId));
            await db.SaveChangesAsync(ct);
        }

        // Act
        await using (var db = fixture.CreateDbContext())
        {
            db.Remove(await db.Set<BowlerMembership>().SingleAsync(ct));
            await db.SaveChangesAsync(ct);
        }

        // Assert
        await using var verify = fixture.CreateDbContext();
        var saved = await verify.Registrations.SingleAsync(ct);
        saved.BowlerMembershipId.ShouldBeNull();
    }

    [Theory(DisplayName = "Deleting a squad or bowler deletes the registration")]
    [InlineData(true, TestDisplayName = "Squad")]
    [InlineData(false, TestDisplayName = "Bowler")]
    public async Task DeleteParent_ShouldDeleteRegistration(bool deleteSquad)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (squadId, bowlerIds) = await SeedSquadAsync(1, ct);
        var bowlerId = bowlerIds[0];
        await SaveAsync(ct, RegistrationFactory.Create(squadId, bowlerId));
        await using var db = fixture.CreateDbContext();

        // Act
        var deleted = deleteSquad
            ? await db.Set<Squad>().Where(squad => squad.Id == squadId).ExecuteDeleteAsync(ct)
            : await db.Bowlers.Where(bowler => bowler.Id == bowlerId).ExecuteDeleteAsync(ct);

        // Assert
        deleted.ShouldBe(1);
        (await db.Registrations.AnyAsync(ct)).ShouldBeFalse();
    }

    private async Task<(SquadId SquadId, IReadOnlyList<BowlerId> BowlerIds)> SeedSquadAsync(
        int bowlers, CancellationToken ct)
    {
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var tournament = await TaxPaySeed.SeedTournamentAsync(
            fixture, season, new DateOnly(2026, 6, 14), ct, squads: [[]]);
        var bowlerIds = await TaxPaySeed.SeedBowlersAsync(fixture, bowlers, ct);

        return (tournament.Squads.Single().Id, bowlerIds);
    }

    private async Task SaveAsync(CancellationToken ct, params Registration[] registrations)
    {
        await using var db = fixture.CreateDbContext();
        db.Registrations.AddRange(registrations);
        await db.SaveChangesAsync(ct);
    }
}