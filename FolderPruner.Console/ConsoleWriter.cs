using System;
using System.Linq;
using FolderPruner.Core.Models;

namespace FolderPruner.ConsoleApp
{
    /// <summary>
    /// Gestisce la scrittura dell'output verbose su console.
    /// </summary>
    public sealed class ConsoleWriter
    {
        /// <summary>
        /// Scrive l'intestazione iniziale dell'esecuzione.
        /// </summary>
        /// <param name="options">Opzioni da riga di comando.</param>
        public void WriteHeader(CommandLineOptions options)
        {
            WriteLine($"Comando : {options.Command}");
            WriteLine($"Root    : {options.RootPath}");
            WriteLine($"Config  : {options.ConfigPath}");

            if (string.Equals(options.Command, "clean", StringComparison.OrdinalIgnoreCase))
            {
                WriteLine($"Cycles  : {options.MaxCycles}");
            }
            else if (options.MaxCycles > 1)
            {
                WriteLine("Nota    : --cycles viene ignorato con il comando scan.");
            }

            WriteSeparator();
        }

        /// <summary>
        /// Scrive una nota importante sul comportamento multi-ciclo della pulizia reale.
        /// </summary>
        /// <param name="maxCycles">Numero massimo di cicli richiesto.</param>
        public void WriteCleanMultiCycleNotice(int maxCycles)
        {
            WriteLine("ATTENZIONE:");
            WriteLine($"Il comando clean può eseguire fino a {maxCycles} cicli reali di pulizia.");
            WriteLine("Dopo la rimozione delle cartelle del primo ciclo, alcune cartelle padre");
            WriteLine("potrebbero diventare vuote e risultare cancellabili nei cicli successivi.");
            WriteSeparator();
        }

        /// <summary>
        /// Scrive il riepilogo di una simulazione.
        /// </summary>
        /// <param name="summary">Riepilogo dell'analisi.</param>
        public void WriteSimulationSummary(CleanupExecutionSummary summary)
        {
            for (int i = 0; i < summary.Cycles.Count; i++)
            {
                CleanupCycleSummary cycle = summary.Cycles[i];
                WriteCycleAnalysis(cycle);
            }

            WriteFinalSimulationSummary(summary);
        }

        /// <summary>
        /// Scrive il riepilogo di una pulizia reale.
        /// </summary>
        /// <param name="summary">Riepilogo completo dell'esecuzione.</param>
        public void WriteCleanSummary(CleanupExecutionSummary summary)
        {
            for (int i = 0; i < summary.Cycles.Count; i++)
            {
                CleanupCycleSummary cycle = summary.Cycles[i];
                WriteCycleAnalysis(cycle);

                if (cycle.CleanerResult != null)
                {
                    WriteCycleCleanerResult(cycle);
                }
            }

            WriteFinalCleanSummary(summary);
        }

        /// <summary>
        /// Chiede conferma all'utente prima della cancellazione.
        /// </summary>
        /// <returns><c>true</c> se l'utente conferma, altrimenti <c>false</c>.</returns>
        public bool AskForConfirmation()
        {
            WriteLine(string.Empty);
            Write("Procedo con la cancellazione? (S/N): ");

            string? input = System.Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
            {
                return false;
            }

            string value = input.Trim();

            return string.Equals(value, "S", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(value, "SI", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(value, "Y", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(value, "YES", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Scrive un messaggio informativo.
        /// </summary>
        /// <param name="message">Messaggio da mostrare.</param>
        public void WriteInfo(string message)
        {
            WriteLine($"[INFO] {message}");
        }

        /// <summary>
        /// Scrive un messaggio di errore.
        /// </summary>
        /// <param name="message">Messaggio da mostrare.</param>
        public void WriteError(string message)
        {
            WriteLine($"[ERROR] {message}");
        }

        /// <summary>
        /// Scrive un separatore visivo.
        /// </summary>
        public void WriteSeparator()
        {
            WriteLine(new string('-', 72));
        }

        private void WriteCycleAnalysis(CleanupCycleSummary cycle)
        {
            WriteLine($"CICLO {cycle.CycleNumber}");
            WriteLine($"- Cartelle figlie analizzate          : {cycle.AnalysisPlan.TotalChildFoldersAnalyzed}");
            WriteLine($"- Cartelle candidabili alla pulizia   : {cycle.AnalysisPlan.TotalDeletableFolders}");
            WriteLine($"- Cartelle saltate (reparse point)    : {cycle.AnalysisPlan.TotalSkippedReparsePoints}");
            WriteLine($"- Cartelle mantenute                  : {cycle.AnalysisPlan.TotalKeptFoldersExcludingRoot}");
            WriteLine(string.Empty);

            if (cycle.AnalysisPlan.SkippedReparsePoints.Count > 0)
            {
                WriteLine("Cartelle saltate:");
                foreach (FolderEvaluationResult skipped in cycle.AnalysisPlan.SkippedReparsePoints)
                {
                    WriteLine($"  [SKIP] {skipped.FolderPath}");
                    WriteLine($"         Motivo: {skipped.Description}");
                }

                WriteLine(string.Empty);
            }

            var keptFolders = cycle.AnalysisPlan.KeptFolders
                .Where(x => !x.IsRoot)
                .ToList();

            if (keptFolders.Count > 0)
            {
                WriteLine("Cartelle mantenute:");
                foreach (FolderEvaluationResult kept in keptFolders)
                {
                    WriteLine($"  [KEEP] {kept.FolderPath}");
                    WriteLine($"         Motivo: {kept.Description}");
                    WriteLine($"         File importanti: {kept.ImportantFiles.Count}");
                    WriteLine($"         File esclusi presenti: {kept.ExcludedFiles.Count}");
                }

                WriteLine(string.Empty);
            }

            if (cycle.CandidateFolders.Count > 0)
            {
                WriteLine("Cartelle candidate alla pulizia:");
                foreach (FolderEvaluationResult candidate in cycle.CandidateFolders)
                {
                    WriteLine($"  [DELETE] {candidate.FolderPath}");
                    WriteLine($"           Motivo: {candidate.Description}");

                    if (candidate.ExcludedFiles.Count > 0)
                    {
                        WriteLine("           File esclusi da eliminare:");
                        foreach (string file in candidate.ExcludedFiles)
                        {
                            WriteLine($"             - {file}");
                        }
                    }
                }
            }
            else
            {
                WriteLine("Nessuna cartella candidata alla pulizia nel ciclo corrente.");
            }

            WriteSeparator();
        }

        private void WriteCycleCleanerResult(CleanupCycleSummary cycle)
        {
            FolderCleanerCycleResult result = cycle.CleanerResult!;

            WriteLine($"Risultato pulizia ciclo {cycle.CycleNumber}:");
            WriteLine($"- File cancellati      : {result.DeletedFiles.Count}");
            WriteLine($"- Cartelle cancellate  : {result.DeletedFolders.Count}");
            WriteLine($"- Cartelle già assenti : {result.MissingFolders.Count}");

            if (result.DeletedFiles.Count > 0)
            {
                WriteLine("  File cancellati:");
                foreach (string file in result.DeletedFiles)
                {
                    WriteLine($"    - {file}");
                }
            }

            if (result.DeletedFolders.Count > 0)
            {
                WriteLine("  Cartelle cancellate:");
                foreach (string folder in result.DeletedFolders)
                {
                    WriteLine($"    - {folder}");
                }
            }

            if (result.MissingFolders.Count > 0)
            {
                WriteLine("  Cartelle già assenti:");
                foreach (string folder in result.MissingFolders)
                {
                    WriteLine($"    - {folder}");
                }
            }

            WriteSeparator();
        }

        private void WriteFinalSimulationSummary(CleanupExecutionSummary summary)
        {
            WriteLine("Riepilogo finale scan:");
            WriteLine($"- Cicli eseguiti                          : {summary.ExecutedCycles}");
            WriteLine($"- Totale cartelle candidate alla pulizia : {summary.TotalCandidateFolders}");
            WriteLine($"- Totale cartelle saltate                : {summary.FinalPlan.TotalSkippedReparsePoints}");
            WriteLine($"- Totale cartelle mantenute              : {summary.FinalPlan.TotalKeptFoldersExcludingRoot}");
            WriteSeparator();
        }

        private void WriteFinalCleanSummary(CleanupExecutionSummary summary)
        {
            WriteLine("Riepilogo finale clean:");
            WriteLine($"- Cicli eseguiti                 : {summary.ExecutedCycles}");
            WriteLine($"- Cartelle candidate complessive : {summary.TotalCandidateFolders}");
            WriteLine($"- File cancellati                : {summary.TotalDeletedFiles}");
            WriteLine($"- Cartelle cancellate            : {summary.TotalDeletedFolders}");

            if (summary.StoppedBecauseNothingMoreToDo)
            {
                WriteLine("- Arresto anticipato             : non ci sono più cartelle candidabili.");
            }

            WriteSeparator();
        }

        private static void Write(string message)
        {
            System.Console.Write(message);
        }

        private static void WriteLine(string message)
        {
            System.Console.WriteLine(message);
        }
    }
}