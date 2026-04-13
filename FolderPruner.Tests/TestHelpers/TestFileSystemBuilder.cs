using System.IO;

namespace FolderPruner.Tests.TestHelpers
{
    /// <summary>
    /// Helper per costruire rapidamente strutture di cartelle e file nei test.
    /// </summary>
    public static class TestFileSystemBuilder
    {
        /// <summary>
        /// Crea una sottocartella e restituisce il suo percorso completo.
        /// </summary>
        public static string CreateDirectory(string rootPath, params string[] parts)
        {
            string path = rootPath;

            for (int i = 0; i < parts.Length; i++)
            {
                path = System.IO.Path.Combine(path, parts[i]);
            }

            Directory.CreateDirectory(path);
            return path;
        }

        /// <summary>
        /// Crea un file di testo e restituisce il suo percorso completo.
        /// Crea anche la cartella padre se necessario.
        /// </summary>
        public static string CreateFile(string rootPath, string relativePath, string content = "")
        {
            string fullPath = System.IO.Path.Combine(rootPath, relativePath);
            string? directory = System.IO.Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(fullPath, content);
            return fullPath;
        }

        /// <summary>
        /// Crea un file e lo imposta come readonly.
        /// </summary>
        public static string CreateReadOnlyFile(string rootPath, string relativePath, string content = "")
        {
            string fullPath = CreateFile(rootPath, relativePath, content);
            File.SetAttributes(fullPath, FileAttributes.ReadOnly);
            return fullPath;
        }
    }
}