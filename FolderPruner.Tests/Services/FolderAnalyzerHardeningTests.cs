using System.IO;
using System.Linq;
using FolderPruner.Core.Configuration;
using FolderPruner.Core.Matching;
using FolderPruner.Core.Models;
using FolderPruner.Core.Services;
using FolderPruner.Tests.TestHelpers;
using Xunit;

namespace FolderPruner.Tests.Services
{
    /// <summary>
    /// Test hardening per l'analisi.
    /// </summary>
    public sealed class FolderAnalyzerHardeningTests
    {
        private static FolderAnalyzer CreateAnalyzer()
        {
            CleanupConfiguration configuration = new CleanupConfiguration
            {
                ExactFileNames = { "Thumbs.db", "desktop.ini", ".DS_Store" },
                FilePatterns = { "*.tmp", "~$*" }
            };

            ExclusionMatcher matcher = new ExclusionMatcher(configuration);
            return new FolderAnalyzer(matcher);
        }

        [Fact]
        public void Analyze_Should_Handle_ManySiblingFolders()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            for (int i = 0; i < 50; i++)
            {
                string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "D" + i);
                TestFileSystemBuilder.CreateFile(folder, "Thumbs.db");
            }

            FolderAnalyzer analyzer = CreateAnalyzer();
            var plan = analyzer.Analyze(temp.Path);

            Assert.Equal(50, plan.TotalDeletableFolders);
        }

        [Fact]
        public void Analyze_Should_Handle_UnicodeFolderAndFileNames()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Àrchévio");
            TestFileSystemBuilder.CreateFile(folder, "ß.tmp");

            FolderAnalyzer analyzer = CreateAnalyzer();
            var plan = analyzer.Analyze(temp.Path);

            FolderEvaluationResult result = plan.AllResults.Single(x => x.FolderPath == folder);

            Assert.True(result.CanDelete);
            Assert.Equal(FolderDeleteReason.OnlyExcludedFiles, result.Reason);
        }

        [Fact]
        public void Analyze_Should_Classify_FolderWithNoFilesAndNoChildren_As_Empty()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Empty");

            FolderAnalyzer analyzer = CreateAnalyzer();
            var plan = analyzer.Analyze(temp.Path);

            FolderEvaluationResult result = plan.AllResults.Single(x => x.FolderPath == folder);

            Assert.Equal(0, result.FileCount);
            Assert.Equal(0, result.ChildDirectoryCount);
            Assert.True(result.CanDelete);
        }

        [Fact]
        public void Analyze_Should_Classify_FolderWithOnlyWildcardMatches_As_Deletable()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "TempFiles");
            TestFileSystemBuilder.CreateFile(folder, "a.tmp");
            TestFileSystemBuilder.CreateFile(folder, "~$b.docx");

            FolderAnalyzer analyzer = CreateAnalyzer();
            var plan = analyzer.Analyze(temp.Path);

            FolderEvaluationResult result = plan.AllResults.Single(x => x.FolderPath == folder);

            Assert.True(result.CanDelete);
            Assert.Equal(2, result.ExcludedFiles.Count);
            Assert.Empty(result.ImportantFiles);
        }

        [Fact]
        public void Analyze_Should_Throw_When_RootPathDoesNotExist()
        {
            FolderAnalyzer analyzer = CreateAnalyzer();

            Assert.Throws<DirectoryNotFoundException>(() => analyzer.Analyze(@"C:\__not_existing__"));
        }
    }
}