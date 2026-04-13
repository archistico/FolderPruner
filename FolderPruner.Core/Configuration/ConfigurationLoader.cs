using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using FolderPruner.Core.Exceptions;

namespace FolderPruner.Core.Configuration
{
    /// <summary>
    /// Carica e valida la configurazione JSON del programma.
    /// </summary>
    public sealed class ConfigurationLoader
    {
        /// <summary>
        /// Carica la configurazione da un file JSON e la valida.
        /// </summary>
        /// <param name="configFilePath">Percorso completo del file JSON di configurazione.</param>
        /// <returns>Configurazione pulita e validata.</returns>
        /// <exception cref="ArgumentException">
        /// Viene sollevata se il percorso del file è nullo, vuoto o contiene solo spazi.
        /// </exception>
        /// <exception cref="ConfigurationException">
        /// Viene sollevata se il file non esiste, il JSON non è valido
        /// oppure la configurazione risulta vuota o incoerente.
        /// </exception>
        public CleanupConfiguration Load(string configFilePath)
        {
            if (string.IsNullOrWhiteSpace(configFilePath))
            {
                throw new ArgumentException("Il percorso del file di configurazione non è valido.", nameof(configFilePath));
            }

            if (!File.Exists(configFilePath))
            {
                throw new ConfigurationException(
                    $"Il file di configurazione non esiste: {configFilePath}");
            }

            CleanupConfiguration? configuration;

            try
            {
                string json = File.ReadAllText(configFilePath);

                configuration = JsonSerializer.Deserialize<CleanupConfiguration>(
                    json,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
            }
            catch (JsonException ex)
            {
                throw new ConfigurationException(
                    $"Il file di configurazione contiene un JSON non valido: {configFilePath}",
                    ex);
            }
            catch (Exception ex)
            {
                throw new ConfigurationException(
                    $"Errore durante la lettura del file di configurazione: {configFilePath}",
                    ex);
            }

            if (configuration == null)
            {
                throw new ConfigurationException(
                    $"Il file di configurazione è vuoto o non interpretabile: {configFilePath}");
            }

            Normalize(configuration);

            Validate(configuration, configFilePath);

            return configuration;
        }

        /// <summary>
        /// Normalizza la configurazione rimuovendo valori vuoti, spazi superflui e duplicati.
        /// </summary>
        /// <param name="configuration">Configurazione da normalizzare.</param>
        private static void Normalize(CleanupConfiguration configuration)
        {
            configuration.ExactFileNames = NormalizeList(configuration.ExactFileNames);
            configuration.FilePatterns = NormalizeList(configuration.FilePatterns);
        }

        /// <summary>
        /// Valida la configurazione caricata dal file JSON.
        /// </summary>
        /// <param name="configuration">Configurazione da verificare.</param>
        /// <param name="configFilePath">Percorso del file di configurazione, usato per il messaggio di errore.</param>
        /// <exception cref="ConfigurationException">
        /// Viene sollevata se la configurazione non contiene alcuna regola utilizzabile.
        /// </exception>
        private static void Validate(CleanupConfiguration configuration, string configFilePath)
        {
            bool hasExactNames = configuration.ExactFileNames.Count > 0;
            bool hasPatterns = configuration.FilePatterns.Count > 0;

            if (!hasExactNames && !hasPatterns)
            {
                throw new ConfigurationException(
                    "La configurazione non contiene alcuna regola valida. " +
                    $"Aggiungi almeno un elemento in ExactFileNames o FilePatterns. File: {configFilePath}");
            }
        }

        /// <summary>
        /// Pulisce una lista di stringhe rimuovendo valori nulli, vuoti e duplicati.
        /// Il confronto viene effettuato in modo case-insensitive.
        /// </summary>
        /// <param name="items">Elenco da pulire.</param>
        /// <returns>Elenco normalizzato.</returns>
        private static List<string> NormalizeList(List<string>? items)
        {
            if (items == null || items.Count == 0)
            {
                return new List<string>();
            }

            return items
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}