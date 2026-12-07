
using SmartFoodScanner.Core.Models;
using SmartFoodScanner.Core.Services;
using Xunit;

namespace SmartFoodScanner.Tests
{
    public class ProductReportTests
    {
        [Fact]
        public void GenerateProductReport_ValidProduct_ContainsAnalysis()
        {
            // Arrange
            ProductManager manager = new ProductManager();

            Product product = new Product(
                "Oat Cereal", "Healthy Brand", "987654");

            product.Ingredients.Add(
                new Ingredient(
                    1,
                    "Oats",
                    false,
                    false,
                    "Plant-based"));

            product.Calories = 150;
            product.Protein = 12;
            product.Carbohydrates = 25;
            product.Sugar = 2;
            product.Fat = 2;
            product.IsNutritionDataComplete = true;
            product.IsDataComplete = true;
            product.HasEnergyKcal = true;
            product.HasProteins = true;
            product.HasCarbs = true;
            product.HasSugars = true;
            product.HasFats = true;
            product.HasSalt = true;

            UserProfile user = new UserProfile("Test User");

            // Act
            var report = manager.GenerateProductReport(product, user);

            // Assert
            Assert.Contains(report,
                line => line.Contains("Oat Cereal"));

            Assert.Contains(report,
                line => line.Contains("DIETARY COMPATIBILITY"));

            Assert.Contains(report,
                line => line.Contains("NUTRITIONAL ANALYSIS"));

            Assert.Contains(report,
                line => line.Contains("Nutrition Grade: A"));

            Assert.Contains(report,
                line => line.Contains("RECOMMENDATIONS"));
        }

        [Fact]
        public void GenerateProductReport_MissingData_ExplainsWhatMustBeVerified()
        {
            var manager = new ProductManager();
            var product = new Product("Unknown Snack", "Unknown Brand", "112233");
            var user = new UserProfile("Test User");

            var report = manager.GenerateProductReport(product, user);

            Assert.Contains(report, line => line.Contains("NeedsVerification"));
            Assert.Contains(report, line => line.Contains("Missing verified nutritional values"));
            Assert.Contains(report, line => line.Contains("Ingredient list is missing"));
            Assert.Contains(report, line => line.Contains("Nutrition Grade: N/A"));
        }

        [Fact]
        public void GenerateProductReport_AllergenProduct_ShowsWarning()
        {
            // Arrange
            ProductManager manager = new ProductManager();

            Product product = new Product(
                "Peanut Cookies", "Test Brand", "456789");

            product.Ingredients.Add(
                new Ingredient(
                    1,
                    "Peanuts",
                    true,
                    false,
                    "Plant-based"));

            UserProfile user = new UserProfile("Test User");
            user.Allergies.Add("peanuts");

            // Act
            var report = manager.GenerateProductReport(product, user);

            // Assert
            Assert.Contains(report,
                line => line.Contains("Incompatible"));

            Assert.Contains(report,
                line => line.Contains(
                    "Peanuts",
                    System.StringComparison.OrdinalIgnoreCase));
        }
    }
}
