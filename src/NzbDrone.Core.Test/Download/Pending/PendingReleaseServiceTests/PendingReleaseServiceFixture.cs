using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Download.Pending.PendingReleaseServiceTests
{
    [TestFixture]
    public class PendingReleaseServiceFixture : CoreTest<PendingReleaseService>
    {
        private void GivenPendingRelease()
        {
            Mocker.GetMock<IPendingReleaseRepository>()
                              .Setup(v => v.All())
                              .Returns(new List<PendingRelease>
                              {
                                  new PendingRelease { Release = new ReleaseInfo { IndexerId = 1 } }
                              });
        }

        [Test]
        public void retry_metadata_is_isolated_for_versions_sharing_a_release()
        {
            var release = new ReleaseInfo { IndexerId = 1 };
            Mocker.GetMock<IIndexerStatusService>().Setup(s => s.GetBlockedProviders()).Returns(new List<IndexerStatus>());
            Mocker.GetMock<IPendingReleaseRepository>().Setup(s => s.All()).Returns(new List<PendingRelease>
            {
                new PendingRelease { Release = release, MovieId = 2, MovieVersionId = 7,
                    AdditionalInfo = new PendingReleaseAdditionalInfo { IsFailureRetry = true } },
                new PendingRelease { Release = release, MovieId = 2, MovieVersionId = 8 }
            });

            var pending = Subject.GetPending();

            pending[0].PendingMovieVersionId.Should().Be(7);
            pending[0].PendingIsFailureRetry.Should().BeTrue();
            pending[1].PendingMovieVersionId.Should().Be(8);
            pending[1].PendingIsFailureRetry.Should().BeFalse();
            release.PendingIsFailureRetry.Should().BeFalse();
        }

        [Test]
        public void should_not_ignore_pending_items_from_available_indexer()
        {
            Mocker.GetMock<IIndexerStatusService>()
                .Setup(v => v.GetBlockedProviders())
                .Returns(new List<IndexerStatus>());

            GivenPendingRelease();

            var results = Subject.GetPending();

            results.Should().NotBeEmpty();
            Mocker.GetMock<IMakeDownloadDecision>()
                  .Verify(v => v.GetRssDecision(It.Is<List<ReleaseInfo>>(d => d.Count == 0), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_ignore_pending_items_from_unavailable_indexer()
        {
            Mocker.GetMock<IIndexerStatusService>()
                .Setup(v => v.GetBlockedProviders())
                .Returns(new List<IndexerStatus> { new IndexerStatus { ProviderId = 1, DisabledTill = DateTime.UtcNow.AddHours(2) } });

            GivenPendingRelease();

            var results = Subject.GetPending();

            results.Should().BeEmpty();
        }
    }
}
