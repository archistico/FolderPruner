using System.Collections.Generic;

namespace FolderPruner.Core.Configuration
{
    /// <summary>
    /// Rappresenta la configurazione letta dal file JSON.
    /// Contiene l'elenco dei nomi file esatti e dei pattern wildcard
    /// da considerare non importanti durante l'analisi e la pulizia.
    /// </summary>
    public sealed class CleanupConfiguration
    {
        /// <summary>
        /// Ottiene o imposta l'elenco dei nomi file esatti da escludere.
        /// Esempi: Thumbs.db, desktop.ini, .DS_Store.
        /// </summary>
        public List<string> ExactFileNames { get; set; } = new List<string>();

        /// <summary>
        /// Ottiene o imposta l'elenco dei pattern wildcard da escludere.
        /// Esempi: *.tmp, ~$*.
        /// </summary>
        public List<string> FilePatterns { get; set; } = new List<string>();
    }
}