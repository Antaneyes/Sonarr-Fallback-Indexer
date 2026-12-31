using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(1003)]
    public class unique_series_translations : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Execute.Sql("DELETE FROM \"SeriesTranslations\" WHERE \"Id\" NOT IN (SELECT MAX(\"Id\") FROM \"SeriesTranslations\" GROUP BY \"SeriesId\", \"Language\")");

            Create.Index("IX_SeriesTranslations_SeriesId_Language")
                .OnTable("SeriesTranslations")
                .OnColumn("SeriesId").Ascending()
                .OnColumn("Language").Ascending()
                .WithOptions().Unique();
        }
    }
}
