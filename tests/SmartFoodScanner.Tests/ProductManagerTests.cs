
using System;
using SmartFoodScanner.Core.Exceptions;
using SmartFoodScanner.Core.Models;
using SmartFoodScanner.Core.Services;
using Xunit;
using System.Linq;

namespace SmartFoodScanner.Tests
{
    public class ProductManagerTests
    {
        private readonly ProductManager _manager;

        public ProductManagerTests()
        {
            _manager = new ProductManager();
        }

        [Fact]
        public void AddProduct_EmptyName_ThrowsException()
        {
            Assert.Throws<ArgumentException>(
                () => new Product("", "Test Brand", "123456"));
        }

        [Fact]
        public void AddProduct_DuplicateBarcode_ThrowsException()
        {
            _manager.AddProduct(new Product("First", "Brand A", "123456"));

            Assert.Throws<ArgumentException>(() =>
                _manager.AddProduct(new Product("Second", "Brand B", "123456")));
        }

        [Fact]
        public void AddProduct_NegativeProvidedNutrition_ThrowsException()
        {
            var product = new Product("Invalid Food", "Brand", "111222")
            {
                EnergyKcal = -10,
                HasEnergyKcal = true
            };

            Assert.Throws<ArgumentException>(() => _manager.AddProduct(product));
        }

        [Fact]
        public void NutritionStatistics_IgnoreMissingValuesInsteadOfTreatingThemAsZero()
        {
            var incomplete = new Product("Incomplete", "Brand", "111111");
            _manager.AddProduct(incomplete);

            Assert.Empty(_manager.GetTopThreeSugaryProducts());
            Assert.Empty(_manager.GetProductsExceedingSugar(5));
            Assert.Null(_manager.GetProductWithLowestSalt());
            Assert.Null(_manager.GetAverageCalories());
        }

        [Fact]
        public void AddProduct_AssignsProductAndCertificationIdentifiers()
        {
            var product = new Product("Certified Food", "Brand", "777001");
            product.Certifications.Add(new Certification(
                "Organic", "Evidence reference", "Certification Body"));

            _manager.AddProduct(product);

            Assert.Equal(product.Id, product.Certifications[0].ProductId);
            Assert.Equal(1, product.Certifications[0].CertificationId);
        }

        [Fact]
        public void FindByNameAndBrand_AreCaseInsensitive()
        {
            _manager.AddProduct(new Product("Dark Chocolate", "Sweet Foods", "100001"));
            _manager.AddProduct(new Product("Vegetable Soup", "Fresh Foods", "100002"));

            Assert.Single(_manager.FindByName("dArK"));
            Assert.Single(_manager.FindByBrand("SWEET"));
        }

        [Fact]
        public void LinqStatistics_ReturnCorrectResultsForFiveRequiredProducts()
        {
            foreach (Product product in SmartFoodScanner.Core.Data.SampleData.CreateProducts())
                _manager.AddProduct(product);

            Assert.Equal(5, _manager.GetTotalProductCount());
            Assert.Equal(310, _manager.GetAverageCalories());
            Assert.Equal("Fruit Juice", _manager.GetProductWithLowestSalt()?.Name);
            Assert.Equal(
                new[] { "Chocolate Dark", "Protein Bar", "Fruit Juice" },
                _manager.GetTopThreeSugaryProducts().Select(p => p.Name).ToArray());
        }

        [Fact]
        public void GetByBarcodeOrThrow_UnknownBarcode_ThrowsProductNotFoundException()
        {
            Assert.Throws<ProductNotFoundException>(
                () => _manager.GetByBarcodeOrThrow("missing"));
        }

        [Fact]
        public void GetByBarcodeOrThrow_ExistingBarcode_ReturnsProduct()
        {
            var product = new Product("Oat Cereal", "Healthy Brand", "987654");
            _manager.AddProduct(product);

            var result = _manager.GetByBarcodeOrThrow("987654");

            Assert.Same(product, result);
        }
    }
}
