using FluentAssertions;
using FolderPruner.Core.Matching;
using Xunit;

namespace FolderPruner.Tests.Matching
{
    public sealed class WildcardMatcherTests
    {
        [Theory]
        [InlineData("file.tmp", "*.tmp")]
        [InlineData("FILE.TMP", "*.tmp")]
        [InlineData("~$document.docx", "~$*")]
        [InlineData("thumbs123.db", "thumbs*.db")]
        [InlineData("a.txt", "?.txt")]
        [InlineData("ab12", "ab??")]
        [InlineData("abc", "*")]
        [InlineData("abc", "a*")]
        [InlineData("abc", "*c")]
        [InlineData("abc", "a*c")]
        public void IsMatch_Should_ReturnTrue_When_ValueMatchesPattern(string value, string pattern)
        {
            WildcardMatcher.IsMatch(value, pattern).Should().BeTrue();
        }

        [Theory]
        [InlineData("file.txt", "*.tmp")]
        [InlineData("document.docx", "~$*")]
        [InlineData("thumb.db", "thumbs*.db")]
        [InlineData("ab.txt", "?.txt")]
        [InlineData("abc", "????")]
        [InlineData("abc", "a?d")]
        [InlineData("abc", "")]
        public void IsMatch_Should_ReturnFalse_When_ValueDoesNotMatchPattern(string value, string pattern)
        {
            WildcardMatcher.IsMatch(value, pattern).Should().BeFalse();
        }

        [Theory]
        [InlineData(null, "*.tmp")]
        [InlineData("", "*.tmp")]
        [InlineData(" ", "*.tmp")]
        [InlineData("file.tmp", null)]
        [InlineData("file.tmp", "")]
        [InlineData("file.tmp", " ")]
        public void IsMatch_Should_ReturnFalse_When_ValueOrPatternIsInvalid(string? value, string? pattern)
        {
            WildcardMatcher.IsMatch(value!, pattern!).Should().BeFalse();
        }

        [Fact]
        public void IsMatch_Should_Treat_RegexSpecialCharacters_As_Literals()
        {
            WildcardMatcher.IsMatch("file[1].txt", "file[1].txt").Should().BeTrue();
            WildcardMatcher.IsMatch("file(1).txt", "file(1).txt").Should().BeTrue();
            WildcardMatcher.IsMatch("file.1.txt", "file.1.txt").Should().BeTrue();
        }
    }
}