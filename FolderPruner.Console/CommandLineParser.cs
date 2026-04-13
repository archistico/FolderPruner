using System;
using System.IO;

namespace FolderPruner.ConsoleApp
{
    /// <summary>
    /// Esegue il parsing degli argomenti della riga di comando.
    /// </summary>
    public sealed class CommandLineParser
    {
        private const string DefaultConfigFileName = "folderpruner.json";

        /// <summary>
        /// Analizza gli argomenti passati da console e restituisce le opzioni interpretate.
        /// </summary>
        /// <param name="args">Argomenti della riga di comando.</param>
        /// <returns>Opzioni validate e normalizzate.</returns>
        /// <exception cref="ArgumentException">
        /// Viene sollevata se gli argomenti sono assenti o non validi.
        /// </exception>
        public CommandLineOptions Parse(string[] args)
        {
            if (args == null || args.Length < 2)
            {
                throw new ArgumentException(GetUsage());
            }

            string command = args[0].Trim().ToLowerInvariant();

            if (command != "scan" && command != "clean")
            {
                throw new ArgumentException(
                    $"Comando non valido: {args[0]}{Environment.NewLine}{GetUsage()}");
            }

            string rootPath = args[1].Trim();

            if (string.IsNullOrWhiteSpace(rootPath))
            {
                throw new ArgumentException(
                    $"Il percorso della cartella radice non è valido.{Environment.NewLine}{GetUsage()}");
            }

            CommandLineOptions options = new CommandLineOptions
            {
                Command = command,
                RootPath = Path.GetFullPath(rootPath),
                ConfigPath = GetDefaultConfigPath(),
                MaxCycles = 1
            };

            int index = 2;

            while (index < args.Length)
            {
                string current = args[index].Trim();

                if (string.Equals(current, "--config", StringComparison.OrdinalIgnoreCase))
                {
                    index++;

                    if (index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
                    {
                        throw new ArgumentException("Manca il valore di --config.");
                    }

                    options.ConfigPath = Path.GetFullPath(args[index].Trim());
                    index++;
                    continue;
                }

                if (string.Equals(current, "--cycles", StringComparison.OrdinalIgnoreCase))
                {
                    index++;

                    if (index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
                    {
                        throw new ArgumentException("Manca il valore di --cycles.");
                    }

                    if (!int.TryParse(args[index].Trim(), out int cycles) || cycles <= 0)
                    {
                        throw new ArgumentException("Il valore di --cycles deve essere un intero maggiore di zero.");
                    }

                    options.MaxCycles = cycles;
                    index++;
                    continue;
                }

                throw new ArgumentException(
                    $"Argomento non riconosciuto: {current}{Environment.NewLine}{GetUsage()}");
            }

            return options;
        }

        /// <summary>
        /// Restituisce il percorso predefinito del file di configurazione JSON.
        /// Il percorso viene risolto rispetto alla cartella dell'eseguibile.
        /// </summary>
        /// <returns>Percorso completo del file folderpruner.json.</returns>
        private static string GetDefaultConfigPath()
        {
            string baseDirectory = AppContext.BaseDirectory;
            return Path.Combine(baseDirectory, DefaultConfigFileName);
        }

        /// <summary>
        /// Restituisce il testo di aiuto da mostrare all'utente.
        /// </summary>
        /// <returns>Testo di utilizzo.</returns>
        public string GetUsage()
        {
            return
                "Uso:" + Environment.NewLine +
                "  FolderPruner.Console scan  \"C:\\CartellaRadice\" [--config \"C:\\folderpruner.json\"]" + Environment.NewLine +
                "  FolderPruner.Console clean \"C:\\CartellaRadice\" [--config \"C:\\folderpruner.json\"] [--cycles 3]" + Environment.NewLine +
                Environment.NewLine +
                "Note:" + Environment.NewLine +
                "  - Il file di configurazione JSON è obbligatorio." + Environment.NewLine +
                "  - Se --config non viene specificato, viene cercato 'folderpruner.json' nella cartella dell'eseguibile." + Environment.NewLine +
                "  - Il comando scan mostra solo la situazione attuale." + Environment.NewLine +
                "  - Il comando clean può eseguire più cicli tramite --cycles.";
        }
    }
}