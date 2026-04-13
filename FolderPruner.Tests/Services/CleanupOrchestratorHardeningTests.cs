using System;
using System.IO;
using FolderPruner.Core.Configuration;
using FolderPruner.Core.Matching;
using FolderPruner.Core.Services;
using FolderPruner.Tests.TestHelpers;
using Xunit;

namespace FolderPruner.Tests.Services
{
    /// <summary>
    /// Test hardening per l'orchestrazione multi-ciclo.
    /// </summary>
    public sealed class CleanupOrchestratorHardeningTests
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
        public void Clean_Should_Delete_DeepChain_OverMultipleCycles()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string level1 = TestFileSystemBuilder.CreateDirectory(temp.Path, "A");
            string level2 = TestFileSystemBuilder.CreateDirectory(level1, "B");
            string level3 = TestFileSystemBuilder.CreateDirectory(level2, "C");
            string level4 = TestFileSystemBuilder.CreateDirectory(level3, "D");

            TestFileSystemBuilder.CreateFile(level4, "Thumbs.db");

            CleanupOrchestrator orchestrator = CreateOrchestrator();

            var summary = orchestrator.Clean(temp.Path, 10);

            Assert.False(Directory.Exists(level4));
            Assert.False(Directory.Exists(level3));
            Assert.False(Directory.Exists(level2));
            Assert.False(Directory.Exists(level1));

            Assert.True(summary.ExecutedCycles >= 4);
            Assert.Equal(4, summary.TotalDeletedFolders);
            Assert.Equal(1, summary.TotalDeletedFiles);
        }

        [Fact]
        public void Clean_Should_Leave_ImportantSiblingFolders_Untouched()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string deletable = TestFileSystemBuilder.CreateDirectory(temp.Path, "DeleteMe");
            string keep = TestFileSystemBuilder.CreateDirectory(temp.Path, "KeepMe");

            TestFileSystemBuilder.CreateFile(deletable, "Thumbs.db");
            TestFileSystemBuilder.CreateFile(keep, "photo.jpg");

            CleanupOrchestrator orchestrator = CreateOrchestrator();

            var summary = orchestrator.Clean(temp.Path, 3);

            Assert.False(Directory.Exists(deletable));
            Assert.True(Directory.Exists(keep));
            Assert.Equal(1, summary.TotalDeletedFolders);
            Assert.Equal(1, summary.TotalDeletedFiles);
        }

        [Fact]
        public void Clean_Should_Stop_Early_When_NothingElse_Remains()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Single");
            TestFileSystemBuilder.CreateFile(folder, "Thumbs.db");

            CleanupOrchestrator orchestrator = CreateOrchestrator();

            var summary = orchestrator.Clean(temp.Path, 20);

            Assert.True(summary.ExecutedCycles < 20);
            Assert.True(summary.StoppedBecauseNothingMoreToDo);
        }

        [Fact]
        public void Simulate_Should_Not_Modify_FileSystem()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "OnlyExcluded");
            string file = TestFileSystemBuilder.CreateFile(folder, "Thumbs.db");

            CleanupOrchestrator orchestrator = CreateOrchestrator();

            var summary = orchestrator.Simulate(temp.Path);

            Assert.True(summary.IsSimulation);
            Assert.True(Directory.Exists(folder));
            Assert.True(File.Exists(file));
        }

        [Fact]
        public void Simulate_Should_Throw_When_RootDoesNotExist()
        {
            CleanupOrchestrator orchestrator = CreateOrchestrator();

            Assert.Throws<DirectoryNotFoundException>(() => orchestrator.Simulate(@"C:\__not_existing__"));
        }
    }
}