using System;
using System.Collections.Generic;
using System.Linq;
using FolderPruner.Core.Models;

namespace FolderPruner.Core.Services
{
    /// <summary>
    /// Costruisce l'elenco delle cartelle da processare in un singolo ciclo di pulizia,
    /// partendo dal risultato dell'analisi corrente.
    /// </summary>
    public sealed class FolderCleanupPlanner
    {
        /// <summary>
        /// Restituisce l'elenco ordinato delle cartelle candidabili alla cancellazione
        /// per il ciclo corrente.
        /// </summary>
        /// <param name="plan">Piano di analisi del ciclo corrente.</param>
        /// <returns>
        /// Elenco ordinato delle cartelle da pulire, dalla più profonda alla meno profonda.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Viene sollevata se il piano è nullo.
        /// </exception>
        public IReadOnlyList<FolderEvaluationResult> BuildDeletionList(CleanupPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            return plan.DeletableFolders
                .OrderByDescending(x => x.Depth)
                .ThenBy(x => x.FolderPath, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}