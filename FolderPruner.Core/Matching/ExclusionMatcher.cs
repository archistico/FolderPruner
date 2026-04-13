using System;
using System.Collections.Generic;
using System.IO;
using FolderPruner.Core.Configuration;

namespace FolderPruner.Core.Matching
{
    /// <summary>
    /// Implementa la logica di verifica dei file esclusi combinando
    /// nomi file esatti e pattern wildcard definiti nella configurazione.
    /// </summary>
    public sealed class ExclusionMatcher : IExclusionMatcher
    {
        private readonly HashSet<string> _exactFileNames;
        private readonly List<string> _filePatterns;

        /// <summary>
        /// Inizializza una nuova istanza della classe <see cref="ExclusionMatcher"/>.
        /// </summary>
        /// <param name="configuration">Configurazione contenente nomi esatti e pattern da escludere.</param>
        /// <exception cref="ArgumentNullException">
        /// Viene sollevata se la configurazione è nulla.
        /// </exception>
        public ExclusionMatcher(CleanupConfiguration configuration)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            _exactFileNames = new HashSet<string>(
                configuration.ExactFileNames ?? new List<string>(),
                StringComparer.OrdinalIgnoreCase);

            _filePatterns = configuration.FilePatterns ?? new List<string>();
        }

        /// <summary>
        /// Determina se il file specificato è escluso in base alla configurazione.
        /// Il confronto viene eseguito sul solo nome file e non sul percorso completo.
        /// </summary>
        /// <param name="fileName">Nome file o percorso file da verificare.</param>
        /// <returns>
        /// <c>true</c> se il file corrisponde a un nome esatto o a un pattern configurato;
        /// in caso contrario <c>false</c>.
        /// </returns>
        public bool IsExcluded(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return false;
            }

            string normalizedFileName = Path.GetFileName(fileName.Trim());

            if (string.IsNullOrWhiteSpace(normalizedFileName))
            {
                return false;
            }

            if (_exactFileNames.Contains(normalizedFileName))
            {
                return true;
            }

            for (int i = 0; i < _filePatterns.Count; i++)
            {
                if (WildcardMatcher.IsMatch(normalizedFileName, _filePatterns[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }
}