using System;
using System.IO;

namespace FolderPruner.Tests.TestHelpers
{
    /// <summary>
    /// Crea una directory temporanea isolata e la rimuove automaticamente a fine test.
    /// </summary>
    public sealed class TemporaryDirectory : IDisposable
    {
        /// <summary>
        /// Ottiene il percorso completo della directory temporanea.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Inizializza una nuova directory temporanea.
        /// </summary>
        public TemporaryDirectory()
        {
            string basePath = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "FolderPruner.Tests",
                Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(basePath);
            Path = basePath;
        }

        /// <summary>
        /// Rimuove la directory temporanea e tutto il suo contenuto.
        /// </summary>
        public void Dispose()
        {
            try
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, recursive: true);
                }
            }
            catch
            {
                // Nei test di cleanup non vogliamo mascherare il test principale
                // con eccezioni di smaltimento.
            }
        }
    }
}