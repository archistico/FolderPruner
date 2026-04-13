using System.Collections.Generic;
using System.Linq;

namespace FolderPruner.Core.Models
{
    /// <summary>
    /// Rappresenta il riepilogo completo di un'esecuzione multi-ciclo,
    /// sia in modalità simulazione sia in modalità pulizia reale.
    /// </summary>
    public sealed class CleanupExecutionSummary
    {
        /// <summary>
        /// Ottiene o imposta la directory radice dell'esecuzione.
        /// </summary>
        public string RootPath { get; set; } = string.Empty;

        /// <summary>
        /// Ottiene o imposta il numero massimo di cicli richiesto.
        /// </summary>
        public int MaxCyclesRequested { get; set; }

        /// <summary>
        /// Ottiene o imposta un valore che indica se l'esecuzione è una simulazione.
        /// </summary>
        public bool IsSimulation { get; set; }

        /// <summary>
        /// Ottiene o imposta l'elenco dei riepiloghi dei singoli cicli.
        /// </summary>
        public List<CleanupCycleSummary> Cycles { get; set; } = new List<CleanupCycleSummary>();

        /// <summary>
        /// Ottiene il numero di cicli effettivamente eseguiti.
        /// </summary>
        public int ExecutedCycles => Cycles.Count;

        /// <summary>
        /// Ottiene il numero totale di cartelle candidate alla cancellazione
        /// su tutti i cicli eseguiti.
        /// </summary>
        public int TotalCandidateFolders => Cycles.Sum(x => x.CandidateFolderCount);

        /// <summary>
        /// Ottiene il numero totale di file cancellati durante l'esecuzione.
        /// In simulazione restituisce 0.
        /// </summary>
        public int TotalDeletedFiles => Cycles.Sum(x => x.DeletedFileCount);

        /// <summary>
        /// Ottiene il numero totale di cartelle cancellate durante l'esecuzione.
        /// In simulazione restituisce 0.
        /// </summary>
        public int TotalDeletedFolders => Cycles.Sum(x => x.DeletedFolderCount);

        /// <summary>
        /// Ottiene l'ultimo piano di analisi disponibile.
        /// Se non ci sono cicli restituisce un piano vuoto.
        /// </summary>
        public CleanupPlan FinalPlan => Cycles.LastOrDefault()?.AnalysisPlan ?? new CleanupPlan();

        /// <summary>
        /// Ottiene un valore che indica se l'esecuzione si è fermata
        /// perché non c'erano più cartelle candidate alla cancellazione.
        /// </summary>
        public bool StoppedBecauseNothingMoreToDo =>
            Cycles.Count > 0 && Cycles.Last().IsTerminalCycle;
    }
}