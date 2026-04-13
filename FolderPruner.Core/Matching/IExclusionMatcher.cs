namespace FolderPruner.Core.Matching
{
    /// <summary>
    /// Definisce il contratto per verificare se un nome file
    /// deve essere considerato escluso secondo la configurazione corrente.
    /// </summary>
    public interface IExclusionMatcher
    {
        /// <summary>
        /// Determina se il nome file specificato rientra nelle regole di esclusione.
        /// </summary>
        /// <param name="fileName">Nome del file da verificare, senza necessità del percorso completo.</param>
        /// <returns>
        /// <c>true</c> se il file è escluso; in caso contrario <c>false</c>.
        /// </returns>
        bool IsExcluded(string fileName);
    }
}