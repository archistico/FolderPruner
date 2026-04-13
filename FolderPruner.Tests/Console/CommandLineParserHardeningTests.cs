using System.IO;
using FolderPruner.ConsoleApp;
using Xunit;

namespace FolderPruner.Tests.Console
{
    /// <summary>
    /// Test hardening sul parser CLI.
    /// </summary>
    public sealed class CommandLineParserHardeningTests
    {
        [Fact]
        public void Parse_Should_Normalize_RelativeRootPath_To_FullPath()
        {
            CommandLineParser parser = new CommandLineParser();

            CommandLineOptions options = parser.Parse(new[]
            {
                "scan",
                "."
            });

            Assert.Equal(Path.GetFullPath("."), options.RootPath);
        }

        [Fact]
        public void Parse_Should_Normalize_RelativeConfigPath_To_FullPath()
        {
            CommandLineParser parser = new CommandLineParser();

            CommandLineOptions options = parser.Parse(new[]
            {
                "clean",
                ".",
                "--config",
                "myconfig.json"
            });

            Assert.Equal(Path.GetFullPath("myconfig.json"), options.ConfigPath);
        }

        [Fact]
        public void Parse_Should_Accept_Arguments_In_Different_Order_After_CommandAndRoot()
        {
            CommandLineParser parser = new CommandLineParser();

            CommandLineOptions options = parser.Parse(new[]
            {
                "clean",
                ".",
                "--config",
                "a.json",
                "--cycles",
                "4"
            });

            Assert.Equal("clean", options.Command);
            Assert.Equal(4, options.MaxCycles);
            Assert.Equal(Path.GetFullPath("a.json"), options.ConfigPath);
        }

        [Fact]
        public void Parse_Should_Throw_When_SameUnknownSwitchAppearsAmongValidOnes()
        {
            CommandLineParser parser = new CommandLineParser();

            Assert.Throws<System.ArgumentException>(() => parser.Parse(new[]
            {
                "clean",
                ".",
                "--cycles",
                "3",
                "--unknown",
                "x"
            }));
        }

        [Fact]
        public void Parse_Should_Throw_When_RootPathIsWhitespace()
        {
            CommandLineParser parser = new CommandLineParser();

            Assert.Throws<System.ArgumentException>(() => parser.Parse(new[]
            {
                "scan",
                "   "
            }));
        }
    }
}