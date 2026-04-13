using System;
using System.IO;
using FolderPruner.Core.Configuration;
using FolderPruner.Core.Exceptions;
using FolderPruner.Core.Matching;
using FolderPruner.Core.Models;
using FolderPruner.Core.Services;
using FolderPruner.Tests.TestHelpers;
using Xunit;

namespace FolderPruner.Tests.Services
{
    /// <summary>
    /// Test hardening per il cleaner su casi estremi e sporchi di filesystem.
    /// </summary>
    public sealed class FolderCleanerHardeningTests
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
        public void ExecuteCycle_Should_Delete_ManyExcludedFiles_In_OneFolder()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "BulkExcluded");

            for (int i = 0; i < 100; i++)
            {
                TestFileSystemBuilder.CreateFile(folder, $"temp{i}.tmp");
            }

            FolderAnalyzer analyzer = CreateAnalyzer();
            CleanupPlan plan = analyzer.Analyze(temp.Path);
            FolderCleaner cleaner = new FolderCleaner();

            FolderCleanerCycleResult result = cleaner.ExecuteCycle(plan.DeletableFolders);

            Assert.False(Directory.Exists(folder));
            Assert.Equal(100, result.DeletedFiles.Count);
            Assert.Single(result.DeletedFolders);
        }

        [Fact]
        public void ExecuteCycle_Should_Handle_UnicodeFileNames_When_ExcludedByPattern()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Unicode");
            string file = TestFileSystemBuilder.CreateFile(folder, "àèìòù.tmp");

            FolderAnalyzer analyzer = CreateAnalyzer();
            CleanupPlan plan = analyzer.Analyze(temp.Path);
            FolderCleaner cleaner = new FolderCleaner();

            FolderCleanerCycleResult result = cleaner.ExecuteCycle(plan.DeletableFolders);

            Assert.False(File.Exists(file));
            Assert.False(Directory.Exists(folder));
            Assert.Contains(file, result.DeletedFiles);
        }

        [Fact]
        public void ExecuteCycle_Should_Handle_VeryDeepTree_OneCycleAtATime()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string current = temp.Path;

            for (int i = 0; i < 10; i++)
            {
                current = TestFileSystemBuilder.CreateDirectory(current, "L" + i);
            }

            TestFileSystemBuilder.CreateFile(current, "Thumbs.db");

            FolderAnalyzer analyzer = CreateAnalyzer();
            FolderCleaner cleaner = new FolderCleaner();

            CleanupPlan firstPlan = analyzer.Analyze(temp.Path);
            FolderCleanerCycleResult firstResult = cleaner.ExecuteCycle(firstPlan.DeletableFolders);

            Assert.Single(firstResult.DeletedFolders);
            Assert.Single(firstResult.DeletedFiles);
            Assert.True(Directory.Exists(System.IO.Path.Combine(temp.Path, "L0")));
        }

        [Fact]
        public void ExecuteCycle_Should_Not_Delete_Folder_If_UnexpectedFileAppears_After_Analysis()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "RaceCondition");
            TestFileSystemBuilder.CreateFile(folder, "Thumbs.db");

            FolderAnalyzer analyzer = CreateAnalyzer();
            CleanupPlan plan = analyzer.Analyze(temp.Path);

            TestFileSystemBuilder.CreateFile(folder, "important.txt", "live");

            FolderCleaner cleaner = new FolderCleaner();

            Assert.Throws<CleanupException>(() => cleaner.ExecuteCycle(plan.DeletableFolders));

            Assert.True(Directory.Exists(folder));
            Assert.True(File.Exists(System.IO.Path.Combine(folder, "important.txt")));
        }

        [Fact]
        public void ExecuteCycle_Should_Not_Delete_SecondFolder_When_FirstFails()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string badFolder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Bad");
            string goodFolder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Good");

            TestFileSystemBuilder.CreateFile(badFolder, "photo.jpg");
            TestFileSystemBuilder.CreateFile(goodFolder, "Thumbs.db");

            FolderEvaluationResult bad = new FolderEvaluationResult
            {
                FolderPath = badFolder,
                IsRoot = false,
                IsReparsePoint = false,
                CanDelete = true,
                Reason = FolderDeleteReason.Empty
            };

            FolderEvaluationResult good = new FolderEvaluationResult
            {
                FolderPath = goodFolder,
                IsRoot = false,
                IsReparsePoint = false,
                CanDelete = true,
                Reason = FolderDeleteReason.OnlyExcludedFiles,
                ExcludedFiles = { System.IO.Path.Combine(goodFolder, "Thumbs.db") }
            };

            FolderCleaner cleaner = new FolderCleaner();

            Assert.Throws<CleanupException>(() => cleaner.ExecuteCycle(new[] { bad, good }));

            Assert.True(Directory.Exists(badFolder));
            Assert.True(Directory.Exists(goodFolder));
        }

        [Fact]
        public void ExecuteCycle_Should_Allow_DuplicateMissingFolders_WithoutThrowing()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Gone");
            Directory.Delete(folder);

            FolderEvaluationResult candidate1 = new FolderEvaluationResult
            {
                FolderPath = folder,
                IsRoot = false,
                IsReparsePoint = false,
                CanDelete = true,
                Reason = FolderDeleteReason.Empty
            };

            FolderEvaluationResult candidate2 = new FolderEvaluationResult
            {
                FolderPath = folder,
                IsRoot = false,
                IsReparsePoint = false,
                CanDelete = true,
                Reason = FolderDeleteReason.Empty
            };

            FolderCleaner cleaner = new FolderCleaner();

            FolderCleanerCycleResult result = cleaner.ExecuteCycle(new[] { candidate1, candidate2 });

            Assert.Equal(2, result.MissingFolders.Count);
        }

        [Fact]
        public void ExecuteCycle_Should_Throw_When_InputCollectionIsNull()
        {
            FolderCleaner cleaner = new FolderCleaner();

            Assert.Throws<ArgumentNullException>(() => cleaner.ExecuteCycle(null!));
        }

        [Fact]
        public void ExecuteCycle_Should_Throw_When_FolderPathIsEmpty()
        {
            FolderEvaluationResult candidate = new FolderEvaluationResult
            {
                FolderPath = "",
                IsRoot = false,
                IsReparsePoint = false,
                CanDelete = true,
                Reason = FolderDeleteReason.Empty
            };

            FolderCleaner cleaner = new FolderCleaner();

            Assert.ThrowsAny<Exception>(() => cleaner.ExecuteCycle(new[] { candidate }));
        }

        [WindowsOnlyFact]
        public void ExecuteCycle_Should_Throw_When_ExcludedFileIsLockedByAnotherStream()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string folder = TestFileSystemBuilder.CreateDirectory(temp.Path, "Locked");
            string lockedFile = TestFileSystemBuilder.CreateFile(folder, "Thumbs.db", "x");

            FolderAnalyzer analyzer = CreateAnalyzer();
            CleanupPlan plan = analyzer.Analyze(temp.Path);
            FolderCleaner cleaner = new FolderCleaner();

            using FileStream stream = new FileStream(
                lockedFile,
                FileMode.Open,
                FileAccess.Read,
                FileShare.None);

            Assert.Throws<CleanupException>(() => cleaner.ExecuteCycle(plan.DeletableFolders));

            Assert.True(File.Exists(lockedFile));
            Assert.True(Directory.Exists(folder));
        }
    }
}