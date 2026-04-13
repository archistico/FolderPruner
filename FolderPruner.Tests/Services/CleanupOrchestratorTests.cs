using System.IO;
using FluentAssertions;
using FolderPruner.Core.Configuration;
using FolderPruner.Core.Matching;
using FolderPruner.Core.Services;
using FolderPruner.Tests.TestHelpers;
using Xunit;

namespace FolderPruner.Tests.Services
{
    public sealed class CleanupOrchestratorTests
    {
        private static CleanupOrchestrator CreateOrchestrator()
        {
            CleanupConfiguration configuration = new CleanupConfiguration
            {
                ExactFileNames = { "Thumbs.db", "desktop.ini", ".DS_Store" },
                FilePatterns = { "*.tmp", "~$*" }
            };

            ExclusionMatcher matcher = new ExclusionMatcher(configuration);
            FolderAnalyzer analyzer = new FolderAnalyzer(matcher);
            FolderCleanupPlanner planner = new FolderCleanupPlanner();
            FolderCleaner cleaner = new FolderCleaner();

            return new CleanupOrchestrator(analyzer, planner, cleaner);
        }

        [Fact]
        public void Simulate_Should_Return_OneCycle_Only()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "OnlyExcluded");
            TestFileSystemBuilder.CreateFile(folder, "Thumbs.db");

            CleanupOrchestrator orchestrator = CreateOrchestrator();

            var summary = orchestrator.Simulate(temp.Path);

            summary.IsSimulation.Should().BeTrue();
            summary.ExecutedCycles.Should().Be(1);
            summary.TotalCandidateFolders.Should().Be(1);
            Directory.Exists(folder).Should().BeTrue();
        }

        [Fact]
        public void Clean_Should_Run_MultipleCycles_Until_NoMoreCandidates()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string parent = TestFileSystemBuilder.CreateDirectory(temp.Path, "A");
            string child = TestFileSystemBuilder.CreateDirectory(parent, "B");
            TestFileSystemBuilder.CreateFile(child, "Thumbs.db");

            CleanupOrchestrator orchestrator = CreateOrchestrator();

            var summary = orchestrator.Clean(temp.Path, 3);

            Directory.Exists(child).Should().BeFalse();
            Directory.Exists(parent).Should().BeFalse();

            summary.ExecutedCycles.Should().BeGreaterThanOrEqualTo(2);
            summary.TotalDeletedFiles.Should().Be(1);
            summary.TotalDeletedFolders.Should().Be(2);
        }

        [Fact]
        public void Clean_Should_Stop_When_MaxCyclesIsReached()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string parent = TestFileSystemBuilder.CreateDirectory(temp.Path, "A");
            string child = TestFileSystemBuilder.CreateDirectory(parent, "B");
            TestFileSystemBuilder.CreateFile(child, "Thumbs.db");

            CleanupOrchestrator orchestrator = CreateOrchestrator();

            var summary = orchestrator.Clean(temp.Path, 1);

            Directory.Exists(child).Should().BeFalse();
            Directory.Exists(parent).Should().BeTrue();

            summary.ExecutedCycles.Should().Be(1);
            summary.TotalDeletedFolders.Should().Be(1);
        }

        [Fact]
        public void Clean_Should_Stop_Immediately_When_NothingToDelete()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            TestFileSystemBuilder.CreateFile(temp.Path, "important/photo.jpg");

            CleanupOrchestrator orchestrator = CreateOrchestrator();

            var summary = orchestrator.Clean(temp.Path, 5);

            summary.ExecutedCycles.Should().Be(1);
            summary.TotalDeletedFolders.Should().Be(0);
            summary.TotalDeletedFiles.Should().Be(0);
            summary.StoppedBecauseNothingMoreToDo.Should().BeTrue();
        }

        [Fact]
        public void Clean_Should_Throw_When_MaxCycles_IsInvalid()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            CleanupOrchestrator orchestrator = CreateOrchestrator();

            FluentActions.Invoking(() => orchestrator.Clean(temp.Path, 0))
                .Should()
                .Throw<System.ArgumentOutOfRangeException>();
        }
    }
}