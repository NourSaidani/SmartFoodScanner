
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
            "milk", "egg", "honey", "gelatin", "meat",
            "butter", "cheese", "cream", "whey", "casein"
        };

        private static readonly string[] VegetarianForbidden =
        {
            "meat", "gelatin", "fish", "chicken",
            "beef", "pork", "seafood"
        };

        private static readonly string[] GlutenSources =
        {
            "wheat", "barley", "rye", "gluten"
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

        // Detect allergens
        public List<string> FindAllergenWarnings(
            Product product, UserProfile user)
        {
            ArgumentNullException.ThrowIfNull(product);
            ArgumentNullException.ThrowIfNull(user);

            return product.Ingredients
                .Where(i => i != null &&
                    !string.IsNullOrWhiteSpace(i.Name))
                .Where(i => user.Allergies.Any(a =>
                    !string.IsNullOrWhiteSpace(a) &&
                    i.Name.Contains(a.Trim(),
                        StringComparison.OrdinalIgnoreCase)))
                .Select(i => i.Name)
                .Distinct()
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

            if (vegan && ContainsIngredient(product, VeganForbidden))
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
                    StringComparison.OrdinalIgnoreCase)) &&
                product.Sugar > 5)
                warnings.Add(
                    "Product exceeds the LowSugar criterion (5g/100g).");

            if (user.MaxSugar > 0 && product.Sugar > user.MaxSugar)
                warnings.Add(
                    $"Product sugar ({product.Sugar}g/100g) exceeds the profile limit ({user.MaxSugar}g/100g).");

            if (user.MaxSalt > 0 && product.Salt > user.MaxSalt)
                warnings.Add(
                    $"Product salt ({product.Salt}g/100g) exceeds the profile limit ({user.MaxSalt}g/100g).");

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

            if (product.Ingredients == null ||
                product.Ingredients.Count == 0 ||
                !product.IsDataComplete)
                return CompatibilityStatus.NeedsVerification;

            List<string> warnings =
                FindDietaryWarnings(product, user);

            if (warnings.Any(w =>
                !w.Contains("Balanced nutritional assessment")))
                return CompatibilityStatus.Incompatible;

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
