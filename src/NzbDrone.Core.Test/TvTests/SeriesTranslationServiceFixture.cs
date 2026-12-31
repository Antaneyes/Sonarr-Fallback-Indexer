using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource.Tmdb;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class SeriesTranslationServiceFixture : CoreTest<SeriesTranslationService>
    {
        [Test]
        public void should_return_latest_translation_when_duplicates_exist_in_get_display_titles()
        {
            var series = new Series { Id = 472, Title = "His & Hers", TmdbId = 259731 };

            Mocker.GetMock<ISeriesTranslationRepository>()
                .Setup(r => r.FindBySeriesIdsAndLanguage(It.IsAny<IEnumerable<int>>(), SeriesTranslationService.DefaultLanguage))
                .Returns(new List<SeriesTranslation>
                {
                    new SeriesTranslation
                    {
                        Id = 291,
                        SeriesId = 472,
                        Language = SeriesTranslationService.DefaultLanguage,
                        Title = "Old Title",
                        LastUpdated = new DateTime(2026, 12, 31, 7, 0, 54, DateTimeKind.Utc)
                    },
                    new SeriesTranslation
                    {
                        Id = 292,
                        SeriesId = 472,
                        Language = SeriesTranslationService.DefaultLanguage,
                        Title = "Él y ella",
                        LastUpdated = new DateTime(2026, 12, 31, 7, 0, 55, DateTimeKind.Utc)
                    }
                });

            var result = Subject.GetDisplayTitles(new[] { series, series });

            result.Should().ContainKey(472);
            result[472].Should().Be("Él y ella");
        }

        [Test]
        public void should_not_insert_duplicates_when_refresh_translation_runs_concurrently()
        {
            var series = new Series { Id = 473, Title = "Cochinas", TmdbId = 258842 };
            var stored = new List<SeriesTranslation>();
            var nextId = 1;
            var barrier = new Barrier(2);

            Mocker.GetMock<ITmdbSeriesTranslationProxy>()
                .Setup(p => p.GetSeriesTitle(series.TmdbId, SeriesTranslationService.DefaultLanguage))
                .Returns(() =>
                {
                    barrier.SignalAndWait(TimeSpan.FromSeconds(5));
                    return "Cochinas";
                });

            Mocker.GetMock<ISeriesTranslationRepository>()
                .Setup(r => r.FindBySeriesIdAndLanguage(series.Id, SeriesTranslationService.DefaultLanguage))
                .Returns(() =>
                {
                    Thread.Sleep(25);
                    return stored.FirstOrDefault(t => t.SeriesId == series.Id && t.Language == SeriesTranslationService.DefaultLanguage);
                });

            Mocker.GetMock<ISeriesTranslationRepository>()
                .Setup(r => r.Insert(It.IsAny<SeriesTranslation>()))
                .Returns<SeriesTranslation>(t =>
                {
                    t.Id = nextId++;
                    stored.Add(t);
                    return t;
                });

            Mocker.GetMock<ISeriesTranslationRepository>()
                .Setup(r => r.Update(It.IsAny<SeriesTranslation>()))
                .Returns<SeriesTranslation>(t => t);

            var t1 = Task.Run(() => Subject.RefreshTranslation(series));
            var t2 = Task.Run(() => Subject.RefreshTranslation(series));

            Task.WaitAll(t1, t2);

            stored.Should().HaveCount(1);
            Mocker.GetMock<ISeriesTranslationRepository>().Verify(r => r.Insert(It.IsAny<SeriesTranslation>()), Times.Once());
            Mocker.GetMock<ISeriesTranslationRepository>().Verify(r => r.Update(It.IsAny<SeriesTranslation>()), Times.Once());
        }

        [Test]
        public void should_delete_translations_when_series_deleted()
        {
            var deletedSeries = new List<Series>
            {
                new Series { Id = 10 },
                new Series { Id = 20 }
            };

            Subject.HandleAsync(new SeriesDeletedEvent(deletedSeries, false, false));

            Mocker.GetMock<ISeriesTranslationRepository>()
                .Verify(r => r.DeleteBySeriesIds(It.Is<IEnumerable<int>>(ids => ids.SequenceEqual(new[] { 10, 20 }))), Times.Once());
        }
    }
}
