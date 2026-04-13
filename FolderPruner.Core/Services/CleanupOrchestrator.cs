using System;
using System.IO;
using FolderPruner.Core.Models;
using FolderPruner.Core.Utilities;

namespace FolderPruner.Core.Services
{
    /// <summary>
    /// Coordina l'esecuzione dell'analisi e della pulizia.
    /// In modalità simulazione mostra solo il ciclo corrente osservabile.
    /// In modalità pulizia reale può eseguire più cicli sul filesystem.
    /// </summary>
    public sealed class CleanupOrchestrator
    {
        private readonly FolderAnalyzer _folderAnalyzer;
        private readonly FolderCleanupPlanner _folderCleanupPlanner;
        private readonly FolderCleaner _folderCleaner;

        /// <summary>
        /// Inizializza una nuova istanza della classe <see cref="CleanupOrchestrator"/>.
        /// </summary>
        /// <param name="folderAnalyzer">Servizio che analizza lo stato delle cartelle.</param>
        /// <param name="folderCleanupPlanner">Servizio che estrae le cartelle candidabili nel ciclo corrente.</param>
        /// <param name="folderCleaner">Servizio che esegue la pulizia effettiva del ciclo corrente.</param>
        /// <exception cref="ArgumentNullException">
        /// Viene sollevata se uno dei servizi richiesti è nullo.
        /// </exception>
        public CleanupOrchestrator(
            FolderAnalyzer folderAnalyzer,
            FolderCleanupPlanner folderCleanupPlanner,
            FolderCleaner folderCleaner)
        {
            _folderAnalyzer = folderAnalyzer ?? throw new ArgumentNullException(nameof(folderAnalyzer));
            _folderCleanupPlanner = folderCleanupPlanner ?? throw new ArgumentNullException(nameof(folderCleanupPlanner));
            _folderCleaner = folderCleaner ?? throw new ArgumentNullException(nameof(folderCleaner));
        }

        /// <summary>
        /// Simula l'esecuzione corrente senza modificare il filesystem.
        /// La simulazione mostra solo il primo ciclo osservabile.
        /// </summary>
        /// <param name="rootPath">Directory radice da analizzare.</param>
        /// <returns>Riepilogo completo della simulazione del ciclo corrente.</returns>
        public CleanupExecutionSummary Simulate(string rootPath)
        {
            FileSystemGuards.EnsureValidRootDirectory(rootPath);

            string normalizedRootPath = Path.GetFullPath(rootPath);

            CleanupPlan plan = _folderAnalyzer.Analyze(normalizedRootPath);
            var candidates = _folderCleanupPlanner.BuildDeletionList(plan);

            CleanupCycleSummary cycleSummary = new CleanupCycleSummary
            {
                CycleNumber = 1,
                AnalysisPlan = plan,
                CandidateFolders = candidates,
                IsSimulation = true,
                IsTerminalCycle = candidates.Count == 0
            };

            CleanupExecutionSummary summary = new CleanupExecutionSummary
            {
                RootPath = normalizedRootPath,
                MaxCyclesRequested = 1,
                IsSimulation = true
            };

            summary.Cycles.Add(cycleSummary);

            return summary;
        }

        /// <summary>
        /// Esegue la pulizia reale multi-ciclo sul filesystem.
        /// </summary>
        /// <param name="rootPath">Directory radice da analizzare e pulire.</param>
        /// <param name="maxCycles">Numero massimo di cicli da eseguire.</param>
        /// <returns>Riepilogo completo dell'esecuzione.</returns>
        public CleanupExecutionSummary Clean(string rootPath, int maxCycles)
        {
            FileSystemGuards.EnsureValidRootDirectory(rootPath);

            if (maxCycles <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCycles), "Il numero di cicli deve essere maggiore di zero.");
            }

            string normalizedRootPath = Path.GetFullPath(rootPath);

            CleanupExecutionSummary summary = new CleanupExecutionSummary
            {
                RootPath = normalizedRootPath,
                MaxCyclesRequested = maxCycles,
                IsSimulation = false
            };

            for (int cycleNumber = 1; cycleNumber <= maxCycles; cycleNumber++)
            {
                CleanupPlan plan = _folderAnalyzer.Analyze(normalizedRootPath);
                var candidates = _folderCleanupPlanner.BuildDeletionList(plan);

                CleanupCycleSummary cycleSummary = new CleanupCycleSummary
                {
                    CycleNumber = cycleNumber,
                    AnalysisPlan = plan,
                    CandidateFolders = candidates,
                    IsSimulation = false,
                    IsTerminalCycle = candidates.Count == 0
                };

                summary.Cycles.Add(cycleSummary);

                if (candidates.Count == 0)
                {
                    break;
                }

                FolderCleanerCycleResult cleanerResult = _folderCleaner.ExecuteCycle(candidates);
                cycleSummary.CleanerResult = cleanerResult;

                if (!cleanerResult.HasDeletedAnything)
                {
                    break;
                }
            }

            return summary;
        }
    }
}