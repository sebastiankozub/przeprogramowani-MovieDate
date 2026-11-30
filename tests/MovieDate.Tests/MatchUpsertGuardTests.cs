using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using MovieDate.Data;

namespace MovieDate.Tests;

/// <summary>
/// Guards the hand-typed column list of the raw-SQL upsert in <c>MatchService.UpsertMirroredAsync</c>. The test
/// reads the <see cref="Match"/> columns from the EF model (no database needed), so adding or removing a mapped
/// property fails here instead of leaving a new column silently unwritten by recomputes.
/// </summary>
public sealed class MatchUpsertGuardTests
{
    // The columns the INSERT in MatchService.UpsertMirroredAsync writes, in its order.
    private static readonly string[] UpsertColumns =
    [
        "UserId", "CandidateId", "Score", "SharedFavorites", "SharedWatchlist", "FirstMatchedAt", "UpdatedAt",
    ];

    [Fact]
    public void Match_columns_equal_the_columns_written_by_the_upsert()
    {
        // The model is built without opening a connection, so the connection string is never used.
        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=unused")
            .Options);

        var entity = db.Model.FindEntityType(typeof(Match))!;
        var table = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());
        var modelColumns = entity.GetProperties()
            .Select(p => p.GetColumnName(table))
            .OfType<string>()
            .ToHashSet();

        Assert.True(
            modelColumns.SetEquals(UpsertColumns),
            "The Match entity's columns changed: update the hand-typed column list of the raw-SQL upsert in "
            + "MatchService.UpsertMirroredAsync (INSERT and ON CONFLICT ... DO UPDATE SET), then this test's "
            + $"UpsertColumns. Model: [{string.Join(", ", modelColumns.Order())}]; "
            + $"upsert: [{string.Join(", ", UpsertColumns.Order())}].");
    }
}
