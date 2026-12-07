
using System;
using System.Collections.Generic;
using System.Linq;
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

        private static bool ContainsIngredient(
            Product product, string[] forbidden)
        {
            return product.Ingredients.Any(i =>
                i != null &&
                !string.IsNullOrWhiteSpace(i.Name) &&
                forbidden.Any(word =>
                    i.Name.Contains(word,
                        StringComparison.OrdinalIgnoreCase)));
        }

        private static bool ContainsAnimalOrigin(Product product)
        {
            return product.Ingredients.Any(i => i != null && i.IsAnimalOrigin);
        }

        private static bool MatchesAllergy(string ingredientName, string allergy)
        {
            if (ingredientName.Contains(allergy, StringComparison.OrdinalIgnoreCase) ||
                allergy.Contains(ingredientName, StringComparison.OrdinalIgnoreCase))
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
                group.Any(term => ingredientName.Contains(term, StringComparison.OrdinalIgnoreCase)) &&
                group.Any(term => allergy.Contains(term, StringComparison.OrdinalIgnoreCase)));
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
                    StringComparison.OrdinalIgnoreCase)))
                warnings.Add(
                    "Balanced nutritional assessment requires verification.");

            return warnings.Distinct().ToList();
        }

        // Determine overall compatibility
        public CompatibilityStatus AnalyzeProduct(
            Product product, UserProfile user)
        {
            ArgumentNullException.ThrowIfNull(product);
            ArgumentNullException.ThrowIfNull(user);

            if (FindAllergenWarnings(product, user).Count > 0)
                return CompatibilityStatus.Incompatible;

            if (product.Ingredients == null)
                return CompatibilityStatus.NeedsVerification;

            List<string> warnings =
                FindDietaryWarnings(product, user);

            bool hasDefiniteViolation = warnings.Any(w =>
                !w.Contains("cannot be verified", StringComparison.OrdinalIgnoreCase) &&
                !w.Contains("requires verification", StringComparison.OrdinalIgnoreCase));

            if (hasDefiniteViolation)
                return CompatibilityStatus.Incompatible;

            if (product.Ingredients.Count == 0 || !product.IsDataComplete)
                return CompatibilityStatus.NeedsVerification;

            if (warnings.Count > 0)
                return CompatibilityStatus.NeedsVerification;

            return CompatibilityStatus.Compatible;
        }

        // Boolean compatibility check
        public bool IsCompatible(Product product, UserProfile user)
        {
            return AnalyzeProduct(product, user) ==
                CompatibilityStatus.Compatible;
        }
    }
}
