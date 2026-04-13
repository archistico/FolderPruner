namespace FolderPruner.ConsoleApp
{
    /// <summary>
    /// Rappresenta le opzioni lette dalla riga di comando.
    /// </summary>
    public sealed class CommandLineOptions
    {
        /// <summary>
        /// Ottiene o imposta il comando richiesto.
        /// Valori ammessi: scan, clean.
        /// </summary>
        public string Command { get; set; } = string.Empty;

        /// <summary>
        /// Ottiene o imposta il percorso della directory radice da analizzare.
        /// </summary>
        public string RootPath { get; set; } = string.Empty;

        /// <summary>
        /// Ottiene o imposta il percorso del file di configurazione JSON.
        /// </summary>
        public string ConfigPath { get; set; } = string.Empty;

        /// <summary>
        /// Ottiene o imposta il numero massimo di cicli da eseguire.
        /// Per scan il valore viene ignorato.
        /// </summary>
        public int MaxCycles { get; set; } = 1;
    }
}