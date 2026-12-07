
using SmartFoodScanner.Core.Models;
using SmartFoodScanner.Core.Services;
using Xunit;

namespace SmartFoodScanner.Tests
{
    public class NutritionServiceTests
    {
        private readonly NutritionService _service;

        public NutritionServiceTests()
        {
            _service = new NutritionService();
        }

        private Product CreateProduct(
            double sugar = 2,
            double fat = 2,
            double protein = 12,
            double calories = 150)
        {
            Product product = new Product(
                "Test Product", "Test Brand", "123456");

            product.Sugar = sugar;
            product.Fat = fat;
            product.Protein = protein;
            product.Calories = calories;
            product.IsNutritionDataComplete = true;
            product.HasEnergyKcal = true;
            product.HasProteins = true;
            product.HasCarbs = true;
            product.HasSugars = true;
            product.HasFats = true;
            product.HasSalt = true;

            return product;
        }

        [Fact]
        public void EvaluateSugar_LowSugar_ReturnsLow()
        {
            Product product = CreateProduct(sugar: 3);

            Assert.Equal(
                NutritionLevel.Low,
                _service.EvaluateSugar(product));
        }

        [Fact]
        public void EvaluateSugar_HighSugar_ReturnsHigh()
        {
            Product product = CreateProduct(sugar: 25);

            Assert.Equal(
                NutritionLevel.High,
                _service.EvaluateSugar(product));
        }

        [Fact]
        public void EvaluateFat_HighFat_ReturnsHigh()
        {
            Product product = CreateProduct(fat: 20);

            Assert.Equal(
                NutritionLevel.High,
                _service.EvaluateFat(product));
        }

        [Fact]
        public void EvaluateProtein_HighProtein_ReturnsHigh()
        {
            Product product = CreateProduct(protein: 15);

            Assert.Equal(
                NutritionLevel.High,
                _service.EvaluateProtein(product));
        }

        [Fact]
        public void GetNutritionGrade_GoodProduct_ReturnsA()
        {
            Product product = CreateProduct();

            Assert.Equal(
                "A",
                _service.GetNutritionGrade(product));
        }

        [Fact]
        public void GetNutritionGrade_HighRiskProduct_ReturnsE()
        {
            Product product = CreateProduct(
                sugar: 30,
                fat: 25,
                calories: 500);

            Assert.Equal(
                "E",
                _service.GetNutritionGrade(product));
        }

        [Fact]
        public void GetNutritionGrade_MissingNutritionData_ReturnsNA()
        {
            Product product = CreateProduct();
            product.IsNutritionDataComplete = false;
            product.HasFats = false;

            Assert.Equal("N/A", _service.GetNutritionGrade(product));
            Assert.Contains("Insufficient data",
                _service.GetNutritionalAssessment(product));
        }

        [Fact]
        public void EvaluateSugar_MissingNutritionData_ReturnsUnknown()
        {
            Product product = CreateProduct();
            product.IsNutritionDataComplete = false;
            product.HasSugars = false;

            Assert.Equal(
                NutritionLevel.Unknown,
                _service.EvaluateSugar(product));
        }

        [Fact]
        public void GetNutritionGrade_NegativeValues_ReturnsNA()
        {
            Product product = CreateProduct(sugar: -1);

            Assert.Equal(
                "N/A",
                _service.GetNutritionGrade(product));
        }
    }
}
