using System.IO;
using FluentAssertions;
using FolderPruner.Core.Utilities;
using FolderPruner.Tests.TestHelpers;
using Xunit;

namespace FolderPruner.Tests.Utilities
{
    public sealed class FileSystemGuardsTests
    {
        [Fact]
        public void EnsureValidRootDirectory_Should_Throw_When_PathIsEmpty()
        {
            FluentActions.Invoking(() => FileSystemGuards.EnsureValidRootDirectory(""))
                .Should()
                .Throw<System.ArgumentException>();
        }

        [Fact]
        public void EnsureValidRootDirectory_Should_Throw_When_DirectoryDoesNotExist()
        {
            FluentActions.Invoking(() => FileSystemGuards.EnsureValidRootDirectory(@"C:\__not_existing__"))
                .Should()
                .Throw<DirectoryNotFoundException>();
        }

        [Fact]
        public void EnsureValidRootDirectory_Should_NotThrow_When_DirectoryExists()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            FluentActions.Invoking(() => FileSystemGuards.EnsureValidRootDirectory(temp.Path))
                .Should()
                .NotThrow();
        }

        [Fact]
        public void GetDepth_Should_ReturnZero_For_Root()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            int depth = FileSystemGuards.GetDepth(temp.Path, temp.Path);

            depth.Should().Be(0);
        }

        [Fact]
        public void GetDepth_Should_ReturnCorrectDepth_For_ChildPath()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string child = System.IO.Path.Combine(temp.Path, "A", "B", "C");
            Directory.CreateDirectory(child);

            int depth = FileSystemGuards.GetDepth(temp.Path, child);

            depth.Should().Be(3);
        }

        [Fact]
        public void GetDepth_Should_Throw_When_PathIsOutsideRoot()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();
            using TemporaryDirectory other = new TemporaryDirectory();

            FluentActions.Invoking(() => FileSystemGuards.GetDepth(temp.Path, other.Path))
                .Should()
                .Throw<System.InvalidOperationException>();
        }
    }
}