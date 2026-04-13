using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FolderPruner.Core.Exceptions;
using FolderPruner.Core.Models;
using FolderPruner.Core.Utilities;

namespace FolderPruner.Core.Services
{
    /// <summary>
    /// Esegue la pulizia effettiva del filesystem per un singolo ciclo,
    /// cancellando prima i file esclusi e poi le cartelle diventate vuote.
    /// </summary>
    public sealed class FolderCleaner
    {
        /// <summary>
        /// Esegue la pulizia delle cartelle passate in input.
        /// </summary>
        /// <param name="foldersToDelete">Cartelle da processare nel ciclo corrente.</param>
        /// <returns>Risultato dettagliato del ciclo di pulizia.</returns>
        /// <exception cref="ArgumentNullException">
        /// Viene sollevata se la collezione di input è nulla.
        /// </exception>
        /// <exception cref="CleanupException">
        /// Viene sollevata al primo errore durante la cancellazione.
        /// </exception>
        public FolderCleanerCycleResult ExecuteCycle(IReadOnlyList<FolderEvaluationResult> foldersToDelete)
        {
            if (foldersToDelete == null)
            {
                throw new ArgumentNullException(nameof(foldersToDelete));
            }

            FolderCleanerCycleResult result = new FolderCleanerCycleResult();

            for (int i = 0; i < foldersToDelete.Count; i++)
            {
                FolderEvaluationResult folder = foldersToDelete[i];
                ProcessFolder(folder, result);
            }

            return result;
        }

        /// <summary>
        /// Processa una singola cartella del ciclo corrente.
        /// </summary>
        /// <param name="folder">Cartella da processare.</param>
        /// <param name="cycleResult">Risultato aggregato del ciclo.</param>
        private static void ProcessFolder(FolderEvaluationResult folder, FolderCleanerCycleResult cycleResult)
        {
            if (folder == null)
            {
                throw new CleanupException("È stata trovata una cartella nulla durante il ciclo di pulizia.");
            }

            if (string.IsNullOrWhiteSpace(folder.FolderPath))
            {
                throw new CleanupException("È stata trovata una cartella con percorso non valido durante il ciclo di pulizia.");
            }

            if (!folder.CanDelete)
            {
                throw new CleanupException(
                    $"La cartella '{folder.FolderPath}' non è marcata come candidabile alla cancellazione.");
            }

            if (folder.IsRoot)
            {
                throw new CleanupException(
                    $"Tentativo non consentito di cancellare la cartella radice: {folder.FolderPath}");
            }

            if (folder.IsReparsePoint || FileSystemGuards.IsReparsePoint(folder.FolderPath))
            {
                throw new CleanupException(
                    $"Tentativo non consentito di cancellare un reparse point: {folder.FolderPath}");
            }

            if (folder.Reason != FolderDeleteReason.Empty &&
                folder.Reason != FolderDeleteReason.OnlyExcludedFiles)
            {
                throw new CleanupException(
                    $"La cartella '{folder.FolderPath}' ha un motivo di cancellazione non valido: {folder.Reason}.");
            }

            if (!Directory.Exists(folder.FolderPath))
            {
                cycleResult.MissingFolders.Add(folder.FolderPath);
                return;
            }

            ValidateFolderStateBeforeDeletion(folder);

            for (int i = 0; i < folder.ExcludedFiles.Count; i++)
            {
                string excludedFilePath = folder.ExcludedFiles[i];
                DeleteExcludedFile(excludedFilePath, folder.FolderPath, cycleResult);
            }

            EnsureDirectoryIsEmpty(folder.FolderPath);

            DeleteDirectory(folder.FolderPath, cycleResult);
        }

        /// <summary>
        /// Verifica nuovamente che la cartella sia in uno stato compatibile con la cancellazione.
        /// Questa validazione protegge da risultati di analisi costruiti male o divenuti obsoleti.
        /// </summary>
        /// <param name="folder">Cartella candidata alla cancellazione.</param>
        /// <exception cref="CleanupException">
        /// Viene sollevata se la cartella contiene elementi non coerenti con il motivo di cancellazione.
        /// </exception>
        private static void ValidateFolderStateBeforeDeletion(FolderEvaluationResult folder)
        {
            try
            {
                string[] currentDirectories = Directory.GetDirectories(folder.FolderPath);
                if (currentDirectories.Length > 0)
                {
                    throw new CleanupException(
                        $"La cartella '{folder.FolderPath}' contiene ancora sottocartelle e non può essere cancellata.");
                }

                string[] currentFiles = Directory.GetFiles(folder.FolderPath);

                if (folder.Reason == FolderDeleteReason.Empty)
                {
                    if (currentFiles.Length > 0)
                    {
                        throw new CleanupException(
                            $"La cartella '{folder.FolderPath}' era stata classificata come vuota ma contiene ancora file.");
                    }

                    return;
                }

                HashSet<string> expectedExcludedFiles = new HashSet<string>(
                    folder.ExcludedFiles ?? new List<string>(),
                    StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < currentFiles.Length; i++)
                {
                    string currentFile = currentFiles[i];

                    if (!expectedExcludedFiles.Contains(currentFile))
                    {
                        throw new CleanupException(
                            $"La cartella '{folder.FolderPath}' contiene il file non previsto '{currentFile}' e non può essere cancellata.");
                    }

                    string? actualParent = Path.GetDirectoryName(currentFile);

                    if (!string.Equals(actualParent, folder.FolderPath, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new CleanupException(
                            $"Il file '{currentFile}' non appartiene direttamente alla cartella '{folder.FolderPath}'.");
                    }
                }

                if (currentFiles.Length != expectedExcludedFiles.Count)
                {
                    List<string> missingExpectedFiles = expectedExcludedFiles
                        .Where(x => !File.Exists(x))
                        .ToList();

                    if (missingExpectedFiles.Count > 0)
                    {
                        throw new CleanupException(
                            $"La cartella '{folder.FolderPath}' non è più coerente con l'analisi: alcuni file esclusi previsti non esistono più.");
                    }
                }
            }
            catch (CleanupException)
            {
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new CleanupException(
                    $"Accesso negato durante la validazione della cartella '{folder.FolderPath}'.",
                    ex);
            }
            catch (IOException ex)
            {
                throw new CleanupException(
                    $"Errore di I/O durante la validazione della cartella '{folder.FolderPath}'.",
                    ex);
            }
            catch (Exception ex)
            {
                throw new CleanupException(
                    $"Errore durante la validazione della cartella '{folder.FolderPath}'.",
                    ex);
            }
        }

        /// <summary>
        /// Cancella un file escluso appartenente a una cartella candidata.
        /// </summary>
        /// <param name="filePath">Percorso completo del file da cancellare.</param>
        /// <param name="parentFolderPath">Percorso della cartella che contiene il file.</param>
        /// <param name="cycleResult">Risultato aggregato del ciclo.</param>
        private static void DeleteExcludedFile(
            string filePath,
            string parentFolderPath,
            FolderCleanerCycleResult cycleResult)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    return;
                }

                string? actualParent = Path.GetDirectoryName(filePath);

                if (!string.Equals(actualParent, parentFolderPath, StringComparison.OrdinalIgnoreCase))
                {
                    throw new CleanupException(
                        $"Il file '{filePath}' non appartiene direttamente alla cartella '{parentFolderPath}'.");
                }

                File.SetAttributes(filePath, FileAttributes.Normal);
                File.Delete(filePath);

                cycleResult.DeletedFiles.Add(filePath);
            }
            catch (CleanupException)
            {
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new CleanupException(
                    $"Accesso negato durante la cancellazione del file escluso '{filePath}'.",
                    ex);
            }
            catch (IOException ex)
            {
                throw new CleanupException(
                    $"Errore di I/O durante la cancellazione del file escluso '{filePath}'.",
                    ex);
            }
            catch (Exception ex)
            {
                throw new CleanupException(
                    $"Errore durante la cancellazione del file escluso '{filePath}'.",
                    ex);
            }
        }

        /// <summary>
        /// Verifica che la cartella sia effettivamente vuota prima della cancellazione.
        /// </summary>
        /// <param name="folderPath">Percorso della cartella da verificare.</param>
        /// <exception cref="CleanupException">
        /// Viene sollevata se la cartella contiene ancora file o sottocartelle.
        /// </exception>
        private static void EnsureDirectoryIsEmpty(string folderPath)
        {
            try
            {
                string[] files = Directory.GetFiles(folderPath);
                string[] directories = Directory.GetDirectories(folderPath);

                if (files.Length > 0 || directories.Length > 0)
                {
                    throw new CleanupException(
                        $"La cartella '{folderPath}' non è vuota dopo la cancellazione dei file esclusi.");
                }
            }
            catch (CleanupException)
            {
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new CleanupException(
                    $"Accesso negato durante la verifica della cartella '{folderPath}'.",
                    ex);
            }
            catch (IOException ex)
            {
                throw new CleanupException(
                    $"Errore di I/O durante la verifica della cartella '{folderPath}'.",
                    ex);
            }
            catch (Exception ex)
            {
                throw new CleanupException(
                    $"Errore durante la verifica della cartella '{folderPath}'.",
                    ex);
            }
        }

        /// <summary>
        /// Cancella una cartella che è stata verificata come vuota.
        /// Prima rimuove eventuali attributi ReadOnly, Hidden e System dalla directory.
        /// </summary>
        /// <param name="folderPath">Percorso completo della cartella da cancellare.</param>
        /// <param name="cycleResult">Risultato aggregato del ciclo.</param>
        private static void DeleteDirectory(string folderPath, FolderCleanerCycleResult cycleResult)
        {
            try
            {
                FileSystemGuards.NormalizeDirectoryAttributesForDeletion(folderPath);
                Directory.Delete(folderPath, recursive: false);
                cycleResult.DeletedFolders.Add(folderPath);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new CleanupException(
                    $"Accesso negato durante la cancellazione della cartella '{folderPath}'.",
                    ex);
            }
            catch (IOException ex)
            {
                throw new CleanupException(
                    $"Errore di I/O durante la cancellazione della cartella '{folderPath}'.",
                    ex);
            }
            catch (Exception ex)
            {
                throw new CleanupException(
                    $"Errore durante la cancellazione della cartella '{folderPath}'.",
                    ex);
            }
        }
    }
}