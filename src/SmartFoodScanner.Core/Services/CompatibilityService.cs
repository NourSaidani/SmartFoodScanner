
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using SmartFoodScanner.Core.Models;

namespace SmartFoodScanner.Core.Services
{
    public enum CompatibilityStatus
    {
        Compatible,
        Incompatible,
        NeedsVerification
    }

    public class CompatibilityService
    {
        private static readonly string[] VeganForbidden =
        {
            "milk", "lait", "egg", "oeuf", "œuf", "honey", "miel",
            "gelatin", "gélatine", "meat", "viande", "butter", "beurre",
            "cheese", "fromage", "cream", "crème", "whey", "petit-lait",
            "casein", "caséine"
        };

        private static readonly string[] VegetarianForbidden =
        {
            "meat", "viande", "gelatin", "gélatine", "fish", "poisson",
            "chicken", "poulet", "beef", "boeuf", "bœuf", "pork", "porc",
            "seafood", "fruits de mer"
        };

        private static readonly string[] GlutenSources =
        {
            "wheat", "blé", "barley", "orge", "rye", "seigle", "gluten"
        };

        private static bool ContainsTerm(string text, string term)
        {
            if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(term))
                return false;

            string pattern = $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(term.Trim())}(?![\p{{L}}\p{{N}}])";
            return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private static bool ContainsIngredient(
            Product product, string[] forbidden)
        {
            return (product.Ingredients ?? new List<Ingredient>()).Any(i =>
                i != null &&
                !string.IsNullOrWhiteSpace(i.Name) &&
                forbidden.Any(word => ContainsTerm(i.Name, word)));
        }

        private static bool ContainsAnimalOrigin(Product product)
        {
            return (product.Ingredients ?? new List<Ingredient>())
                .Any(i => i != null && i.IsAnimalOrigin);
        }

        private static bool MatchesAllergy(string ingredientName, string allergy)
        {
            if (ContainsTerm(ingredientName, allergy) ||
                ContainsTerm(allergy, ingredientName))
                return true;

            string[][] synonymGroups =
            {
                new[] { "milk", "lait", "dairy", "protéines de lait" },
                new[] { "peanut", "peanuts", "arachide", "arachides" },
                new[] { "celery", "céleri" },
                new[] { "wheat", "blé", "gluten", "farine de blé" },
                new[] { "egg", "eggs", "oeuf", "œuf" },
                new[] { "fish", "poisson" },
                new[] { "soy", "soja" },
                new[] { "sesame", "sésame" }
            };

            return synonymGroups.Any(group =>
                group.Any(term => ContainsTerm(ingredientName, term)) &&
                group.Any(term => ContainsTerm(allergy, term)));
        }

        // Detect allergens
        public List<string> FindAllergenWarnings(
            Product product, UserProfile user)
        {
            ArgumentNullException.ThrowIfNull(product);
            ArgumentNullException.ThrowIfNull(user);

            List<string> ingredientWarnings = (product.Ingredients ?? new List<Ingredient>())
                .Where(i => i != null &&
                    !string.IsNullOrWhiteSpace(i.Name))
                .Where(i => user.Allergies.Any(a =>
                    !string.IsNullOrWhiteSpace(a) &&
                    MatchesAllergy(i.Name, a.Trim())))
                .Select(i => i.Name)
                .ToList();

            List<string> traceWarnings = (product.TraceAllergens ?? new List<string>())
                .Where(trace => !string.IsNullOrWhiteSpace(trace))
                .Where(trace => user.Allergies.Any(a =>
                    !string.IsNullOrWhiteSpace(a) &&
                    MatchesAllergy(trace, a.Trim())))
                .Select(trace => $"May contain traces of {trace.Trim()}")
                .ToList();

            return ingredientWarnings
                .Concat(traceWarnings)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        // Analyze dietary restrictions
        public List<string> FindDietaryWarnings(
            Product product, UserProfile user)
        {
            ArgumentNullException.ThrowIfNull(product);
            ArgumentNullException.ThrowIfNull(user);

            List<string> warnings = new List<string>();

            bool vegan = user.IsVegan ||
                user.DietaryRestrictions.Any(r =>
                    string.Equals(r, "Vegan",
                        StringComparison.OrdinalIgnoreCase));

            bool vegetarian = user.IsVegetarian ||
                user.DietaryRestrictions.Any(r =>
                    string.Equals(r, "Vegetarian",
                        StringComparison.OrdinalIgnoreCase));

            if (vegan &&
                (ContainsIngredient(product, VeganForbidden) ||
                 ContainsAnimalOrigin(product)))
                warnings.Add("Product may not be vegan.");

            if (vegetarian &&
                ContainsIngredient(product, VegetarianForbidden))
                warnings.Add("Product may not be vegetarian.");

            if (user.DietaryRestrictions.Any(r =>
                string.Equals(r, "GlutenFree",
                    StringComparison.OrdinalIgnoreCase)) &&
                ContainsIngredient(product, GlutenSources))
                warnings.Add("Product may contain gluten.");

            if (user.DietaryRestrictions.Any(r =>
                string.Equals(r, "LowSugar",
                    StringComparison.OrdinalIgnoreCase)))
            {
                if (!product.HasSugars)
                    warnings.Add("LowSugar criterion cannot be verified: sugar data is missing.");
                else if (product.Sugar > 5)
                    warnings.Add("Product exceeds the LowSugar criterion (5g/100g).");
            }

            if (user.MaxSugar > 0)
            {
                if (!product.HasSugars)
                    warnings.Add("Profile sugar limit cannot be verified: sugar data is missing.");
                else if (product.Sugar > user.MaxSugar)
                    warnings.Add(
                        $"Product sugar ({product.Sugar}g/100g) exceeds the profile limit ({user.MaxSugar}g/100g).");
            }

            if (user.MaxSalt > 0)
            {
                if (!product.HasSalt)
                    warnings.Add("Profile salt limit cannot be verified: salt data is missing.");
                else if (product.Salt > user.MaxSalt)
                    warnings.Add(
                        $"Product salt ({product.Salt}g/100g) exceeds the profile limit ({user.MaxSalt}g/100g).");
            }

            if (user.DietaryRestrictions.Any(r =>
                string.Equals(r, "Balanced",
                    StringComparison.OrdinalIgnoreCase)) &&
                (!product.HasEnergyKcal || !product.HasProteins ||
                 !product.HasCarbs || !product.HasSugars ||
                 !product.HasFats || !product.HasSalt))
                warnings.Add(
                    "Balanced nutritional assessment requires verification because one or more nutrition values are missing.");

            return warnings.Distinct().ToList();
        }

        // Return an explainable result with a strict allergen-first priority.
        public AnalysisResult AnalyzeProduct(
            Product product, UserProfile user)
        {
            ArgumentNullException.ThrowIfNull(product);
            ArgumentNullException.ThrowIfNull(user);

            var result = new AnalysisResult();
            result.DetectedAllergens = FindAllergenWarnings(product, user);
            result.CriteriaNotSatisfied = FindDietaryWarnings(product, user)
                .Where(w => !w.Contains("cannot be verified", StringComparison.OrdinalIgnoreCase) &&
                            !w.Contains("requires verification", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (product.Ingredients == null || product.Ingredients.Count == 0)
                result.MissingInformation.Add("Complete ingredient list is unavailable.");

            if (!product.HasEnergyKcal) result.MissingInformation.Add("Energy (kcal) is missing.");
            if (!product.HasProteins) result.MissingInformation.Add("Protein (g) is missing.");
            if (!product.HasCarbs) result.MissingInformation.Add("Carbohydrates (g) are missing.");
            if (!product.HasSugars) result.MissingInformation.Add("Sugar (g) is missing.");
            if (!product.HasFats) result.MissingInformation.Add("Fat (g) is missing.");
            if (!product.HasSalt) result.MissingInformation.Add("Salt (g) is missing.");

            if (product.Ingredients != null &&
                product.Ingredients.Any(i => i != null &&
                    string.Equals(i.OriginStatus, "Unknown", StringComparison.OrdinalIgnoreCase)))
                result.MissingInformation.Add("Origin of one or more ingredients is unknown.");

            if (!product.IsDataComplete && result.MissingInformation.Count == 0)
                result.MissingInformation.Add("Product completeness has not been confirmed.");

            bool allergenDetected = result.DetectedAllergens.Count > 0;
            bool definiteViolation = result.CriteriaNotSatisfied.Count > 0;

            if (allergenDetected)
            {
                result.Status = CompatibilityStatus.Incompatible;
                result.Reasons.Add("Priority alert: an ingredient or trace matches an allergy declared by the user.");
            }
            else if (definiteViolation)
            {
                result.Status = CompatibilityStatus.Incompatible;
            }
            else if (result.MissingInformation.Count > 0 ||
                     FindDietaryWarnings(product, user).Count > 0)
            {
                result.Status = CompatibilityStatus.NeedsVerification;
            }
            else
            {
                result.Status = CompatibilityStatus.Compatible;
            }

            result.Reasons.AddRange(result.DetectedAllergens.Select(a => $"Allergen detected: {a}"));
            result.Reasons.AddRange(result.CriteriaNotSatisfied);
            result.Reasons.AddRange(result.MissingInformation.Select(m => $"Needs verification: {m}"));

            if (result.Reasons.Count == 0)
                result.Reasons.Add("No declared allergen or dietary conflict was detected in the available information.");

            return result;
        }

        // Explicitly named alias for callers that prefer a detailed method name.
        public AnalysisResult AnalyzeProductDetailed(
            Product product, UserProfile user)
        {
            return AnalyzeProduct(product, user);
        }

        public CompatibilityStatus GetCompatibilityStatus(
            Product product, UserProfile user)
        {
            return AnalyzeProduct(product, user).Status;
        }

        // Boolean compatibility check
        public bool IsCompatible(Product product, UserProfile user)
        {
            return AnalyzeProduct(product, user).Status ==
                CompatibilityStatus.Compatible;
        }
    }
}
