
using System;
using System.Collections.Generic;
using System.Linq;
using SmartFoodScanner.Core.Exceptions;
using SmartFoodScanner.Core.Models;

namespace SmartFoodScanner.Core.Services
{
    public class ProductManager
    {
        private readonly List<Product> _products;
        private readonly CompatibilityService _compatibilityService;
        private readonly NutritionService _nutritionService;

        public ProductManager()
        {
            _products = new List<Product>();
            _compatibilityService = new CompatibilityService();
            _nutritionService = new NutritionService();
        }

        // 1. Add a product and validate its barcode
        public void AddProduct(Product product)
        {
            ArgumentNullException.ThrowIfNull(product);

            if (string.IsNullOrWhiteSpace(product.Name) ||
                string.IsNullOrWhiteSpace(product.Brand) ||
                string.IsNullOrWhiteSpace(product.Barcode))
            {
                throw new ArgumentException(
                    "Product name, brand and barcode are required.");
            }

            product.Barcode = product.Barcode.Trim();

            ValidateNutritionValue(product.HasEnergyKcal, product.EnergyKcal, "EnergyKcal");
            ValidateNutritionValue(product.HasProteins, product.Proteins, "Proteins");
            ValidateNutritionValue(product.HasCarbs, product.Carbs, "Carbs");
            ValidateNutritionValue(product.HasSugars, product.Sugars, "Sugars");
            ValidateNutritionValue(product.HasFats, product.Fats, "Fats");
            ValidateNutritionValue(product.HasSalt, product.Salt, "Salt");

            product.IsNutritionDataComplete =
                product.HasEnergyKcal && product.HasProteins &&
                product.HasCarbs && product.HasSugars &&
                product.HasFats && product.HasSalt;
            product.IsDataComplete = product.IsNutritionDataComplete &&
                product.Ingredients != null && product.Ingredients.Count > 0;

            if (FindByBarcode(product.Barcode) != null)
            {
                throw new ArgumentException(
                    "A product with this barcode already exists.");
            }

            product.Id = _products.Count == 0
                ? 1
                : _products.Max(p => p.Id) + 1;

            if (product.Certifications != null)
            {
                for (int index = 0; index < product.Certifications.Count; index++)
                {
                    Certification certification = product.Certifications[index];
                    certification.ProductId = product.Id;
                    if (certification.CertificationId <= 0)
                        certification.CertificationId = index + 1;
                }
            }

            _products.Add(product);
        }

        private static void ValidateNutritionValue(
            bool isAvailable, double value, string fieldName)
        {
            if (isAvailable && (!double.IsFinite(value) || value < 0))
                throw new ArgumentException(
                    $"{fieldName} must be a finite, non-negative value when provided.");
        }

        // 2. Retrieve all products
        public IReadOnlyList<Product> GetAllProducts()
        {
            return _products.AsReadOnly();
        }

        // 3. Search by barcode
        public Product? FindByBarcode(string barcode)
        {
            if (string.IsNullOrWhiteSpace(barcode))
                return null;

            return _products.FirstOrDefault(p =>
                p.Barcode.Equals(
                    barcode.Trim(),
                    StringComparison.OrdinalIgnoreCase));
        }

        // Retrieve a product or throw a domain-specific exception.
        public Product GetByBarcodeOrThrow(string barcode)
        {
            Product? product = FindByBarcode(barcode);

            if (product == null)
                throw new ProductNotFoundException(
                    $"Product with barcode '{barcode}' was not found.");

            return product;
        }

        // 4. Search by name
        public List<Product> FindByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return new List<Product>();

            return _products
                .Where(p => p.Name.Contains(
                    name.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // 5. Search by brand
        public List<Product> FindByBrand(string brand)
        {
            if (string.IsNullOrWhiteSpace(brand))
                return new List<Product>();

            return _products
                .Where(p => p.Brand.Contains(
                    brand.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // 6. Find products exceeding a sugar limit
        public List<Product> GetProductsExceedingSugar(double maxSugar)
        {
            if (!double.IsFinite(maxSugar) || maxSugar < 0)
                throw new ArgumentException(
                    "Sugar limit must be a finite non-negative value.");

            return _products
                .Where(p => p.HasSugars && p.Sugars > maxSugar)
                .ToList();
        }

        // 7. Three products with the highest sugar
        public List<Product> GetTopThreeSugaryProducts()
        {
            return _products
                .Where(p => p.HasSugars)
                .OrderByDescending(p => p.Sugars)
                .Take(3)
                .ToList();
        }

        // 8. Product with the lowest salt
        public Product? GetProductWithLowestSalt()
        {
            return _products
                .Where(p => p.HasSalt)
                .OrderBy(p => p.Salt)
                .FirstOrDefault();
        }

        // 9. Average calories
        public double? GetAverageCalories()
        {
            List<Product> productsWithEnergy = _products
                .Where(p => p.HasEnergyKcal)
                .ToList();

            return productsWithEnergy.Count == 0
                ? null
                : productsWithEnergy.Average(p => p.EnergyKcal);
        }

        // 10. Total number of products
        public int GetTotalProductCount()
        {
            return _products.Count;
        }

        // 11. Analyze product compatibility
        public CompatibilityStatus CheckCompatibility(
            Product product, UserProfile user)
        {
            return _compatibilityService.AnalyzeProduct(product, user).Status;
        }

        public List<string> GetAllergenWarnings(Product product, UserProfile user)
        {
            return _compatibilityService.FindAllergenWarnings(product, user);
        }

        public List<string> GetDietaryWarnings(Product product, UserProfile user)
        {
            return _compatibilityService.FindDietaryWarnings(product, user);
        }

        public AnalysisResult AnalyzeProductDetailed(Product product, UserProfile user)
        {
            return _compatibilityService.AnalyzeProductDetailed(product, user);
        }

        // 12. Get nutritional grade
        public string GetNutritionGrade(Product product)
        {
            return _nutritionService.GetNutritionGrade(product);
        }

        // 13. Get nutritional assessment
        public string GetNutritionalAssessment(Product product)
        {
            return _nutritionService.GetNutritionalAssessment(product);
        }

        // 14. Generate complete product analysis report
        public List<string> GenerateProductReport(
            Product product, UserProfile user)
        {
            ArgumentNullException.ThrowIfNull(product);
            ArgumentNullException.ThrowIfNull(user);

            List<string> report = new List<string>();

            report.Add("========== PRODUCT ANALYSIS ==========");
            report.Add($"Product: {product.Name}");
            report.Add($"Brand: {product.Brand}");
            report.Add($"Barcode: {product.Barcode}");

            report.Add("");
            report.Add("----- DIETARY COMPATIBILITY -----");

            AnalysisResult analysis =
                _compatibilityService.AnalyzeProductDetailed(product, user);

            report.Add($"Compatibility: {analysis.Status}");
            foreach (string reason in analysis.Reasons)
                report.Add($"- {reason}");

            if (analysis.DetectedAllergens.Count > 0)
            {
                report.Add("Detected allergens:");
                foreach (string allergen in analysis.DetectedAllergens)
                    report.Add($"- {allergen}");
            }

            if (analysis.CriteriaNotSatisfied.Count > 0)
            {
                report.Add("Criteria not satisfied:");
                foreach (string criterion in analysis.CriteriaNotSatisfied)
                    report.Add($"- {criterion}");
            }

            if (analysis.MissingInformation.Count > 0)
            {
                report.Add("Missing information:");
                foreach (string missing in analysis.MissingInformation)
                    report.Add($"- {missing}");
            }

            report.Add("");
            report.Add("----- DATA COMPLETENESS -----");

            List<string> missingNutritionFields = new List<string>();
            if (!product.HasEnergyKcal) missingNutritionFields.Add("EnergyKcal");
            if (!product.HasProteins) missingNutritionFields.Add("Proteins");
            if (!product.HasCarbs) missingNutritionFields.Add("Carbs");
            if (!product.HasSugars) missingNutritionFields.Add("Sugars");
            if (!product.HasFats) missingNutritionFields.Add("Fats");
            if (!product.HasSalt) missingNutritionFields.Add("Salt");

            if (!product.IsNutritionDataComplete)
            {
                string missingFields = missingNutritionFields.Count > 0
                    ? string.Join(", ", missingNutritionFields)
                    : "One or more nutrition values must be verified.";
                report.Add($"- Missing verified nutrition fields: {missingFields}.");
            }

            if (product.Ingredients == null || product.Ingredients.Count == 0)
                report.Add("- Ingredient list is missing.");

            if (product.Certifications == null || product.Certifications.Count == 0)
            {
                report.Add("- No certification information provided.");
            }
            else
            {
                report.Add("Certification records:");
                foreach (Certification certification in product.Certifications)
                {
                    string verification = certification.Status switch
                    {
                        "Verified" => $"Verified on {certification.CheckedAt:yyyy-MM-dd}",
                        "IngredientFlagged" => "Ingredient flagged; not an official certification",
                        "NeedsVerification" => "Information needs verification",
                        _ => "Declared; not verified"
                    };
                    report.Add($"- {certification.Name} ({certification.IssuingOrganization}) — {verification}");
                }
            }

            if (product.IsNutritionDataComplete &&
                product.Ingredients != null && product.Ingredients.Count > 0)
                report.Add("- Nutrition and ingredient data are available.");

            List<string> allergenWarnings =
                _compatibilityService.FindAllergenWarnings(product, user);

            if (allergenWarnings.Count > 0)
            {
                report.Add("Allergen warnings:");

                foreach (string warning in allergenWarnings)
                    report.Add($"- {warning}");
            }

            List<string> dietaryWarnings =
                _compatibilityService.FindDietaryWarnings(product, user);

            foreach (string warning in dietaryWarnings)
                report.Add($"- {warning}");

            report.Add("");
            report.Add("----- NUTRITIONAL ANALYSIS -----");

            report.Add(
                $"Nutrition Grade: {_nutritionService.GetNutritionGrade(product)}");

            report.Add(
                $"Assessment: {_nutritionService.GetNutritionalAssessment(product)}");

            report.Add($"Calories: {(product.HasEnergyKcal ? $"{product.EnergyKcal} kcal" : "N/A")} / 100g");
            report.Add($"Protein: {(product.HasProteins ? $"{product.Proteins} g" : "N/A")} / 100g");
            report.Add($"Carbohydrates: {(product.HasCarbs ? $"{product.Carbs} g" : "N/A")} / 100g");
            report.Add($"Sugar: {(product.HasSugars ? $"{product.Sugars} g" : "N/A")} / 100g");
            report.Add($"Fat: {(product.HasFats ? $"{product.Fats} g" : "N/A")} / 100g");
            report.Add($"Salt: {(product.HasSalt ? $"{product.Salt} g" : "N/A")} / 100g");

            report.Add("");
            report.Add("----- RECOMMENDATIONS -----");

            foreach (string recommendation in
                _nutritionService.GenerateRecommendations(product))
            {
                report.Add($"- {recommendation}");
            }

            report.Add("======================================");

            return report;
        }
    }
}
