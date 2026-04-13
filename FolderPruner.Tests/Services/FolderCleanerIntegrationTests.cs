using System.IO;
using FluentAssertions;
using FolderPruner.Core.Configuration;
using FolderPruner.Core.Exceptions;
using FolderPruner.Core.Matching;
using FolderPruner.Core.Models;
using FolderPruner.Core.Services;
using FolderPruner.Tests.TestHelpers;
using Xunit;

namespace FolderPruner.Tests.Services
{
    public sealed class FolderCleanerIntegrationTests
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
        public void ExecuteCycle_Should_Delete_EmptyFolder()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Empty");

            FolderAnalyzer analyzer = CreateAnalyzer();
            CleanupPlan plan = analyzer.Analyze(temp.Path);
            FolderCleaner cleaner = new FolderCleaner();

            FolderCleanerCycleResult result = cleaner.ExecuteCycle(plan.DeletableFolders);

            Directory.Exists(folder).Should().BeFalse();
            result.DeletedFolders.Should().Contain(folder);
            result.DeletedFiles.Should().BeEmpty();
        }

        [Fact]
        public void ExecuteCycle_Should_Delete_ExcludedFiles_Then_DeleteFolder()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "OnlyExcluded");
            string f1 = TestFileSystemBuilder.CreateFile(folder, "Thumbs.db");
            string f2 = TestFileSystemBuilder.CreateFile(folder, "desktop.ini");

            FolderAnalyzer analyzer = CreateAnalyzer();
            CleanupPlan plan = analyzer.Analyze(temp.Path);
            FolderCleaner cleaner = new FolderCleaner();

            FolderCleanerCycleResult result = cleaner.ExecuteCycle(plan.DeletableFolders);

            File.Exists(f1).Should().BeFalse();
            File.Exists(f2).Should().BeFalse();
            Directory.Exists(folder).Should().BeFalse();

            result.DeletedFiles.Should().HaveCount(2);
            result.DeletedFolders.Should().Contain(folder);
        }

        [Fact]
        public void ExecuteCycle_Should_Delete_ReadOnly_ExcludedFiles()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "OnlyExcluded");
            string file = TestFileSystemBuilder.CreateReadOnlyFile(folder, "Thumbs.db");

            FolderAnalyzer analyzer = CreateAnalyzer();
            CleanupPlan plan = analyzer.Analyze(temp.Path);
            FolderCleaner cleaner = new FolderCleaner();

            FolderCleanerCycleResult result = cleaner.ExecuteCycle(plan.DeletableFolders);

            File.Exists(file).Should().BeFalse();
            Directory.Exists(folder).Should().BeFalse();
            result.DeletedFiles.Should().Contain(file);
        }

        [Fact]
        public void ExecuteCycle_Should_Skip_Folder_If_AlreadyMissing()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Empty");

            FolderEvaluationResult candidate = new FolderEvaluationResult
            {
                FolderPath = folder,
                IsRoot = false,
                IsReparsePoint = false,
                CanDelete = true,
                Reason = FolderDeleteReason.Empty
            };

            Directory.Delete(folder);

            FolderCleaner cleaner = new FolderCleaner();

            FolderCleanerCycleResult result = cleaner.ExecuteCycle(new[] { candidate });

            result.MissingFolders.Should().Contain(folder);
            result.DeletedFolders.Should().BeEmpty();
        }

        [Fact]
        public void ExecuteCycle_Should_Throw_When_CandidateIsNull()
        {
            FolderCleaner cleaner = new FolderCleaner();

            var action = () => cleaner.ExecuteCycle(new FolderEvaluationResult[] { null! });

            action.Should().Throw<CleanupException>();
        }

        [Fact]
        public void ExecuteCycle_Should_Throw_When_InputContainsRoot()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            FolderEvaluationResult root = new FolderEvaluationResult
            {
                FolderPath = temp.Path,
                IsRoot = true,
                CanDelete = true,
                Reason = FolderDeleteReason.Empty
            };

            FolderCleaner cleaner = new FolderCleaner();

            var action = () => cleaner.ExecuteCycle(new[] { root });

            action.Should().Throw<CleanupException>();
        }

        [Fact]
        public void ExecuteCycle_Should_Throw_When_CandidateIsReparsePointFlagged()
        {
            FolderEvaluationResult folder = new FolderEvaluationResult
            {
                FolderPath = @"C:\fake",
                IsRoot = false,
                IsReparsePoint = true,
                CanDelete = true,
                Reason = FolderDeleteReason.Empty
            };

            FolderCleaner cleaner = new FolderCleaner();

            var action = () => cleaner.ExecuteCycle(new[] { folder });

            action.Should().Throw<CleanupException>();
        }

        [Fact]
        public void ExecuteCycle_Should_Throw_When_FolderStillContainsImportantFiles()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "BrokenCandidate");
            TestFileSystemBuilder.CreateFile(folder, "photo.jpg", "x");

            FolderEvaluationResult fakeCandidate = new FolderEvaluationResult
            {
                FolderPath = folder,
                IsRoot = false,
                IsReparsePoint = false,
                CanDelete = true,
                Reason = FolderDeleteReason.Empty
            };

            FolderCleaner cleaner = new FolderCleaner();

            var action = () => cleaner.ExecuteCycle(new[] { fakeCandidate });

            action.Should().Throw<CleanupException>();
        }

        [Fact]
        public void ExecuteCycle_Should_Throw_When_ExcludedFileIsNotDirectChild()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Parent");
            string nested = TestFileSystemBuilder.CreateDirectory(folder, "Child");
            string nestedFile = TestFileSystemBuilder.CreateFile(nested, "Thumbs.db");

            FolderEvaluationResult fakeCandidate = new FolderEvaluationResult
            {
                FolderPath = folder,
                IsRoot = false,
                IsReparsePoint = false,
                CanDelete = true,
                Reason = FolderDeleteReason.OnlyExcludedFiles,
                ExcludedFiles = { nestedFile }
            };

            FolderCleaner cleaner = new FolderCleaner();

            var action = () => cleaner.ExecuteCycle(new[] { fakeCandidate });

            action.Should().Throw<CleanupException>();
        }

        [Fact]
        public void ExecuteCycle_Should_Delete_ReadOnlyFolder_When_ItIsOtherwiseDeletable()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "ReadOnlyFolder");
            DirectoryInfo directoryInfo = new DirectoryInfo(folder);
            directoryInfo.Attributes |= FileAttributes.ReadOnly;

            FolderAnalyzer analyzer = CreateAnalyzer();
            CleanupPlan plan = analyzer.Analyze(temp.Path);
            FolderCleaner cleaner = new FolderCleaner();

            FolderCleanerCycleResult result = cleaner.ExecuteCycle(plan.DeletableFolders);

            Directory.Exists(folder).Should().BeFalse();
            result.DeletedFolders.Should().Contain(folder);
        }

        [Fact]
        public void ExecuteCycle_Should_Stop_At_First_Error()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string goodFolder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Good");
            TestFileSystemBuilder.CreateFile(goodFolder, "Thumbs.db");

            string badFolder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Bad");
            TestFileSystemBuilder.CreateFile(badFolder, "photo.jpg");

            FolderEvaluationResult good = new FolderEvaluationResult
            {
                FolderPath = goodFolder,
                CanDelete = true,
                IsRoot = false,
                IsReparsePoint = false,
                Reason = FolderDeleteReason.OnlyExcludedFiles,
                ExcludedFiles = { System.IO.Path.Combine(goodFolder, "Thumbs.db") }
            };

            FolderEvaluationResult bad = new FolderEvaluationResult
            {
                FolderPath = badFolder,
                CanDelete = true,
                IsRoot = false,
                IsReparsePoint = false,
                Reason = FolderDeleteReason.Empty
            };

            FolderCleaner cleaner = new FolderCleaner();

            var action = () => cleaner.ExecuteCycle(new[] { good, bad });

            action.Should().Throw<CleanupException>();

            Directory.Exists(goodFolder).Should().BeFalse();
            Directory.Exists(badFolder).Should().BeTrue();
        }
    }
}