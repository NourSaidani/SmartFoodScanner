
using System;
using SmartFoodScanner.Core.Models;
using SmartFoodScanner.Core.Services;
using Xunit;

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
            // Arrange, Act & Assert
            Assert.Throws<ArgumentException>(
                () => new Product("", "Test Brand", "123456"));
        }
    }
}
