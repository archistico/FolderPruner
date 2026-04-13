using System.Collections.Generic;

namespace FolderPruner.Core.Models
{
    /// <summary>
    /// Rappresenta il riepilogo di un singolo ciclo di analisi o pulizia.
    /// </summary>
    public sealed class CleanupCycleSummary
    {
        /// <summary>
        /// Ottiene o imposta il numero progressivo del ciclo, a partire da 1.
        /// </summary>
        public int CycleNumber { get; set; }

        /// <summary>
        /// Ottiene o imposta il piano di analisi prodotto all'inizio del ciclo.
        /// </summary>
        public CleanupPlan AnalysisPlan { get; set; } = new CleanupPlan();

        /// <summary>
        /// Ottiene o imposta l'elenco delle cartelle candidate alla cancellazione nel ciclo corrente.
        /// </summary>
        public IReadOnlyList<FolderEvaluationResult> CandidateFolders { get; set; } = new List<FolderEvaluationResult>();

        /// <summary>
        /// Ottiene o imposta il risultato della pulizia effettiva del ciclo.
        /// In modalità simulazione questo valore rimane nullo.
        /// </summary>
        public FolderCleanerCycleResult? CleanerResult { get; set; }

        /// <summary>
        /// Ottiene o imposta un valore che indica se il ciclo è una simulazione.
        /// </summary>
        public bool IsSimulation { get; set; }

        /// <summary>
        /// Ottiene o imposta un valore che indica se il ciclo non ha prodotto
        /// alcuna ulteriore cartella candidata alla cancellazione.
        /// </summary>
        public bool IsTerminalCycle { get; set; }

        /// <summary>
        /// Ottiene il numero di cartelle candidate alla cancellazione nel ciclo.
        /// </summary>
        public int CandidateFolderCount => CandidateFolders.Count;

        /// <summary>
        /// Ottiene il numero di file cancellati nel ciclo.
        /// In simulazione restituisce 0.
        /// </summary>
        public int DeletedFileCount => CleanerResult?.DeletedFiles.Count ?? 0;

        /// <summary>
        /// Ottiene il numero di cartelle cancellate nel ciclo.
        /// In simulazione restituisce 0.
        /// </summary>
        public int DeletedFolderCount => CleanerResult?.DeletedFolders.Count ?? 0;
    }
}