using FluentAssertions;
using FolderPruner.Core.Configuration;
using FolderPruner.Core.Matching;
using Xunit;

namespace FolderPruner.Tests.Matching
{
    public sealed class ExclusionMatcherTests
    {
        [Fact]
        public void IsExcluded_Should_Match_ExactFileNames_CaseInsensitive()
        {
            CleanupConfiguration configuration = new CleanupConfiguration
            {
                ExactFileNames = { "Thumbs.db", "desktop.ini" }
            };

            ExclusionMatcher matcher = new ExclusionMatcher(configuration);

            matcher.IsExcluded("thumbs.db").Should().BeTrue();
            matcher.IsExcluded("THUMBS.DB").Should().BeTrue();
            matcher.IsExcluded("desktop.ini").Should().BeTrue();
        }

        [Fact]
        public void IsExcluded_Should_Match_Wildcards_CaseInsensitive()
        {
            CleanupConfiguration configuration = new CleanupConfiguration
            {
                FilePatterns = { "*.tmp", "~$*", "thumbs*.db" }
            };

            ExclusionMatcher matcher = new ExclusionMatcher(configuration);

            matcher.IsExcluded("A.TMP").Should().BeTrue();
            matcher.IsExcluded("~$report.docx").Should().BeTrue();
            matcher.IsExcluded("THUMBS001.DB").Should().BeTrue();
        }

        [Fact]
        public void IsExcluded_Should_Use_Only_FileName_When_PathIsProvided()
        {
            CleanupConfiguration configuration = new CleanupConfiguration
            {
                ExactFileNames = { "desktop.ini" },
                FilePatterns = { "*.tmp" }
            };

            ExclusionMatcher matcher = new ExclusionMatcher(configuration);

            matcher.IsExcluded(@"C:\Temp\desktop.ini").Should().BeTrue();
            matcher.IsExcluded(@"C:\Temp\cache.tmp").Should().BeTrue();
            matcher.IsExcluded(@"C:\Temp\important.docx").Should().BeFalse();
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData(null)]
        public void IsExcluded_Should_ReturnFalse_For_InvalidInput(string? input)
        {
            CleanupConfiguration configuration = new CleanupConfiguration
            {
                ExactFileNames = { "Thumbs.db" }
            };

            ExclusionMatcher matcher = new ExclusionMatcher(configuration);

            matcher.IsExcluded(input!).Should().BeFalse();
        }

        [Fact]
        public void IsExcluded_Should_ReturnFalse_For_ImportantFile()
        {
            CleanupConfiguration configuration = new CleanupConfiguration
            {
                ExactFileNames = { "Thumbs.db" },
                FilePatterns = { "*.tmp" }
            };

            ExclusionMatcher matcher = new ExclusionMatcher(configuration);

            matcher.IsExcluded("photo.jpg").Should().BeFalse();
            matcher.IsExcluded("report.docx").Should().BeFalse();
        }

        [Fact]
        public void Constructor_Should_Throw_When_ConfigurationIsNull()
        {
            FluentActions.Invoking(() => new ExclusionMatcher(null!))
                .Should()
                .Throw<System.ArgumentNullException>();
        }
    }
}