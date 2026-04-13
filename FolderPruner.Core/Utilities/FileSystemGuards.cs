using System;
using System.IO;

namespace FolderPruner.Core.Utilities
{
    /// <summary>
    /// Contiene metodi di supporto per verifiche di sicurezza e controlli sul filesystem.
    /// </summary>
    public static class FileSystemGuards
    {
        /// <summary>
        /// Verifica che il percorso della directory radice sia valido ed esistente.
        /// </summary>
        /// <param name="rootPath">Percorso della directory radice.</param>
        /// <exception cref="ArgumentException">
        /// Viene sollevata se il percorso è nullo, vuoto o contiene solo spazi.
        /// </exception>
        /// <exception cref="DirectoryNotFoundException">
        /// Viene sollevata se la directory non esiste.
        /// </exception>
        public static void EnsureValidRootDirectory(string rootPath)
        {
            if (string.IsNullOrWhiteSpace(rootPath))
            {
                throw new ArgumentException("Il percorso della directory radice non è valido.", nameof(rootPath));
            }

            string normalizedPath = Path.GetFullPath(rootPath);

            if (!Directory.Exists(normalizedPath))
            {
                throw new DirectoryNotFoundException(
                    $"La directory radice non esiste: {normalizedPath}");
            }
        }

        /// <summary>
        /// Determina se la directory specificata è un reparse point.
        /// Questo include ad esempio junction, symlink e altri collegamenti speciali.
        /// </summary>
        /// <param name="directoryPath">Percorso della directory da verificare.</param>
        /// <returns>
        /// <c>true</c> se la directory è un reparse point; in caso contrario <c>false</c>.
        /// </returns>
        public static bool IsReparsePoint(string directoryPath)
        {
            if (string.IsNullOrWhiteSpace(directoryPath))
            {
                return false;
            }

            DirectoryInfo directoryInfo = new DirectoryInfo(directoryPath);

            return directoryInfo.Exists &&
                   directoryInfo.Attributes.HasFlag(FileAttributes.ReparsePoint);
        }

        /// <summary>
        /// Rimuove dalla directory gli attributi che possono impedire una cancellazione ordinaria,
        /// come ReadOnly, Hidden e System.
        /// </summary>
        /// <param name="directoryPath">Percorso completo della directory.</param>
        public static void NormalizeDirectoryAttributesForDeletion(string directoryPath)
        {
            if (string.IsNullOrWhiteSpace(directoryPath))
            {
                throw new ArgumentException("Il percorso della directory non è valido.", nameof(directoryPath));
            }

            DirectoryInfo directoryInfo = new DirectoryInfo(directoryPath);

            if (!directoryInfo.Exists)
            {
                return;
            }

            FileAttributes attributes = directoryInfo.Attributes;

            attributes &= ~FileAttributes.ReadOnly;
            attributes &= ~FileAttributes.Hidden;
            attributes &= ~FileAttributes.System;

            directoryInfo.Attributes = attributes;
        }

        /// <summary>
        /// Calcola la profondità relativa di una cartella rispetto alla root.
        /// </summary>
        /// <param name="rootPath">Percorso completo della root.</param>
        /// <param name="currentPath">Percorso completo della cartella corrente.</param>
        /// <returns>
        /// 0 per la root, 1 per i figli diretti, 2 per i nipoti e così via.
        /// </returns>
        public static int GetDepth(string rootPath, string currentPath)
        {
            string normalizedRoot = NormalizeDirectoryPath(rootPath);
            string normalizedCurrent = NormalizeDirectoryPath(currentPath);

            if (string.Equals(normalizedRoot, normalizedCurrent, StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            string rootWithSeparator = normalizedRoot + Path.DirectorySeparatorChar;

            if (!normalizedCurrent.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Il percorso '{currentPath}' non appartiene alla radice '{rootPath}'.");
            }

            string relative = normalizedCurrent.Substring(rootWithSeparator.Length);

            if (string.IsNullOrWhiteSpace(relative))
            {
                return 0;
            }

            return relative.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries).Length;
        }

        /// <summary>
        /// Restituisce il percorso directory normalizzato senza separatore finale.
        /// </summary>
        /// <param name="path">Percorso da normalizzare.</param>
        /// <returns>Percorso normalizzato.</returns>
        private static string NormalizeDirectoryPath(string path)
        {
            string fullPath = Path.GetFullPath(path)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            return fullPath;
        }
    }
}