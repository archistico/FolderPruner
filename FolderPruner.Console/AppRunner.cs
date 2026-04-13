using System;
using FolderPruner.Core.Configuration;
using FolderPruner.Core.Matching;
using FolderPruner.Core.Models;
using FolderPruner.Core.Services;

namespace FolderPruner.ConsoleApp
{
    /// <summary>
    /// Coordina il flusso applicativo della console.
    /// </summary>
    public sealed class AppRunner
    {
        private readonly ConsoleWriter _consoleWriter;

        /// <summary>
        /// Inizializza una nuova istanza della classe <see cref="AppRunner"/>.
        /// </summary>
        /// <param name="consoleWriter">Componente per la scrittura su console.</param>
        public AppRunner(ConsoleWriter consoleWriter)
        {
            _consoleWriter = consoleWriter ?? throw new ArgumentNullException(nameof(consoleWriter));
        }

        /// <summary>
        /// Esegue il comando richiesto dall'utente.
        /// </summary>
        /// <param name="options">Opzioni della riga di comando.</param>
        /// <returns>Codice di uscita del processo.</returns>
        public int Run(CommandLineOptions options)
        {
            _consoleWriter.WriteHeader(options);

            ConfigurationLoader configurationLoader = new ConfigurationLoader();
            CleanupConfiguration configuration = configurationLoader.Load(options.ConfigPath);

            IExclusionMatcher exclusionMatcher = new ExclusionMatcher(configuration);
            FolderAnalyzer folderAnalyzer = new FolderAnalyzer(exclusionMatcher);
            FolderCleanupPlanner folderCleanupPlanner = new FolderCleanupPlanner();
            FolderCleaner folderCleaner = new FolderCleaner();
            CleanupOrchestrator cleanupOrchestrator = new CleanupOrchestrator(
                folderAnalyzer,
                folderCleanupPlanner,
                folderCleaner);

            if (string.Equals(options.Command, "scan", StringComparison.OrdinalIgnoreCase))
            {
                CleanupExecutionSummary summary = cleanupOrchestrator.Simulate(options.RootPath);
                _consoleWriter.WriteSimulationSummary(summary);
                return 0;
            }

            CleanupExecutionSummary preCheckSummary = cleanupOrchestrator.Simulate(options.RootPath);
            _consoleWriter.WriteSimulationSummary(preCheckSummary);

            if (preCheckSummary.TotalCandidateFolders == 0)
            {
                _consoleWriter.WriteInfo("Non ci sono cartelle da pulire nel ciclo corrente.");
                return 0;
            }

            _consoleWriter.WriteCleanMultiCycleNotice(options.MaxCycles);

            bool confirmed = _consoleWriter.AskForConfirmation();

            if (!confirmed)
            {
                _consoleWriter.WriteInfo("Operazione annullata dall'utente.");
                return 0;
            }

            CleanupExecutionSummary cleanSummary = cleanupOrchestrator.Clean(options.RootPath, options.MaxCycles);
            _consoleWriter.WriteCleanSummary(cleanSummary);

            return 0;
        }
    }
}