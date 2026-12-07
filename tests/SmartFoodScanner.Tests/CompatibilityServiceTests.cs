
using System;
using SmartFoodScanner.Core.Models;
using SmartFoodScanner.Core.Services;
using Xunit;

namespace SmartFoodScanner.Tests
{
    public class CompatibilityServiceTests
    {
        private readonly CompatibilityService _service;

        public CompatibilityServiceTests()
        {
            _service = new CompatibilityService();
        }

        private Product CreateProduct(string ingredientName)
        {
            Product product = new Product(
                "Test Product", "Test Brand", "123456");

            product.Ingredients.Add(
                new Ingredient(
                    1,
                    ingredientName,
                    false,
                    false,
                    "Plant"));
            product.IsNutritionDataComplete = true;
            product.IsDataComplete = true;
            product.HasEnergyKcal = true;
            product.HasProteins = true;
            product.HasCarbs = true;
            product.HasSugars = true;
            product.HasFats = true;
            product.HasSalt = true;

            return product;
        }

        [Fact]
        public void FindAllergenWarnings_MatchingAllergy_ReturnsWarning()
        {
            Product product = CreateProduct("Milk");
            UserProfile user = new UserProfile("Test User");

            user.Allergies.Add("milk");

            var warnings =
                _service.FindAllergenWarnings(product, user);

            Assert.Single(warnings);
        }

        [Fact]
        public void AnalyzeProduct_WithAllergen_ReturnsIncompatible()
        {
            Product product = CreateProduct("Peanuts");
            UserProfile user = new UserProfile("Test User");

            user.Allergies.Add("peanuts");

            Assert.Equal(
                CompatibilityStatus.Incompatible,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_VeganWithMilk_ReturnsIncompatible()
        {
            Product product = CreateProduct("Milk");
            UserProfile user = new UserProfile("Test User");

            user.IsVegan = true;

            Assert.Equal(
                CompatibilityStatus.Incompatible,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_AllergenStillTakesPriorityWhenNutritionIsMissing()
        {
            Product product = CreateProduct("Peanuts");
            product.IsNutritionDataComplete = false;
            product.IsDataComplete = false;
            UserProfile user = new UserProfile("Test User");
            user.Allergies.Add("peanuts");

            Assert.Equal(
                CompatibilityStatus.Incompatible,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_VeganWithFrenchMilkIngredient_ReturnsIncompatible()
        {
            Product product = CreateProduct("protéines de lait");
            product.Ingredients[0].IsAnimalOrigin = true;
            product.IsNutritionDataComplete = false;
            product.IsDataComplete = false;
            UserProfile user = new UserProfile("Test User") { IsVegan = true };

            Assert.Equal(
                CompatibilityStatus.Incompatible,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void FindAllergenWarnings_EnglishAllergyMatchesFrenchIngredient()
        {
            Product product = CreateProduct("Arachides");
            UserProfile user = new UserProfile("Test User");
            user.Allergies.Add("peanuts");

            Assert.Single(_service.FindAllergenWarnings(product, user));
        }

        [Fact]
        public void AnalyzeProduct_VegetarianWithMeat_ReturnsIncompatible()
        {
            Product product = CreateProduct("Beef");
            UserProfile user = new UserProfile("Test User");

            user.IsVegetarian = true;

            Assert.Equal(
                CompatibilityStatus.Incompatible,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_VeganDoesNotFlagEggplantAsEgg()
        {
            Product product = CreateProduct("Eggplant");
            UserProfile user = new UserProfile("Test User") { IsVegan = true };

            Assert.Equal(CompatibilityStatus.Compatible,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_GlutenFreeDoesNotFlagBuckwheatAsWheat()
        {
            Product product = CreateProduct("Buckwheat");
            UserProfile user = new UserProfile("Test User");
            user.DietaryRestrictions.Add("GlutenFree");

            Assert.Equal(CompatibilityStatus.Compatible,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_NoIngredients_ReturnsNeedsVerification()
        {
            Product product = new Product(
                "Unknown Product", "Test Brand", "123456");

            UserProfile user = new UserProfile("Test User");

            Assert.Equal(
                CompatibilityStatus.NeedsVerification,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_MissingNutritionData_ReturnsNeedsVerification()
        {
            Product product = CreateProduct("Rice");
            product.IsNutritionDataComplete = false;
            product.IsDataComplete = false;

            UserProfile user = new UserProfile("Test User");

            Assert.Equal(
                CompatibilityStatus.NeedsVerification,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_SuitableProduct_ReturnsCompatible()
        {
            Product product = CreateProduct("Rice");
            UserProfile user = new UserProfile("Test User");

            Assert.Equal(
                CompatibilityStatus.Compatible,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_GlutenFreeWithWheat_ReturnsIncompatible()
        {
            Product product = CreateProduct("Wheat flour");
            UserProfile user = new UserProfile("Test User");

            user.DietaryRestrictions.Add("GlutenFree");

            Assert.Equal(
                CompatibilityStatus.Incompatible,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_LowSugarWithHighSugar_ReturnsIncompatible()
        {
            Product product = CreateProduct("Rice");
            product.Sugar = 10;

            UserProfile user = new UserProfile("Test User");
            user.DietaryRestrictions.Add("LowSugar");

            Assert.Equal(
                CompatibilityStatus.Incompatible,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_BalancedRestriction_WithCompleteData_ReturnsCompatible()
        {
            Product product = CreateProduct("Rice");
            UserProfile user = new UserProfile("Test User");

            user.DietaryRestrictions.Add("Balanced");

            Assert.Equal(
                CompatibilityStatus.Compatible,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_BalancedRestriction_WithMissingNutrition_ReturnsNeedsVerification()
        {
            Product product = CreateProduct("Rice");
            product.HasSalt = false;
            product.IsNutritionDataComplete = false;
            product.IsDataComplete = false;
            UserProfile user = new UserProfile("Test User");
            user.DietaryRestrictions.Add("Balanced");

            Assert.Equal(
                CompatibilityStatus.NeedsVerification,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_ExceedingProfileSugarLimit_ReturnsIncompatible()
        {
            Product product = CreateProduct("Rice");
            product.Sugar = 12;

            UserProfile user = new UserProfile("Test User")
            {
                MaxSugar = 10
            };

            Assert.Equal(
                CompatibilityStatus.Incompatible,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_ExceedingProfileSaltLimit_ReturnsIncompatible()
        {
            Product product = CreateProduct("Rice");
            product.Salt = 2;

            UserProfile user = new UserProfile("Test User")
            {
                MaxSalt = 1
            };

            Assert.Equal(
                CompatibilityStatus.Incompatible,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void FindAllergenWarnings_NoMatchingAllergy_ReturnsEmptyList()
        {
            Product product = CreateProduct("Rice");
            UserProfile user = new UserProfile("Test User");

            user.Allergies.Add("peanuts");

            var warnings =
                _service.FindAllergenWarnings(product, user);

            Assert.Empty(warnings);
        }

        [Fact]
        public void AnalyzeProductDetailed_ReturnsAllRequiredExplainabilitySections()
        {
            Product product = CreateProduct("Milk");
            product.HasCarbs = false;
            product.IsNutritionDataComplete = false;
            product.IsDataComplete = false;
            product.TraceAllergens.Add("Peanuts");

            UserProfile user = new UserProfile("Test User");
            user.Allergies.Add("milk");
            user.Allergies.Add("peanuts");

            var result = _service.AnalyzeProduct(product, user);

            Assert.Equal(CompatibilityStatus.Incompatible, result.Status);
            Assert.Equal(2, result.DetectedAllergens.Count);
            Assert.NotEmpty(result.Reasons);
            Assert.NotEmpty(result.MissingInformation);
            Assert.Contains(result.MissingInformation,
                item => item.Contains("Carbohydrates"));
        }

        [Fact]
        public void AnalyzeProductDetailed_UnknownIngredientsAndNutrition_ReturnsNeedsVerification()
        {
            Product product = new Product("Unknown", "Brand", "000000");
            UserProfile user = new UserProfile("Test User");

            var result = _service.AnalyzeProductDetailed(product, user);

            Assert.Equal(CompatibilityStatus.NeedsVerification, result.Status);
            Assert.Contains(result.MissingInformation,
                item => item.Contains("ingredient list"));
            Assert.Contains(result.MissingInformation,
                item => item.Contains("Sugar"));
        }

        [Fact]
        public void AnalyzeProduct_TraceAllergen_ReturnsIncompatible()
        {
            Product product = CreateProduct("Rice");
            product.TraceAllergens.Add("Peanuts");
            UserProfile user = new UserProfile("Test User");
            user.Allergies.Add("peanuts");

            Assert.Equal(
                CompatibilityStatus.Incompatible,
                _service.AnalyzeProduct(product, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_NullProduct_ThrowsArgumentNullException()
        {
            UserProfile user = new UserProfile("Test User");

            Assert.Throws<ArgumentNullException>(
                () => _service.AnalyzeProduct(null!, user).Status);
        }

        [Fact]
        public void AnalyzeProduct_NullUser_ThrowsArgumentNullException()
        {
            Product product = CreateProduct("Rice");

            Assert.Throws<ArgumentNullException>(
                () => _service.AnalyzeProduct(product, null!).Status);
        }
    }
}
