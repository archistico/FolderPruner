using System;

namespace FolderPruner.ConsoleApp
{
    /// <summary>
    /// Punto di ingresso dell'applicazione console.
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Avvia l'applicazione.
        /// </summary>
        /// <param name="args">Argomenti della riga di comando.</param>
        /// <returns>Codice di uscita del processo.</returns>
        private static int Main(string[] args)
        {
            try
            {
                CommandLineParser parser = new CommandLineParser();
                CommandLineOptions options = parser.Parse(args);

                ConsoleWriter consoleWriter = new ConsoleWriter();
                AppRunner appRunner = new AppRunner(consoleWriter);

                return appRunner.Run(options);
            }
            catch (Exception ex)
            {
                System.Console.Error.WriteLine("[ERROR] " + ex.Message);

                if (ex.InnerException != null)
                {
                    System.Console.Error.WriteLine("[ERROR] Dettaglio: " + ex.InnerException.Message);
                }

                return 1;
            }
        }
    }
}