using System.IO;
using System.Linq;
using FluentAssertions;
using FolderPruner.Core.Configuration;
using FolderPruner.Core.Matching;
using FolderPruner.Core.Models;
using FolderPruner.Core.Services;
using FolderPruner.Tests.TestHelpers;
using Xunit;

namespace FolderPruner.Tests.Services
{
    public sealed class FolderAnalyzerTests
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
        public void Analyze_Should_IncludeRoot_And_NeverDeleteIt()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            FolderAnalyzer analyzer = CreateAnalyzer();
            var plan = analyzer.Analyze(temp.Path);

            FolderEvaluationResult root = plan.AllResults.Single(x => x.FolderPath == System.IO.Path.GetFullPath(temp.Path));

            root.IsRoot.Should().BeTrue();
            root.CanDelete.Should().BeFalse();
            root.Reason.Should().Be(FolderDeleteReason.RootFolder);
        }

        [Fact]
        public void Analyze_Should_Mark_EmptyChild_As_Deletable()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Empty");

            FolderAnalyzer analyzer = CreateAnalyzer();
            var plan = analyzer.Analyze(temp.Path);

            FolderEvaluationResult result = plan.AllResults.Single(x => x.FolderPath == folder);
            result.CanDelete.Should().BeTrue();
            result.Reason.Should().Be(FolderDeleteReason.Empty);
        }

        [Fact]
        public void Analyze_Should_Mark_Folder_With_Only_ExcludedFiles_As_Deletable()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "OnlyExcluded");
            TestFileSystemBuilder.CreateFile(folder, "Thumbs.db");
            TestFileSystemBuilder.CreateFile(folder, "desktop.ini");

            FolderAnalyzer analyzer = CreateAnalyzer();
            var plan = analyzer.Analyze(temp.Path);

            FolderEvaluationResult result = plan.AllResults.Single(x => x.FolderPath == folder);

            result.CanDelete.Should().BeTrue();
            result.Reason.Should().Be(FolderDeleteReason.OnlyExcludedFiles);
            result.ExcludedFiles.Should().HaveCount(2);
            result.ImportantFiles.Should().BeEmpty();
        }

        [Fact]
        public void Analyze_Should_Use_CaseInsensitive_Matching_For_ExcludedFiles()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "OnlyExcluded");
            TestFileSystemBuilder.CreateFile(folder, "THUMBS.DB");
            TestFileSystemBuilder.CreateFile(folder, "CACHE.TMP");

            FolderAnalyzer analyzer = CreateAnalyzer();
            var plan = analyzer.Analyze(temp.Path);

            FolderEvaluationResult result = plan.AllResults.Single(x => x.FolderPath == folder);

            result.CanDelete.Should().BeTrue();
            result.ExcludedFiles.Should().HaveCount(2);
        }

        [Fact]
        public void Analyze_Should_Keep_Folder_When_Contains_Important_And_ExcludedFiles()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Mixed");
            TestFileSystemBuilder.CreateFile(folder, "Thumbs.db");
            TestFileSystemBuilder.CreateFile(folder, "photo.jpg");

            FolderAnalyzer analyzer = CreateAnalyzer();
            var plan = analyzer.Analyze(temp.Path);

            FolderEvaluationResult result = plan.AllResults.Single(x => x.FolderPath == folder);

            result.CanDelete.Should().BeFalse();
            result.Reason.Should().Be(FolderDeleteReason.ContainsImportantFiles);
            result.ExcludedFiles.Should().ContainSingle();
            result.ImportantFiles.Should().ContainSingle();
        }

        [Fact]
        public void Analyze_Should_Keep_Folder_When_Contains_ChildDirectories()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            string parent = TestFileSystemBuilder.CreateDirectory(temp.Path, "Parent");
            TestFileSystemBuilder.CreateDirectory(parent, "Child");

            FolderAnalyzer analyzer = CreateAnalyzer();
            var plan = analyzer.Analyze(temp.Path);

            FolderEvaluationResult result = plan.AllResults.Single(x => x.FolderPath == parent);

            result.CanDelete.Should().BeFalse();
            result.Reason.Should().Be(FolderDeleteReason.ContainsChildDirectories);
        }

        [Fact]
        public void Analyze_Should_Not_Promote_Parent_In_Same_Cycle()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            string parent = TestFileSystemBuilder.CreateDirectory(temp.Path, "A");
            string child = TestFileSystemBuilder.CreateDirectory(parent, "B");
            TestFileSystemBuilder.CreateFile(child, "Thumbs.db");

            FolderAnalyzer analyzer = CreateAnalyzer();
            var plan = analyzer.Analyze(temp.Path);

            FolderEvaluationResult childResult = plan.AllResults.Single(x => x.FolderPath == child);
            FolderEvaluationResult parentResult = plan.AllResults.Single(x => x.FolderPath == parent);

            childResult.CanDelete.Should().BeTrue();
            parentResult.CanDelete.Should().BeFalse();
            parentResult.Reason.Should().Be(FolderDeleteReason.ContainsChildDirectories);
        }

        [Fact]
        public void DeletableFolders_Should_Be_Ordered_By_DepthDescending_Then_Path()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string a = TestFileSystemBuilder.CreateDirectory(temp.Path, "A");
            string a1 = TestFileSystemBuilder.CreateDirectory(a, "A1");
            string b = TestFileSystemBuilder.CreateDirectory(temp.Path, "B");

            FolderAnalyzer analyzer = CreateAnalyzer();
            var plan = analyzer.Analyze(temp.Path);

            plan.DeletableFolders.Should().HaveCount(2);
            plan.DeletableFolders[0].FolderPath.Should().Be(a1);
            plan.DeletableFolders[1].FolderPath.Should().Be(b);
        }

        [Fact]
        public void Analyze_Should_Report_FileCounts_Correctly()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Counts");
            TestFileSystemBuilder.CreateFile(folder, "Thumbs.db");
            TestFileSystemBuilder.CreateFile(folder, "photo.jpg");

            FolderAnalyzer analyzer = CreateAnalyzer();
            var plan = analyzer.Analyze(temp.Path);

            FolderEvaluationResult result = plan.AllResults.Single(x => x.FolderPath == folder);

            result.FileCount.Should().Be(2);
            result.ExcludedFiles.Should().HaveCount(1);
            result.ImportantFiles.Should().HaveCount(1);
        }
    }
}