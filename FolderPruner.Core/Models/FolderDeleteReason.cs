namespace FolderPruner.Core.Models
{
    /// <summary>
    /// Indica il motivo principale per cui una cartella può essere cancellata,
    /// mantenuta oppure saltata durante l'analisi.
    /// </summary>
    public enum FolderDeleteReason
    {
        /// <summary>
        /// Nessun motivo specifico.
        /// </summary>
        None = 0,

        /// <summary>
        /// La cartella è vuota e quindi può essere cancellata.
        /// </summary>
        Empty = 1,

        /// <summary>
        /// La cartella contiene solo file esclusi e nessuna sottocartella.
        /// </summary>
        OnlyExcludedFiles = 2,

        /// <summary>
        /// La cartella contiene almeno un file non escluso.
        /// </summary>
        ContainsImportantFiles = 3,

        /// <summary>
        /// La cartella contiene almeno una sottocartella reale o un elemento figlio
        /// che impedisce di considerarla vuota.
        /// </summary>
        ContainsChildDirectories = 4,

        /// <summary>
        /// La cartella è la radice di partenza e non deve mai essere cancellata.
        /// </summary>
        RootFolder = 5,

        /// <summary>
        /// La cartella è un reparse point, junction o symlink e viene saltata.
        /// </summary>
        SkippedReparsePoint = 6
    }
}