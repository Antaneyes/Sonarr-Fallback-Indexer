using System;
using System.Linq;
using Dapper;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class unique_series_translationsFixture : MigrationTest<unique_series_translations>
    {
        [Test]
        public void should_deduplicate_series_translations_and_enforce_uniqueness()
        {
            using var db = WithDapperMigrationTestDb(c =>
            {
                c.Insert.IntoTable("SeriesTranslations").Row(new
                {
                    SeriesId = 472,
                    TmdbId = 259731,
                    Language = "es-ES",
                    Title = "Old Title",
                    LastUpdated = new DateTime(2026, 12, 31, 7, 0, 54, DateTimeKind.Utc)
                });

                c.Insert.IntoTable("SeriesTranslations").Row(new
                {
                    SeriesId = 472,
                    TmdbId = 259731,
                    Language = "es-ES",
                    Title = "Él y ella",
                    LastUpdated = new DateTime(2026, 12, 31, 7, 0, 55, DateTimeKind.Utc)
                });

                c.Insert.IntoTable("SeriesTranslations").Row(new
                {
                    SeriesId = 472,
                    TmdbId = 259731,
                    Language = "en-US",
                    Title = "His & Hers",
                    LastUpdated = new DateTime(2026, 12, 31, 7, 0, 55, DateTimeKind.Utc)
                });
            });

            var items = db.Query<SeriesTranslation1003>("SELECT \"Id\", \"SeriesId\", \"Language\", \"Title\" FROM \"SeriesTranslations\" ORDER BY \"Id\"").ToList();

            items.Should().HaveCount(2);
            items.Single(i => i.Language == "es-ES").Title.Should().Be("Él y ella");
            items.Single(i => i.Language == "en-US").Title.Should().Be("His & Hers");

            Action duplicateInsert = () => db.Execute(
                "INSERT INTO \"SeriesTranslations\" (\"SeriesId\", \"TmdbId\", \"Language\", \"Title\", \"LastUpdated\") VALUES (@SeriesId, @TmdbId, @Language, @Title, @LastUpdated)",
                new
                {
                    SeriesId = 472,
                    TmdbId = 259731,
                    Language = "es-ES",
                    Title = "Duplicate",
                    LastUpdated = new DateTime(2026, 12, 31, 7, 1, 0, DateTimeKind.Utc)
                });

            duplicateInsert.Should().Throw<Exception>();
        }
    }

    public class SeriesTranslation1003
    {
        public int Id { get; set; }
        public int SeriesId { get; set; }
        public string Language { get; set; }
        public string Title { get; set; }
    }
}
