using System.Collections.Generic;

namespace FolderPruner.Core.Models
{
    /// <summary>
    /// Contiene il risultato di un singolo ciclo di pulizia.
    /// </summary>
    public sealed class FolderCleanerCycleResult
    {
        /// <summary>
        /// Ottiene l'elenco dei file cancellati durante il ciclo.
        /// </summary>
        public List<string> DeletedFiles { get; } = new List<string>();

        /// <summary>
        /// Ottiene l'elenco delle cartelle cancellate durante il ciclo.
        /// </summary>
        public List<string> DeletedFolders { get; } = new List<string>();

        /// <summary>
        /// Ottiene l'elenco delle cartelle che non esistevano più al momento della pulizia.
        /// </summary>
        public List<string> MissingFolders { get; } = new List<string>();

        /// <summary>
        /// Ottiene un valore che indica se il ciclo ha prodotto almeno una cancellazione.
        /// </summary>
        public bool HasDeletedAnything => DeletedFiles.Count > 0 || DeletedFolders.Count > 0;
    }
}