using System.Collections.Generic;

namespace FolderPruner.Core.Models
{
    /// <summary>
    /// Contiene il risultato completo dell'analisi di una singola cartella.
    /// </summary>
    public sealed class FolderEvaluationResult
    {
        /// <summary>
        /// Ottiene o imposta il percorso completo della cartella analizzata.
        /// </summary>
        public string FolderPath { get; set; } = string.Empty;

        /// <summary>
        /// Ottiene o imposta la profondità della cartella rispetto alla root.
        /// La root ha profondità 0, i figli diretti 1 e così via.
        /// </summary>
        public int Depth { get; set; }

        /// <summary>
        /// Ottiene o imposta un valore che indica se la cartella è la root di partenza.
        /// La root viene analizzata ma non può mai essere cancellata.
        /// </summary>
        public bool IsRoot { get; set; }

        /// <summary>
        /// Ottiene o imposta un valore che indica se la cartella corrente
        /// è essa stessa un reparse point.
        /// </summary>
        public bool IsReparsePoint { get; set; }

        /// <summary>
        /// Ottiene o imposta il numero totale di file presenti direttamente nella cartella.
        /// Non include file nelle sottocartelle.
        /// </summary>
        public int FileCount { get; set; }

        /// <summary>
        /// Ottiene o imposta il numero di sottocartelle fisiche trovate direttamente
        /// sotto la cartella corrente, incluse quelle saltate se impediscono di
        /// considerare la cartella vuota.
        /// </summary>
        public int ChildDirectoryCount { get; set; }

        /// <summary>
        /// Ottiene o imposta l'elenco completo dei file esclusi presenti direttamente nella cartella.
        /// </summary>
        public List<string> ExcludedFiles { get; set; } = new List<string>();

        /// <summary>
        /// Ottiene o imposta l'elenco completo dei file non esclusi presenti direttamente nella cartella.
        /// </summary>
        public List<string> ImportantFiles { get; set; } = new List<string>();

        /// <summary>
        /// Ottiene o imposta un valore che indica se la cartella può essere cancellata.
        /// </summary>
        public bool CanDelete { get; set; }

        /// <summary>
        /// Ottiene o imposta il motivo principale della classificazione assegnata alla cartella.
        /// </summary>
        public FolderDeleteReason Reason { get; set; }

        /// <summary>
        /// Ottiene o imposta una descrizione testuale utile per il log verbose.
        /// </summary>
        public string Description { get; set; } = string.Empty;
    }
}