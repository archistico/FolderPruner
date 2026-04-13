using System.IO;
using FluentAssertions;
using FolderPruner.Core.Configuration;
using FolderPruner.Core.Exceptions;
using FolderPruner.Tests.TestHelpers;
using Xunit;

namespace FolderPruner.Tests.Configuration
{
    public sealed class ConfigurationLoaderTests
    {
        [Fact]
        public void Load_Should_Read_ValidConfiguration()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string configPath = System.IO.Path.Combine(temp.Path, "folderpruner.json");
            File.WriteAllText(configPath,
@"{
  ""ExactFileNames"": [""Thumbs.db"", ""desktop.ini""],
  ""FilePatterns"": [""*.tmp"", ""~$*""]
}");

            ConfigurationLoader loader = new ConfigurationLoader();
            CleanupConfiguration configuration = loader.Load(configPath);

            configuration.ExactFileNames.Should().Contain("Thumbs.db");
            configuration.ExactFileNames.Should().Contain("desktop.ini");
            configuration.FilePatterns.Should().Contain("*.tmp");
            configuration.FilePatterns.Should().Contain("~$*");
        }

        [Fact]
        public void Load_Should_Be_CaseInsensitive_On_JsonPropertyNames()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string configPath = System.IO.Path.Combine(temp.Path, "folderpruner.json");
            File.WriteAllText(configPath,
@"{
  ""exactfilenames"": [""Thumbs.db""],
  ""filepatterns"": [""*.tmp""]
}");

            ConfigurationLoader loader = new ConfigurationLoader();
            CleanupConfiguration configuration = loader.Load(configPath);

            configuration.ExactFileNames.Should().ContainSingle().Which.Should().Be("Thumbs.db");
            configuration.FilePatterns.Should().ContainSingle().Which.Should().Be("*.tmp");
        }

        [Fact]
        public void Load_Should_Normalize_Values_And_Remove_Duplicates()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string configPath = System.IO.Path.Combine(temp.Path, "folderpruner.json");
            File.WriteAllText(configPath,
@"{
  ""ExactFileNames"": [""Thumbs.db"", "" thumbs.db "", """", ""   "", null],
  ""FilePatterns"": [""*.tmp"", ""*.TMP"", ""  *.tmp  "", null]
}");

            ConfigurationLoader loader = new ConfigurationLoader();
            CleanupConfiguration configuration = loader.Load(configPath);

            configuration.ExactFileNames.Should().HaveCount(1);
            configuration.ExactFileNames[0].Should().Be("Thumbs.db");

            configuration.FilePatterns.Should().HaveCount(1);
            configuration.FilePatterns[0].Should().Be("*.tmp");
        }

        [Fact]
        public void Load_Should_Allow_Only_ExactNames()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string configPath = System.IO.Path.Combine(temp.Path, "folderpruner.json");
            File.WriteAllText(configPath,
@"{
  ""ExactFileNames"": [""Thumbs.db""]
}");

            ConfigurationLoader loader = new ConfigurationLoader();
            CleanupConfiguration configuration = loader.Load(configPath);

            configuration.ExactFileNames.Should().ContainSingle();
            configuration.FilePatterns.Should().BeEmpty();
        }

        [Fact]
        public void Load_Should_Allow_Only_Patterns()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string configPath = System.IO.Path.Combine(temp.Path, "folderpruner.json");
            File.WriteAllText(configPath,
@"{
  ""FilePatterns"": [""*.tmp""]
}");

            ConfigurationLoader loader = new ConfigurationLoader();
            CleanupConfiguration configuration = loader.Load(configPath);

            configuration.ExactFileNames.Should().BeEmpty();
            configuration.FilePatterns.Should().ContainSingle();
        }

        [Fact]
        public void Load_Should_Throw_When_PathIsInvalid()
        {
            ConfigurationLoader loader = new ConfigurationLoader();

            FluentActions.Invoking(() => loader.Load(""))
                .Should()
                .Throw<System.ArgumentException>();
        }

        [Fact]
        public void Load_Should_Throw_When_FileDoesNotExist()
        {
            ConfigurationLoader loader = new ConfigurationLoader();

            FluentActions.Invoking(() => loader.Load(@"C:\__not_existing__\folderpruner.json"))
                .Should()
                .Throw<ConfigurationException>();
        }

        [Fact]
        public void Load_Should_Throw_When_JsonIsInvalid()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string configPath = System.IO.Path.Combine(temp.Path, "folderpruner.json");
            File.WriteAllText(configPath, "{ invalid json }");

            ConfigurationLoader loader = new ConfigurationLoader();

            FluentActions.Invoking(() => loader.Load(configPath))
                .Should()
                .Throw<ConfigurationException>();
        }

        [Fact]
        public void Load_Should_Throw_When_ConfigurationContainsNoUsableRules()
        {
            using TemporaryDirectory temp = new TemporaryDirectory();

            string configPath = System.IO.Path.Combine(temp.Path, "folderpruner.json");
            File.WriteAllText(configPath,
@"{
  ""ExactFileNames"": [],
  ""FilePatterns"": []
}");

            ConfigurationLoader loader = new ConfigurationLoader();

            FluentActions.Invoking(() => loader.Load(configPath))
                .Should()
                .Throw<ConfigurationException>();
        }
    }
}