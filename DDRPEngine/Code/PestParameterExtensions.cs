using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Ddrp_Dotnet.Engine.Code;

// // /// <summary>
// // /// Extensions pour charger les traductions de stades depuis LabelService.
// // /// </summary>
// // public static class PestParameterExtensions
// // {
// //     /// <summary>
// //     /// Charge les traductions des noms de stades depuis LabelService.
// //     /// </summary>
// //     /// <param name="pestParams">Les paramètres du ravageur.</param>
// //     /// <param name="labelService">Le service de labels.</param>
// //     /// <returns>Les paramètres avec les traductions chargées.</returns>
// //     public static PestParameters LoadStageTranslations(this PestParameters pestParams)
// //     {
// //         if (pestParams.StageOrder == null || !pestParams.StageOrder.Any())
// //         {
// //             return pestParams;
// //         }

// //         var translations = new Dictionary<string, IReadOnlyDictionary<string, string>>();
        
// //         // Récupérer tous les labels et créer un dictionnaire par clé
// //         var allLabels = labelService.GetLabels();
// //         var labelsByKey = allLabels.ToDictionary(l => l.Key, StringComparer.OrdinalIgnoreCase);

// //         foreach (var stageName in pestParams.StageOrder)
// //         {
// //             // Convertir le nom du stade en clé de label (ex: "OverwinteringEgg" -> "ddrp-stage-overwintering-egg")
// //             var labelKey = $"ddrp-stage-{ToKebabCase(stageName)}";
            
// //             // Charger le label depuis le dictionnaire
// //             if (labelsByKey.TryGetValue(labelKey, out var label))
// //             {
// //                 var stageTranslations = new Dictionary<string, string>
// //                 {
// //                     ["en"] = label.EnglishOverload ?? label.DefaultEnglishText,
// //                     ["fr"] = label.FrenchOverload ?? label.DefaultFrenchText
// //                 };

// //                 translations[stageName] = stageTranslations;
// //             }
// //         }

// //         pestParams.StageTranslations = translations;
// //         return pestParams;
// //     }

// //     private static string ToKebabCase(string value)
// //     {
// //         if (string.IsNullOrWhiteSpace(value))
// //         {
// //             return string.Empty;
// //         }

// //         var builder = new StringBuilder(value.Length + 8);
// //         for (var i = 0; i < value.Length; i++)
// //         {
// //             var current = value[i];

// //             if (current == ' ' || current == '_')
// //             {
// //                 if (builder.Length > 0 && builder[^1] != '-')
// //                 {
// //                     builder.Append('-');
// //                 }

// //                 continue;
// //             }

// //             if (char.IsUpper(current))
// //             {
// //                 if (i > 0)
// //                 {
// //                     var previous = value[i - 1];
// //                     if (char.IsLower(previous) || char.IsDigit(previous))
// //                     {
// //                         builder.Append('-');
// //                     }
// //                 }

// //                 builder.Append(char.ToLowerInvariant(current));
// //                 continue;
// //             }

// //             builder.Append(current);
// //         }

// //         return builder.ToString();
// //     }
// // }
