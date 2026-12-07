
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
