using System;
using System.Collections.Generic;
using System.IO;
using FolderPruner.Core.Matching;
using FolderPruner.Core.Models;
using FolderPruner.Core.Utilities;

namespace FolderPruner.Core.Services
{
    /// <summary>
    /// Analizza ricorsivamente l'albero delle cartelle a partire da una root,
    /// classificando ogni cartella come cancellabile, da mantenere oppure da saltare.
    /// </summary>
    public sealed class FolderAnalyzer
    {
        private readonly IExclusionMatcher _exclusionMatcher;

        /// <summary>
        /// Inizializza una nuova istanza della classe <see cref="FolderAnalyzer"/>.
        /// </summary>
        /// <param name="exclusionMatcher">
        /// Componente usato per determinare se un file appartiene alle regole di esclusione.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Viene sollevata se il matcher è nullo.
        /// </exception>
        public FolderAnalyzer(IExclusionMatcher exclusionMatcher)
        {
            _exclusionMatcher = exclusionMatcher ?? throw new ArgumentNullException(nameof(exclusionMatcher));
        }

        /// <summary>
        /// Esegue l'analisi completa della directory radice.
        /// La root viene inclusa nei risultati ma non è mai cancellabile.
        /// </summary>
        /// <param name="rootPath">Percorso della directory radice da analizzare.</param>
        /// <returns>Piano completo di analisi e pulizia.</returns>
        public CleanupPlan Analyze(string rootPath)
        {
            FileSystemGuards.EnsureValidRootDirectory(rootPath);

            string normalizedRootPath = Path.GetFullPath(rootPath);
            List<FolderEvaluationResult> results = new List<FolderEvaluationResult>();

            AnalyzeInternal(normalizedRootPath, normalizedRootPath, isRoot: true, results: results);

            return new CleanupPlan
            {
                AllResults = results
            };
        }

        /// <summary>
        /// Analizza una cartella e tutte le sue sottocartelle con visita bottom-up.
        /// </summary>
        /// <param name="rootPath">Percorso della root.</param>
        /// <param name="currentPath">Percorso della cartella corrente.</param>
        /// <param name="isRoot">Indica se la cartella corrente è la root.</param>
        /// <param name="results">Collezione finale dei risultati.</param>
        /// <returns>
        /// Il risultato di analisi della cartella corrente.
        /// </returns>
        private FolderEvaluationResult AnalyzeInternal(
            string rootPath,
            string currentPath,
            bool isRoot,
            List<FolderEvaluationResult> results)
        {
            if (FileSystemGuards.IsReparsePoint(currentPath))
            {
                FolderEvaluationResult skippedResult = CreateSkippedReparsePointResult(rootPath, currentPath, isRoot);
                results.Add(skippedResult);
                return skippedResult;
            }

            string[] childDirectories = Directory.GetDirectories(currentPath);
            string[] files = Directory.GetFiles(currentPath);

            List<FolderEvaluationResult> childResults = new List<FolderEvaluationResult>();

            for (int i = 0; i < childDirectories.Length; i++)
            {
                FolderEvaluationResult childResult = AnalyzeInternal(
                    rootPath,
                    childDirectories[i],
                    isRoot: false,
                    results: results);

                childResults.Add(childResult);
            }

            FolderEvaluationResult currentResult = EvaluateCurrentFolder(
                rootPath,
                currentPath,
                isRoot,
                childDirectories,
                files,
                childResults);

            results.Add(currentResult);

            return currentResult;
        }

        /// <summary>
        /// Valuta la cartella corrente in base ai file contenuti e ai figli diretti.
        /// </summary>
        /// <param name="rootPath">Percorso della root.</param>
        /// <param name="currentPath">Percorso della cartella corrente.</param>
        /// <param name="isRoot">Indica se la cartella corrente è la root.</param>
        /// <param name="childDirectories">Sottocartelle dirette della cartella corrente.</param>
        /// <param name="files">File diretti della cartella corrente.</param>
        /// <param name="childResults">Risultati di analisi delle sottocartelle dirette.</param>
        /// <returns>Risultato completo della cartella corrente.</returns>
        private FolderEvaluationResult EvaluateCurrentFolder(
            string rootPath,
            string currentPath,
            bool isRoot,
            string[] childDirectories,
            string[] files,
            List<FolderEvaluationResult> childResults)
        {
            List<string> excludedFiles = new List<string>();
            List<string> importantFiles = new List<string>();

            for (int i = 0; i < files.Length; i++)
            {
                string filePath = files[i];
                string fileName = Path.GetFileName(filePath);

                if (_exclusionMatcher.IsExcluded(fileName))
                {
                    excludedFiles.Add(filePath);
                }
                else
                {
                    importantFiles.Add(filePath);
                }
            }

            int childDirectoryCount = childDirectories.Length;

            FolderEvaluationResult result = new FolderEvaluationResult
            {
                FolderPath = currentPath,
                Depth = FileSystemGuards.GetDepth(rootPath, currentPath),
                IsRoot = isRoot,
                IsReparsePoint = false,
                FileCount = files.Length,
                ChildDirectoryCount = childDirectoryCount,
                ExcludedFiles = excludedFiles,
                ImportantFiles = importantFiles
            };

            ApplyClassification(result);

            return result;
        }

        /// <summary>
        /// Applica la classificazione finale alla cartella corrente.
        /// </summary>
        /// <param name="result">Risultato della cartella da classificare.</param>
        /// <param name="childResults">Risultati delle sottocartelle dirette.</param>
        private static void ApplyClassification(FolderEvaluationResult result)
        {
            if (result.IsRoot)
            {
                result.CanDelete = false;
                result.Reason = FolderDeleteReason.RootFolder;
                result.Description = "Cartella radice: viene analizzata ma non può essere cancellata.";
                return;
            }

            if (result.IsReparsePoint)
            {
                result.CanDelete = false;
                result.Reason = FolderDeleteReason.SkippedReparsePoint;
                result.Description = "Cartella saltata perché reparse point, junction o symlink.";
                return;
            }

            if (result.ChildDirectoryCount > 0)
            {
                result.CanDelete = false;
                result.Reason = FolderDeleteReason.ContainsChildDirectories;
                result.Description = "La cartella contiene sottocartelle dirette e non può essere cancellata in questa valutazione.";
                return;
            }

            if (result.FileCount == 0)
            {
                result.CanDelete = true;
                result.Reason = FolderDeleteReason.Empty;
                result.Description = "Cartella vuota.";
                return;
            }

            if (result.ImportantFiles.Count > 0)
            {
                result.CanDelete = false;
                result.Reason = FolderDeleteReason.ContainsImportantFiles;
                result.Description = "La cartella contiene almeno un file non escluso.";
                return;
            }

            if (result.ExcludedFiles.Count > 0)
            {
                result.CanDelete = true;
                result.Reason = FolderDeleteReason.OnlyExcludedFiles;
                result.Description = "La cartella contiene solo file esclusi e nessuna sottocartella.";
                return;
            }

            result.CanDelete = false;
            result.Reason = FolderDeleteReason.None;
            result.Description = "Cartella non classificata.";
        }

        /// <summary>
        /// Crea il risultato di una cartella saltata perché reparse point.
        /// </summary>
        /// <param name="rootPath">Percorso della root.</param>
        /// <param name="currentPath">Percorso della cartella corrente.</param>
        /// <param name="isRoot">Indica se la cartella corrente è la root.</param>
        /// <returns>Risultato della cartella saltata.</returns>
        private static FolderEvaluationResult CreateSkippedReparsePointResult(
            string rootPath,
            string currentPath,
            bool isRoot)
        {
            return new FolderEvaluationResult
            {
                FolderPath = currentPath,
                Depth = FileSystemGuards.GetDepth(rootPath, currentPath),
                IsRoot = isRoot,
                IsReparsePoint = true,
                FileCount = 0,
                ChildDirectoryCount = 0,
                CanDelete = false,
                Reason = FolderDeleteReason.SkippedReparsePoint,
                Description = "Cartella saltata perché reparse point, junction o symlink."
            };
        }
    }
}