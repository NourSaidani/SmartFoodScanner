using SmartFoodScanner.Core.Models;

namespace SmartFoodScanner.Core.Data;

public static class SampleData
{
    public static List<Product> CreateProducts()
    {
        var products = new List<Product>
        {
            CreateProduct(
                "Chocolate Dark", "100001", "Chocolate",
                550, 7, null, 45, null, 0.2,
                new[]
                {
                    ("Cacao", false, false, "Plant"),
                    ("sucre", false, false, "Plant"),
                    ("lait", true, true, "Animal")
                }),
            CreateProduct(
                "Vegetable Soup", "100002", "Soup",
                80, 3, null, 5, null, 1.8,
                new[]
                {
                    ("Eau", false, false, "Unknown"),
                    ("carotte", false, false, "Plant"),
                    ("sel", false, false, "Unknown"),
                    ("céleri", true, false, "Plant")
                }),
            CreateProduct(
                "Protein Bar", "100003", "Snack",
                420, 20, null, 30, null, 0.4,
                new[]
                {
                    ("Arachides", true, false, "Plant"),
                    ("protéines de lait", true, true, "Animal"),
                    ("sucre", false, false, "Plant")
                }),
            CreateProduct(
                "Vegan Biscuit", "100004", "Biscuit",
                390, 6, null, 18, null, 0.6,
                new[]
                {
                    ("Farine de blé", true, false, "Plant"),
                    ("huile végétale", false, false, "Plant"),
                    ("sucre", false, false, "Plant")
                }),
            CreateProduct(
                "Fruit Juice", "100005", "Beverage",
                110, 1, null, 25, null, 0.1,
                new[]
                {
                    ("Eau", false, false, "Unknown"),
                    ("jus de fruits", false, false, "Plant"),
                    ("sucre", false, false, "Plant")
                })
        };

        return products;
    }

    public static List<UserProfile> CreateProfiles()
    {
        var vegetarian = CreateProfile(1, "Vegetarian Demo", "Vegetarian");
        vegetarian.IsVegetarian = true;
        vegetarian.DietaryRestrictions.Add("Vegetarian");
        vegetarian.Allergies.Add("peanuts");

        var vegan = CreateProfile(2, "Vegan Demo", "Vegan");
        vegan.IsVegan = true;
        vegan.IsVegetarian = true;
        vegan.DietaryRestrictions.Add("Vegan");
        vegan.Allergies.Add("milk");

        var glutenFree = CreateProfile(3, "Gluten-Free Demo", "GlutenFree");
        glutenFree.DietaryRestrictions.Add("GlutenFree");

        var lowSugar = CreateProfile(4, "Low-Sugar Demo", "LowSugar");
        lowSugar.DietaryRestrictions.Add("LowSugar");

        var balanced = CreateProfile(5, "Balanced Demo", "Balanced");
        balanced.DietaryRestrictions.Add("Balanced");

        return new List<UserProfile>
        {
            vegetarian, vegan, glutenFree, lowSugar, balanced
        };
    }

    private static UserProfile CreateProfile(int id, string name, string dietType)
    {
        return new UserProfile(name)
        {
            UserId = id,
            Age = 18,
            DietType = dietType,
            MaxSugar = 25,
            MaxSalt = 5
        };
    }

    private static Product CreateProduct(
        string name,
        string barcode,
        string category,
        double energyKcal,
        double proteins,
        double? carbs,
        double sugars,
        double? fats,
        double salt,
        (string Name, bool IsAllergen, bool IsAnimalOrigin, string OriginStatus)[] ingredients)
    {
        var product = new Product(name, "Not specified", barcode)
        {
            Category = category,
            EnergyKcal = energyKcal,
            Proteins = proteins,
            Carbs = carbs ?? 0,
            Sugars = sugars,
            Fats = fats ?? 0,
            Salt = salt,
            HasEnergyKcal = true,
            HasProteins = true,
            HasCarbs = carbs.HasValue,
            HasSugars = true,
            HasFats = fats.HasValue,
            HasSalt = true,
            IsNutritionDataComplete = carbs.HasValue && fats.HasValue,
            IsDataComplete = false
        };

        for (int index = 0; index < ingredients.Length; index++)
        {
            var item = ingredients[index];
            product.Ingredients.Add(new Ingredient(
                index + 1,
                item.Name,
                item.IsAllergen,
                item.IsAnimalOrigin,
                item.OriginStatus));
        }

        return product;
    }
}
