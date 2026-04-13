using System.IO;
using FluentAssertions;
using FolderPruner.ConsoleApp;
using Xunit;

namespace FolderPruner.Tests.Console
{
    public sealed class CommandLineParserTests
    {
        [Fact]
        public void Parse_Should_Read_Scan_Command()
        {
            CommandLineParser parser = new CommandLineParser();

            CommandLineOptions options = parser.Parse(new[]
            {
                "scan",
                "."
            });

            options.Command.Should().Be("scan");
            options.MaxCycles.Should().Be(1);
            options.ConfigPath.Should().EndWith("folderpruner.json");
        }

        [Fact]
        public void Parse_Should_Read_Clean_Command_With_Cycles_And_Config()
        {
            CommandLineParser parser = new CommandLineParser();

            CommandLineOptions options = parser.Parse(new[]
            {
                "clean",
                ".",
                "--cycles",
                "3",
                "--config",
                "custom.json"
            });

            options.Command.Should().Be("clean");
            options.MaxCycles.Should().Be(3);
            options.ConfigPath.Should().Be(Path.GetFullPath("custom.json"));
        }

        [Fact]
        public void Parse_Should_Be_CaseInsensitive_On_Switches_And_Command()
        {
            CommandLineParser parser = new CommandLineParser();

            CommandLineOptions options = parser.Parse(new[]
            {
                "CLEAN",
                ".",
                "--CYCLES",
                "2",
                "--CONFIG",
                "abc.json"
            });

            options.Command.Should().Be("clean");
            options.MaxCycles.Should().Be(2);
            options.ConfigPath.Should().Be(Path.GetFullPath("abc.json"));
        }

        [Fact]
        public void Parse_Should_Throw_When_CommandIsMissing()
        {
            CommandLineParser parser = new CommandLineParser();

            FluentActions.Invoking(() => parser.Parse(System.Array.Empty<string>()))
                .Should()
                .Throw<System.ArgumentException>();
        }

        [Fact]
        public void Parse_Should_Throw_When_CommandIsInvalid()
        {
            CommandLineParser parser = new CommandLineParser();

            FluentActions.Invoking(() => parser.Parse(new[] { "delete", "." }))
                .Should()
                .Throw<System.ArgumentException>();
        }

        [Fact]
        public void Parse_Should_Throw_When_RootPathIsMissing()
        {
            CommandLineParser parser = new CommandLineParser();

            FluentActions.Invoking(() => parser.Parse(new[] { "scan" }))
                .Should()
                .Throw<System.ArgumentException>();
        }

        [Fact]
        public void Parse_Should_Throw_When_CyclesValueIsMissing()
        {
            CommandLineParser parser = new CommandLineParser();

            FluentActions.Invoking(() => parser.Parse(new[] { "clean", ".", "--cycles" }))
                .Should()
                .Throw<System.ArgumentException>();
        }

        [Fact]
        public void Parse_Should_Throw_When_CyclesValueIsInvalid()
        {
            CommandLineParser parser = new CommandLineParser();

            FluentActions.Invoking(() => parser.Parse(new[] { "clean", ".", "--cycles", "0" }))
                .Should()
                .Throw<System.ArgumentException>();

            FluentActions.Invoking(() => parser.Parse(new[] { "clean", ".", "--cycles", "-1" }))
                .Should()
                .Throw<System.ArgumentException>();

            FluentActions.Invoking(() => parser.Parse(new[] { "clean", ".", "--cycles", "abc" }))
                .Should()
                .Throw<System.ArgumentException>();
        }

        [Fact]
        public void Parse_Should_Throw_When_ConfigValueIsMissing()
        {
            CommandLineParser parser = new CommandLineParser();

            FluentActions.Invoking(() => parser.Parse(new[] { "scan", ".", "--config" }))
                .Should()
                .Throw<System.ArgumentException>();
        }

        [Fact]
        public void Parse_Should_Throw_When_UnknownArgumentIsPassed()
        {
            CommandLineParser parser = new CommandLineParser();

            FluentActions.Invoking(() => parser.Parse(new[] { "scan", ".", "--unknown" }))
                .Should()
                .Throw<System.ArgumentException>();
        }
    }
}