using System.Collections.Generic;
using System.Linq;

namespace FolderPruner.Core.Models
{
    /// <summary>
    /// Rappresenta il piano completo prodotto dall'analisi:
    /// include tutte le cartelle valutate e quelle effettivamente candidabili alla cancellazione.
    /// </summary>
    public sealed class CleanupPlan
    {
        /// <summary>
        /// Ottiene o imposta l'elenco completo dei risultati di analisi.
        /// Include root, cartelle mantenute, cartelle candidabili e cartelle saltate.
        /// </summary>
        public List<FolderEvaluationResult> AllResults { get; set; } = new List<FolderEvaluationResult>();

        /// <summary>
        /// Ottiene l'elenco delle cartelle candidabili alla cancellazione,
        /// ordinate per profondità decrescente e poi per percorso.
        /// </summary>
        public IReadOnlyList<FolderEvaluationResult> DeletableFolders =>
            AllResults
                .Where(x => x.CanDelete)
                .OrderByDescending(x => x.Depth)
                .ThenBy(x => x.FolderPath)
                .ToList();

        /// <summary>
        /// Ottiene l'elenco delle cartelle saltate perché reparse point.
        /// </summary>
        public IReadOnlyList<FolderEvaluationResult> SkippedReparsePoints =>
            AllResults
                .Where(x => x.Reason == FolderDeleteReason.SkippedReparsePoint)
                .OrderBy(x => x.FolderPath)
                .ToList();

        /// <summary>
        /// Ottiene l'elenco delle cartelle mantenute e non candidabili alla cancellazione.
        /// </summary>
        public IReadOnlyList<FolderEvaluationResult> KeptFolders =>
            AllResults
                .Where(x => !x.CanDelete && x.Reason != FolderDeleteReason.SkippedReparsePoint)
                .OrderBy(x => x.FolderPath)
                .ToList();

        /// <summary>
        /// Ottiene il numero totale di risultati presenti, inclusa eventualmente la root.
        /// </summary>
        public int TotalFoldersAnalyzed => AllResults.Count;

        /// <summary>
        /// Ottiene il numero totale di cartelle figlie analizzate, escludendo la root.
        /// </summary>
        public int TotalChildFoldersAnalyzed =>
            AllResults.Count(x => !x.IsRoot);

        /// <summary>
        /// Ottiene il numero totale di cartelle candidabili alla cancellazione.
        /// </summary>
        public int TotalDeletableFolders => DeletableFolders.Count;

        /// <summary>
        /// Ottiene il numero totale di cartelle saltate perché reparse point.
        /// </summary>
        public int TotalSkippedReparsePoints => SkippedReparsePoints.Count;

        /// <summary>
        /// Ottiene il numero totale di cartelle mantenute, escludendo la root.
        /// </summary>
        public int TotalKeptFoldersExcludingRoot =>
            KeptFolders.Count(x => !x.IsRoot);

        /// <summary>
        /// Ottiene il numero totale di cartelle mantenute, inclusa eventualmente la root.
        /// </summary>
        public int TotalKeptFolders => KeptFolders.Count;
    }
}