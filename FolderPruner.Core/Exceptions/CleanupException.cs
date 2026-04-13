using System;

namespace FolderPruner.Core.Exceptions
{
    /// <summary>
    /// Rappresenta un errore avvenuto durante la pulizia effettiva del filesystem.
    /// </summary>
    public sealed class CleanupException : Exception
    {
        /// <summary>
        /// Inizializza una nuova istanza della classe <see cref="CleanupException"/>.
        /// </summary>
        /// <param name="message">Messaggio descrittivo dell'errore.</param>
        public CleanupException(string message)
            : base(message)
        {
        }

        /// <summary>
        /// Inizializza una nuova istanza della classe <see cref="CleanupException"/>.
        /// </summary>
        /// <param name="message">Messaggio descrittivo dell'errore.</param>
        /// <param name="innerException">Eccezione originale che ha causato l'errore.</param>
        public CleanupException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}