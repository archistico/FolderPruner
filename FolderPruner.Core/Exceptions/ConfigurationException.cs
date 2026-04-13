using System;

namespace FolderPruner.Core.Exceptions
{
    /// <summary>
    /// Rappresenta un errore relativo al caricamento o alla validazione
    /// della configurazione JSON dell'applicazione.
    /// </summary>
    public sealed class ConfigurationException : Exception
    {
        /// <summary>
        /// Inizializza una nuova istanza della classe <see cref="ConfigurationException"/>.
        /// </summary>
        /// <param name="message">Messaggio descrittivo dell'errore.</param>
        public ConfigurationException(string message)
            : base(message)
        {
        }

        /// <summary>
        /// Inizializza una nuova istanza della classe <see cref="ConfigurationException"/>.
        /// </summary>
        /// <param name="message">Messaggio descrittivo dell'errore.</param>
        /// <param name="innerException">Eccezione originale che ha causato l'errore.</param>
        public ConfigurationException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}