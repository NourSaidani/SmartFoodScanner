using SmartFoodScanner.Core.Data;
using Xunit;

namespace SmartFoodScanner.Tests;

public class SampleDataTests
{
    [Fact]
    public void CreateProducts_ReturnsAllFiveRequiredProductsAndBarcodes()
    {
        var products = SampleData.CreateProducts();

        Assert.Equal(5, products.Count);
        Assert.Collection(products,
            product => { Assert.Equal("Chocolate Dark", product.Name); Assert.Equal("100001", product.Barcode); },
            product => { Assert.Equal("Vegetable Soup", product.Name); Assert.Equal("100002", product.Barcode); },
            product => { Assert.Equal("Protein Bar", product.Name); Assert.Equal("100003", product.Barcode); },
            product => { Assert.Equal("Vegan Biscuit", product.Name); Assert.Equal("100004", product.Barcode); },
            product => { Assert.Equal("Fruit Juice", product.Name); Assert.Equal("100005", product.Barcode); });
    }

    [Fact]
    public void CreateProducts_PreservesProvidedValuesAndMarksMissingFields()
    {
        var products = SampleData.CreateProducts();
        var chocolate = products[0];

        Assert.Equal(550, chocolate.EnergyKcal);
        Assert.Equal(7, chocolate.Proteins);
        Assert.Equal(45, chocolate.Sugars);
        Assert.Equal(0.2, chocolate.Salt);
        Assert.True(chocolate.HasEnergyKcal);
        Assert.True(chocolate.HasProteins);
        Assert.True(chocolate.HasSugars);
        Assert.True(chocolate.HasSalt);
        Assert.False(chocolate.HasCarbs);
        Assert.False(chocolate.HasFats);
        Assert.False(chocolate.IsNutritionDataComplete);
    }

    [Fact]
    public void CreateProfiles_ProvidesEveryRequiredDietType()
    {
        var profiles = SampleData.CreateProfiles();

        Assert.Contains(profiles, p => p.DietType == "Vegetarian");
        Assert.Contains(profiles, p => p.DietType == "Vegan");
        Assert.Contains(profiles, p => p.DietType == "GlutenFree");
        Assert.Contains(profiles, p => p.DietType == "LowSugar");
        Assert.Contains(profiles, p => p.DietType == "Balanced");
        Assert.Contains(profiles, p => p.DietType == "Vegetarian" && p.Allergies.Contains("peanuts"));
        Assert.Contains(profiles, p => p.DietType == "Vegan" && p.Allergies.Contains("milk"));
    }
}
