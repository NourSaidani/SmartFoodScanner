using SmartFoodScanner.API;
using System;
using SmartFoodScanner.Core.Models;

namespace SmartFoodScanner.Tests;

public class JsonDataStoreTests
{
    [Fact]
    public void SaveList_ThenLoadList_PreservesProductAndIngredients()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"SmartFoodScanner-{Guid.NewGuid():N}");
        var filePath = Path.Combine(directory, "products.json");

        try
        {
            var product = new Product("Test Food", "Test Brand", "987654")
            {
                Category = "Snack",
                EnergyKcal = 250,
                Proteins = 8,
                Carbs = 30,
                Sugars = 12,
                Fats = 10,
                Salt = 0.5,
                IsDataComplete = true,
                IsNutritionDataComplete = true,
                HasEnergyKcal = true,
                HasProteins = true,
                HasCarbs = true,
                HasSugars = true,
                HasFats = true,
                HasSalt = true
            };
            product.Ingredients.Add(
                new Ingredient(1, "Oats", false, false, "Plant"));
            product.Certifications.Add(
                new Certification(
                    1, 0, "Organic", "Certification Body", "Verified",
                    "https://example.org/organic-certificate", DateTime.UtcNow));

            JsonDataStore.SaveList(filePath, new[] { product });
            var restored = JsonDataStore.LoadList<Product>(filePath);

            var saved = Assert.Single(restored);
            Assert.Equal(product.Name, saved.Name);
            Assert.Equal(product.Barcode, saved.Barcode);
            Assert.Equal(250, saved.EnergyKcal);
            Assert.Equal("Oats", Assert.Single(saved.Ingredients).Name);
            Assert.True(Assert.Single(saved.Certifications).IsVerified);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void SaveList_ThenLoadList_PreservesDietaryProfile()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"SmartFoodScanner-{Guid.NewGuid():N}");
        var filePath = Path.Combine(directory, "profiles.json");

        try
        {
            var profile = new UserProfile("Vegan Demo")
            {
                UserId = 4,
                Age = 21,
                DietType = "Vegan",
                IsVegan = true,
                IsVegetarian = true,
                MaxSugar = 10,
                MaxSalt = 2
            };
            profile.Allergies.Add("peanuts");
            profile.DietaryRestrictions.Add("Vegan");

            JsonDataStore.SaveList(filePath, new[] { profile });
            var restored = JsonDataStore.LoadList<UserProfile>(filePath);

            var saved = Assert.Single(restored);
            Assert.Equal(4, saved.UserId);
            Assert.Equal("Vegan Demo", saved.FullName);
            Assert.True(saved.IsVegan);
            Assert.Contains("peanuts", saved.Allergies);
            Assert.Contains("Vegan", saved.DietaryRestrictions);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void LoadList_WhenJsonIsMalformed_ThrowsWithoutReplacingFile()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"SmartFoodScanner-{Guid.NewGuid():N}");
        var filePath = Path.Combine(directory, "broken.json");
        Directory.CreateDirectory(directory);

        try
        {
            const string invalidJson = "{ this is not valid JSON";
            File.WriteAllText(filePath, invalidJson);

            Assert.Throws<InvalidDataException>(
                () => JsonDataStore.LoadList<Product>(filePath));
            Assert.Equal(invalidJson, File.ReadAllText(filePath));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void LoadList_WhenFileDoesNotExist_ReturnsEmptyList()
    {
        var filePath = Path.Combine(
            Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.json");

        Assert.Empty(JsonDataStore.LoadList<Product>(filePath));
    }
}
