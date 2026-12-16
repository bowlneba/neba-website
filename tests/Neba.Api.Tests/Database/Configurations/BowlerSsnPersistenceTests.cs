using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;

using Npgsql;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Bowlers")]
[Collection<AppDbContextFixture>]
public sealed class BowlerSsnPersistenceTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string OtherSsn = "900000002";

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private async Task<Bowler> SaveBowlerAsync(CancellationToken ct)
    {
        var bowler = BowlerFactory.Create();
        await using var context = fixture.CreateDbContext();
        context.Bowlers.Add(bowler);
        await context.SaveChangesAsync(ct);
        return bowler;
    }

    private async Task SaveAsync(BowlerSsn bowlerSsn, CancellationToken ct)
    {
        await using var context = fixture.CreateDbContext();
        context.Set<BowlerSsn>().Add(bowlerSsn);
        await context.SaveChangesAsync(ct);
    }

    private async Task<BowlerSsn?> ReloadAsync(BowlerId bowlerId, CancellationToken ct)
    {
        await using var context = fixture.CreateDbContext();
        return await context.Set<BowlerSsn>().AsNoTracking().SingleOrDefaultAsync(s => s.BowlerId == bowlerId, ct);
    }

    private async Task ReplaceAsync(BowlerId bowlerId, EncryptedValue<BowlerPii> value, SqlCaptureInterceptor capture, CancellationToken ct)
    {
        await using var context = fixture.CreateDbContext(capture);
        var tracked = await context.Set<BowlerSsn>().SingleAsync(s => s.BowlerId == bowlerId, ct);
        capture.Clear();
        tracked.Replace(value);
        await context.SaveChangesAsync(ct);
    }

    private async Task<int> ExecuteAsync(string sql, BowlerId bowlerId, CancellationToken ct, string? encrypted = null, string? hash = null)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(ct);
#pragma warning disable CA2100 // Every caller passes a constant from this file; values go in parameters
        await using var command = new NpgsqlCommand(sql, connection);
#pragma warning restore CA2100
        command.Parameters.AddWithValue("id", bowlerId.Value.ToString());
        if (encrypted is not null)
        {
            command.Parameters.AddWithValue(nameof(encrypted), encrypted);
            command.Parameters.AddWithValue(nameof(hash), hash ?? string.Empty);
        }

        return await command.ExecuteNonQueryAsync(ct);
    }

    [Fact(DisplayName = "A saved SSN should read back with the same ciphertext and hash")]
    public async Task Save_ShouldRoundTripEncryptedValue()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SaveBowlerAsync(ct);
        var bowlerSsn = BowlerSsnFactory.Create(bowlerId: bowler.Id);

        // Act
        await SaveAsync(bowlerSsn, ct);

        // Assert
        var loaded = await ReloadAsync(bowler.Id, ct);
        loaded.ShouldNotBeNull();
        loaded.Ssn.ShouldBe(bowlerSsn.Ssn);
        loaded.Ssn.ToEncrypted().ShouldBe(bowlerSsn.Ssn.ToEncrypted());
    }

    [Fact(DisplayName = "Replacing an SSN with a different hash should save as one UPDATE and read back the new value")]
    public async Task Replace_ShouldUpdateRow_WhenHashDiffers()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SaveBowlerAsync(ct);
        var original = BowlerSsnFactory.Create(bowlerId: bowler.Id);
        await SaveAsync(original, ct);
        var replacement = BowlerSsnFactory.Create(bowlerId: bowler.Id, ssn: OtherSsn).Ssn;
        var capture = new SqlCaptureInterceptor();

        // Act
        await ReplaceAsync(bowler.Id, replacement, capture, ct);

        // Assert
        var loaded = await ReloadAsync(bowler.Id, ct);
        loaded.ShouldNotBeNull();
        loaded.Ssn.ShouldBe(replacement);
        loaded.Ssn.Hash.ShouldNotBe(original.Ssn.Hash);
        capture.AnyCommandNames("UPDATE").ShouldBeTrue();
        capture.AnyCommandNames("INSERT").ShouldBeFalse();
        capture.AnyCommandNames("DELETE").ShouldBeFalse();
    }

    [Fact(DisplayName = "Replacing an SSN with the same hash and new ciphertext should save without a unique violation")]
    public async Task Replace_ShouldUpdateCiphertext_WhenHashIsTheSame()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SaveBowlerAsync(ct);
        var original = BowlerSsnFactory.Create(bowlerId: bowler.Id);
        await SaveAsync(original, ct);
        var replacement = new EncryptedValue<BowlerPii>(
            new Encrypted<BowlerPii>("re-encrypted-ciphertext"), new Hashed<BowlerPii>(original.Ssn.Hash));
        var capture = new SqlCaptureInterceptor();

        // Act
        await ReplaceAsync(bowler.Id, replacement, capture, ct);

        // Assert
        var loaded = await ReloadAsync(bowler.Id, ct);
        loaded.ShouldNotBeNull();
        loaded.Ssn.ToEncrypted().ShouldBe(new Encrypted<BowlerPii>("re-encrypted-ciphertext"));
        loaded.Ssn.Hash.ShouldBe(original.Ssn.Hash);
        capture.AnyCommandNames("INSERT").ShouldBeFalse();
        capture.AnyCommandNames("DELETE").ShouldBeFalse();
    }

    [Fact(DisplayName = "Deleting a bowler should delete its SSN row")]
    public async Task DeleteBowler_ShouldCascadeToSsn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SaveBowlerAsync(ct);
        await SaveAsync(BowlerSsnFactory.Create(bowlerId: bowler.Id), ct);

        // Act
        var deleted = await ExecuteAsync("DELETE FROM app.bowlers WHERE domain_id = @id", bowler.Id, ct);

        // Assert
        deleted.ShouldBe(1);
        (await ReloadAsync(bowler.Id, ct)).ShouldBeNull();
    }

    [Fact(DisplayName = "Two bowlers should not share an SSN hash")]
    public async Task Save_ShouldThrow_WhenAnotherBowlerHoldsTheHash()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var holder = await SaveBowlerAsync(ct);
        var other = await SaveBowlerAsync(ct);
        await SaveAsync(BowlerSsnFactory.Create(bowlerId: holder.Id), ct);

        // Act
        var exception = await Should.ThrowAsync<UniqueConstraintException>(
            () => SaveAsync(BowlerSsnFactory.Create(bowlerId: other.Id), ct));

        // Assert
        exception.ConstraintName.ShouldBe("ix_bowler_ssns_ssn_hash");
    }

    [Fact(DisplayName = "A second insert for the same bowler should fail on the primary key")]
    public async Task Save_ShouldThrow_WhenTwoInsertsRaceForOneBowler()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SaveBowlerAsync(ct);
        await using var first = fixture.CreateDbContext();
        await using var second = fixture.CreateDbContext();
        first.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowlerId: bowler.Id));
        second.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowlerId: bowler.Id, ssn: OtherSsn));
        await first.SaveChangesAsync(ct);

        // Act
        var exception = await Should.ThrowAsync<UniqueConstraintException>(() => second.SaveChangesAsync(ct));

        // Assert
        // EntityFramework.Exceptions names only indexes, so a primary key's name comes from PostgreSQL's error.
        exception.InnerException.ShouldBeOfType<PostgresException>().ConstraintName.ShouldBe("pk_bowler_ssns");
    }

    [Theory(DisplayName = "An empty ciphertext or a hash that is not 44 characters should break ck_bowler_ssns_ssn_present")]
    [InlineData("", 44)]
    [InlineData("ciphertext", 43)]
    [InlineData("ciphertext", 0)]
    public async Task Insert_ShouldBreakCheckConstraint_WhenValueIsEmptyOrCutShort(string encrypted, int hashLength)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SaveBowlerAsync(ct);
        var hash = new string('A', hashLength);

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(() => ExecuteAsync(
            "INSERT INTO financial.bowler_ssns (bowler_id, ssn_encrypted, ssn_hash) VALUES (@id, @encrypted, @hash)",
            bowler.Id, ct, encrypted, hash));

        // Assert
        exception.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
        exception.ConstraintName.ShouldBe("ck_bowler_ssns_ssn_present");
    }

    [Fact(DisplayName = "An SSN for a bowler that does not exist should fail on the foreign key")]
    public async Task Save_ShouldThrow_WhenBowlerDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlerSsn = BowlerSsnFactory.Create(bowlerId: BowlerId.New());

        // Act
        var exception = await Should.ThrowAsync<ReferenceConstraintException>(() => SaveAsync(bowlerSsn, ct));

        // Assert
        exception.ConstraintName.ShouldBe("fk_bowler_ssns_bowlers_bowler_id");
    }
}