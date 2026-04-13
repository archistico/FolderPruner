using System;
using System.Text.RegularExpressions;

namespace FolderPruner.Core.Matching
{
    /// <summary>
    /// Fornisce metodi di supporto per confrontare stringhe tramite wildcard semplici.
    /// Supporta i caratteri:
    /// * = zero o più caratteri
    /// ? = un solo carattere
    /// Il confronto è case-insensitive.
    /// </summary>
    public static class WildcardMatcher
    {
        /// <summary>
        /// Verifica se un valore corrisponde a un pattern wildcard.
        /// </summary>
        /// <param name="value">Valore da confrontare.</param>
        /// <param name="pattern">Pattern wildcard da applicare.</param>
        /// <returns>
        /// <c>true</c> se il valore corrisponde al pattern; in caso contrario <c>false</c>.
        /// </returns>
        public static bool IsMatch(string value, string pattern)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(pattern))
            {
                return false;
            }

            string regexPattern = ConvertWildcardToRegex(pattern);

            return Regex.IsMatch(
                value,
                regexPattern,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        /// <summary>
        /// Converte un pattern wildcard in una regular expression equivalente.
        /// </summary>
        /// <param name="pattern">Pattern wildcard da convertire.</param>
        /// <returns>Espressione regolare ancorata all'inizio e alla fine della stringa.</returns>
        private static string ConvertWildcardToRegex(string pattern)
        {
            string escaped = Regex.Escape(pattern);

            escaped = escaped
                .Replace(@"\*", ".*")
                .Replace(@"\?", ".");

            return "^" + escaped + "$";
        }
    }
}