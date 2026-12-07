
using System;
using System.Collections.Generic;
using System.Linq;
using SmartFoodScanner.Core.Data;
using SmartFoodScanner.Core.Exceptions;
using SmartFoodScanner.Core.Models;
using SmartFoodScanner.Core.Services;

namespace SmartFoodScanner.ConsoleApp
{
    internal class Program
    {
        private static readonly ProductManager manager = CreateManager();
        private static readonly List<UserProfile> profiles = SampleData.CreateProfiles();

        private static ProductManager CreateManager()
        {
            var productManager = new ProductManager();
            foreach (Product product in SampleData.CreateProducts())
                productManager.AddProduct(product);

            return productManager;
        }

        static void Main(string[] args)
        {
            bool running = true;

            while (running)
            {
                Console.Clear();
                Console.WriteLine("================================");
                Console.WriteLine("       SMART FOOD SCANNER");
                Console.WriteLine("================================");
                Console.WriteLine("1. Ajouter un produit");
                Console.WriteLine("2. Afficher tous les produits");
                Console.WriteLine("3. Rechercher par code-barres");
                Console.WriteLine("4. Rechercher par nom");
                Console.WriteLine("5. Analyser selon un profil alimentaire");
                Console.WriteLine("6. Afficher les produits incompatibles");
                Console.WriteLine("7. Afficher les statistiques nutritionnelles");
                Console.WriteLine("8. Comparer deux produits");
                Console.WriteLine("9. Quitter");
                Console.WriteLine("================================");
                Console.Write("Choose an option: ");

                try
                {
                    switch (Console.ReadLine())
                    {
                        case "1": AddProduct(); break;
                        case "2": DisplayProducts(); break;
                        case "3": SearchByBarcode(); break;
                        case "4": SearchByName(); break;
                        case "5": AnalyzeProduct(); break;
                        case "6": DisplayIncompatibleProducts(); break;
                        case "7": StatisticsMenu(); break;
                        case "8": CompareProducts(); break;
                        case "9":
                        case "0":
                            running = false;
                            Console.WriteLine("Thank you for using SmartFoodScanner!");
                            break;
                        default:
                            Console.WriteLine("Invalid option.");
                            Pause();
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Operation failed: {ex.Message}");
                    Pause();
                }
                finally
                {
                    // Keep the main menu loop stable after every operation.
                    if (running)
                        Console.WriteLine("Returning to the main menu...");
                }
            }
        }

        // PRODUCT MANAGEMENT
        static void ProductMenu()
        {
            bool back = false;

            while (!back)
            {
                Console.Clear();
                Console.WriteLine("===== PRODUCT MANAGEMENT =====");
                Console.WriteLine("1. Add Product");
                Console.WriteLine("2. Display All Products");
                Console.WriteLine("3. Search Product by Barcode");
                Console.WriteLine("4. Search Product by Name");
                Console.WriteLine("0. Back");
                Console.Write("Choose: ");

                switch (Console.ReadLine())
                {
                    case "1":
                        AddProduct();
                        break;
                    case "2":
                        DisplayProducts();
                        break;
                    case "3":
                        SearchByBarcode();
                        break;
                    case "4":
                        SearchByName();
                        break;
                    case "0":
                        back = true;
                        break;
                    default:
                        Console.WriteLine("Invalid option.");
                        Pause();
                        break;
                }
            }
        }

        static void AddProduct()
        {
            Console.Clear();
            Console.WriteLine("===== ADD NEW PRODUCT =====");

            string name = ReadRequired("Product name: ");
            string brand = ReadRequired("Brand: ");
            string barcode = ReadRequired("Barcode: ");

            try
            {
                Product product = new Product(name, brand, barcode);

                product.Category = ReadRequired("Category: ");

                Console.WriteLine("\nEnter verified nutrition values per 100g; press Enter to leave a value unavailable.");
                double? energy = ReadOptionalDouble("Energy (kcal): ");
                double? proteins = ReadOptionalDouble("Proteins (g): ");
                double? carbs = ReadOptionalDouble("Carbohydrates (g): ");
                double? sugars = ReadOptionalDouble("Sugars (g): ");
                double? fats = ReadOptionalDouble("Fats (g): ");
                double? salt = ReadOptionalDouble("Salt (g): ");

                product.EnergyKcal = energy ?? 0;
                product.Proteins = proteins ?? 0;
                product.Carbs = carbs ?? 0;
                product.Sugars = sugars ?? 0;
                product.Fats = fats ?? 0;
                product.Salt = salt ?? 0;
                product.HasEnergyKcal = energy.HasValue;
                product.HasProteins = proteins.HasValue;
                product.HasCarbs = carbs.HasValue;
                product.HasSugars = sugars.HasValue;
                product.HasFats = fats.HasValue;
                product.HasSalt = salt.HasValue;
                product.IsNutritionDataComplete =
                    energy.HasValue && proteins.HasValue && carbs.HasValue &&
                    sugars.HasValue && fats.HasValue && salt.HasValue;

                int count = ReadInt("Number of ingredients: ", 0);
                if (count == 0)
                    Console.WriteLine("Warning: ingredient list is empty. The product will require verification.");

                for (int i = 0; i < count; i++)
                {
                    Console.WriteLine($"\n--- Ingredient {i + 1} ---");

                    string ingredientName =
                        ReadRequired("Ingredient name: ");

                    bool allergen = ReadYesNo("Is it an allergen? (y/n): ");
                    bool animalOrigin = ReadYesNo("Is it of animal origin? (y/n): ");

                    string origin;

                    do
                    {
                        origin = ReadRequired(
                            "Origin (Animal, Plant, Unknown): ");

                        if (!origin.Equals("Animal", StringComparison.OrdinalIgnoreCase)
                            && !origin.Equals("Plant", StringComparison.OrdinalIgnoreCase)
                            && !origin.Equals("Unknown", StringComparison.OrdinalIgnoreCase))
                        {
                            Console.WriteLine("Invalid origin.");
                        }
                    }
                    while (!origin.Equals("Animal", StringComparison.OrdinalIgnoreCase)
                        && !origin.Equals("Plant", StringComparison.OrdinalIgnoreCase)
                        && !origin.Equals("Unknown", StringComparison.OrdinalIgnoreCase));

                    origin = origin.ToLowerInvariant() switch
                    {
                        "animal" => "Animal",
                        "plant" => "Plant",
                        _ => "Unknown"
                    };

                    product.Ingredients.Add(
                        new Ingredient(i + 1, ingredientName,
                            allergen, animalOrigin, origin));
                }

                int traceCount = ReadInt("Number of possible trace allergens: ", 0);
                for (int i = 0; i < traceCount; i++)
                    product.TraceAllergens.Add(
                        ReadRequired($"Trace allergen {i + 1}: "));

                int certificationCount =
                    ReadInt("Number of certifications: ", 0);

                for (int i = 0; i < certificationCount; i++)
                {
                    Console.WriteLine($"\n--- Certification {i + 1} ---");
                    string certificationName = ReadRequired("Certification type: ");
                    string issuer = ReadRequired("Issuing organization: ");
                    string status = ReadRequired(
                        "Status (Verified, Declared, NeedsVerification, IngredientFlagged): ");
                    string evidenceUrl = ReadRequired(
                        "Evidence URL/reference (enter NONE if unavailable): ");
                    if (evidenceUrl.Equals("NONE", StringComparison.OrdinalIgnoreCase))
                        evidenceUrl = string.Empty;

                    DateTime? checkedAt = null;
                    if (status.Equals("Verified", StringComparison.OrdinalIgnoreCase))
                    {
                        string dateInput = ReadRequired("Checked date (yyyy-MM-dd): ");
                        if (!DateTime.TryParse(dateInput, out DateTime parsedDate))
                            throw new ArgumentException("The certification checked date is invalid.");
                        checkedAt = parsedDate;
                    }

                    product.Certifications.Add(new Certification(
                        i + 1, 0, certificationName, issuer, status,
                        evidenceUrl, checkedAt));
                }

                product.IsDataComplete = product.IsNutritionDataComplete && count > 0;
                manager.AddProduct(product);
                foreach (Certification certification in product.Certifications)
                    certification.ProductId = product.Id;

                Console.WriteLine("\nProduct added successfully!");
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"\nInvalid product: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nUnable to add product: {ex.Message}");
            }
            finally
            {
                Pause();
            }
        }

        static void DisplayProducts()
        {
            Console.Clear();
            Console.WriteLine("===== ALL PRODUCTS =====");

            var products = manager.GetAllProducts();

            if (products.Count == 0)
            {
                Console.WriteLine("No products available.");
            }
            else
            {
                foreach (var product in products)
                {
                    Console.WriteLine(
                        $"{product.Name} | {product.Brand} | Barcode: {product.Barcode}");
                }
            }

            Pause();
        }

        static void SearchByBarcode()
        {
            try
            {
                string barcode = ReadRequired("Enter barcode: ");
                Product product = manager.GetByBarcodeOrThrow(barcode);
                DisplayProductDetails(product);
            }
            catch (ProductNotFoundException ex)
            {
                Console.WriteLine(ex.Message);
            }
            finally
            {
                Pause();
            }
        }

        static void SearchByName()
        {
            try
            {
                string name = ReadRequired("Enter product name: ");
                var results = manager.FindByName(name);

                if (results.Count == 0)
                    Console.WriteLine("No matching products found.");

                foreach (var product in results)
                    DisplayProductDetails(product);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Search failed: {ex.Message}");
            }
            finally
            {
                Pause();
            }
        }

        static void DisplayProductDetails(Product product)
        {
            Console.WriteLine("\n===== PRODUCT DETAILS =====");
            Console.WriteLine($"Name: {product.Name}");
            Console.WriteLine($"Brand: {product.Brand}");
            Console.WriteLine($"Barcode: {product.Barcode}");
            Console.WriteLine($"Category: {product.Category}");
            Console.WriteLine($"Energy: {(product.HasEnergyKcal ? product.EnergyKcal + " kcal" : "Not provided")}");
            Console.WriteLine($"Proteins: {(product.HasProteins ? product.Proteins + " g" : "Not provided")}");
            Console.WriteLine($"Carbohydrates: {(product.HasCarbs ? product.Carbs + " g" : "Not provided")}");
            Console.WriteLine($"Sugars: {(product.HasSugars ? product.Sugars + " g" : "Not provided")}");
            Console.WriteLine($"Fats: {(product.HasFats ? product.Fats + " g" : "Not provided")}");
            Console.WriteLine($"Salt: {(product.HasSalt ? product.Salt + " g" : "Not provided")}");
            Console.WriteLine($"Ingredients: {product.Ingredients.Count}");

            foreach (var ingredient in product.Ingredients ?? new List<Ingredient>())
                Console.WriteLine($"- {ingredient.Name}");

            if (product.TraceAllergens.Count > 0)
            {
                Console.WriteLine("Possible traces:");
                foreach (string trace in product.TraceAllergens)
                    Console.WriteLine($"- May contain {trace}");
            }

            Console.WriteLine("Certification information:");
            if (product.Certifications.Count == 0)
                Console.WriteLine("- No certification records supplied.");
            else
            {
                foreach (Certification certification in product.Certifications)
                    Console.WriteLine($"- {certification.Type} | {certification.Issuer} | {certification.Status} | Evidence: {(string.IsNullOrWhiteSpace(certification.EvidenceUrl) ? "Not supplied" : certification.EvidenceUrl)}");
            }
            Console.WriteLine("Note: Ingredient analysis is not official proof of Halal certification.");
        }

        // DIETARY PROFILE MANAGEMENT
        static void ProfileMenu()
        {
            bool back = false;

            while (!back)
            {
                Console.Clear();
                Console.WriteLine("===== DIETARY PROFILES =====");
                Console.WriteLine("1. Create Profile");
                Console.WriteLine("2. Display Profiles");
                Console.WriteLine("0. Back");
                Console.Write("Choose: ");

                switch (Console.ReadLine())
                {
                    case "1":
                        CreateProfile();
                        break;
                    case "2":
                        DisplayProfiles();
                        break;
                    case "0":
                        back = true;
                        break;
                    default:
                        Console.WriteLine("Invalid option.");
                        Pause();
                        break;
                }
            }
        }

        static void CreateProfile()
        {
            Console.Clear();
            Console.WriteLine("===== CREATE DIETARY PROFILE =====");

            string name = ReadRequired("Full name: ");

            UserProfile profile = new UserProfile(name);

            profile.UserId = profiles.Count + 1;
            profile.Age = ReadInt("Age: ", 1);

            Console.WriteLine("Diet type:");
            Console.WriteLine("1. Balanced");
            Console.WriteLine("2. Vegetarian");
            Console.WriteLine("3. Vegan");
            Console.WriteLine("4. GlutenFree");
            Console.WriteLine("5. LowSugar");
            Console.WriteLine("6. Other");

            switch (ReadInt("Choose: ", 1, 6))
            {
                case 1:
                    profile.DietType = "Balanced";
                    profile.DietaryRestrictions.Add("Balanced");
                    break;
                case 2:
                    profile.DietType = "Vegetarian";
                    profile.IsVegetarian = true;
                    profile.DietaryRestrictions.Add("Vegetarian");
                    break;
                case 3:
                    profile.DietType = "Vegan";
                    profile.IsVegan = true;
                    profile.IsVegetarian = true;
                    profile.DietaryRestrictions.Add("Vegan");
                    break;
                case 4:
                    profile.DietType = "GlutenFree";
                    profile.DietaryRestrictions.Add("GlutenFree");
                    break;
                case 5:
                    profile.DietType = "LowSugar";
                    profile.DietaryRestrictions.Add("LowSugar");
                    break;
                case 6:
                    profile.DietType = ReadRequired("Specify diet type: ");
                    break;
            }

            profile.MaxSugar = ReadDouble("Maximum sugar (g): ");
            profile.MaxSalt = ReadDouble("Maximum salt (g): ");

            int allergyCount = ReadInt("Number of allergies: ", 0);

            for (int i = 0; i < allergyCount; i++)
                profile.Allergies.Add(ReadRequired($"Allergy {i + 1}: "));

            int restrictionCount =
                ReadInt("Number of dietary restrictions: ", 0);

            for (int i = 0; i < restrictionCount; i++)
                profile.DietaryRestrictions.Add(
                    ReadRequired($"Restriction {i + 1}: "));

            profiles.Add(profile);

            Console.WriteLine("\nProfile created successfully!");
            Pause();
        }

        static void DisplayProfiles()
        {
            Console.WriteLine("\n===== REGISTERED PROFILES =====");

            if (profiles.Count == 0)
            {
                Console.WriteLine("No profiles available.");
            }

            foreach (var profile in profiles)
            {
                Console.WriteLine(
                    $"ID: {profile.UserId} | Name: {profile.FullName} | Diet: {profile.DietType}");
                Console.WriteLine($"Allergies: {string.Join(", ", profile.Allergies)}");
            }

            Pause();
        }

        // FOOD PRODUCT ANALYSIS
        static void AnalyzeProduct()
        {
            Console.Clear();
            Console.WriteLine("===== FOOD PRODUCT ANALYSIS =====");

            if (manager.GetTotalProductCount() == 0)
            {
                Console.WriteLine("Please add products first.");
                Pause();
                return;
            }

            string barcode = ReadRequired("Enter product barcode: ");
            var product = manager.FindByBarcode(barcode);

            if (product == null)
            {
                Console.WriteLine("Product not found.");
                Pause();
                return;
            }

            Console.WriteLine("\n===== NUTRITIONAL ANALYSIS =====");
            Console.WriteLine($"Product: {product.Name}");
            Console.WriteLine($"Nutrition grade: {manager.GetNutritionGrade(product)}");
            Console.WriteLine(manager.GetNutritionalAssessment(product));

            if (profiles.Count == 0)
            {
                Console.WriteLine("\nNo dietary profiles registered.");
                Pause();
                return;
            }

            Console.WriteLine("\nSelect a dietary profile:");

            for (int i = 0; i < profiles.Count; i++)
                Console.WriteLine($"{i + 1}. {profiles[i].FullName}");

            int choice = ReadInt("Profile number: ", 1, profiles.Count);
            UserProfile selectedProfile = profiles[choice - 1];

            var compatibility =
                manager.CheckCompatibility(product, selectedProfile);

            Console.WriteLine("\n===== COMPATIBILITY RESULT =====");
            Console.WriteLine($"User: {selectedProfile.FullName}");
            Console.WriteLine($"Compatibility: {compatibility}");

            Console.WriteLine("\n===== COMPLETE PRODUCT REPORT =====");

            List<string> report =
                manager.GenerateProductReport(product, selectedProfile);

            foreach (string line in report)
                Console.WriteLine(line);

            Pause();
        }

        // DISPLAY PRODUCTS INCOMPATIBLE WITH A SELECTED PROFILE
        static void DisplayIncompatibleProducts()
        {
            Console.Clear();
            Console.WriteLine("===== INCOMPATIBLE PRODUCTS =====");

            if (profiles.Count == 0 || manager.GetTotalProductCount() == 0)
            {
                Console.WriteLine("Products and dietary profiles are required.");
                Pause();
                return;
            }

            for (int i = 0; i < profiles.Count; i++)
                Console.WriteLine($"{i + 1}. {profiles[i].FullName} ({profiles[i].DietType})");

            int choice = ReadInt("Select profile: ", 1, profiles.Count);
            UserProfile selectedProfile = profiles[choice - 1];

            var incompatibleProducts = manager.GetAllProducts()
                .Where(product => manager.CheckCompatibility(product, selectedProfile)
                    == CompatibilityStatus.Incompatible)
                .ToList();

            Console.WriteLine($"\nProducts incompatible with {selectedProfile.FullName}:");

            if (incompatibleProducts.Count == 0)
            {
                Console.WriteLine("No confirmed incompatible products found.");
            }
            else
            {
                foreach (var product in incompatibleProducts)
                {
                    Console.WriteLine($"- {product.Name} ({product.Barcode})");
                    foreach (string line in manager.GenerateProductReport(product, selectedProfile)
                        .Where(line => line.Contains("warning", StringComparison.OrdinalIgnoreCase) ||
                                       line.Contains("may not", StringComparison.OrdinalIgnoreCase) ||
                                       line.Contains("exceeds", StringComparison.OrdinalIgnoreCase)))
                        Console.WriteLine($"  {line}");
                }
            }

            Pause();
        }

        // STATISTICS AND REPORTS
        static void StatisticsMenu()
        {
            Console.Clear();
            Console.WriteLine("===== STATISTICS AND REPORTS =====");

            Console.WriteLine(
                $"Total products: {manager.GetTotalProductCount()}");

            Console.WriteLine(
                $"Total dietary profiles: {profiles.Count}");

            if (manager.GetTotalProductCount() > 0)
            {
                double? averageCalories = manager.GetAverageCalories();
                Console.WriteLine(
                    $"Average calories: {(averageCalories.HasValue ? averageCalories.Value.ToString("F2") + " kcal" : "N/A")}");

                var lowestSalt = manager.GetProductWithLowestSalt();

                if (lowestSalt != null)
                    Console.WriteLine(
                        $"Lowest salt product: {lowestSalt.Name} ({lowestSalt.Salt} g)");

                Console.WriteLine("\nTop three sugary products:");

                var topThree = manager.GetTopThreeSugaryProducts();

                foreach (var product in topThree)
                    Console.WriteLine(
                        $"{product.Name}: {product.Sugars} g sugar");

                Console.WriteLine("\nProducts exceeding 25g sugar:");

                var highSugar = manager.GetProductsExceedingSugar(25);

                foreach (var product in highSugar)
                    Console.WriteLine(
                        $"{product.Name}: {product.Sugars} g");
            }

            Pause();
        }

        // PRODUCT COMPARISON
        static void CompareProducts()
        {
            Console.Clear();
            Console.WriteLine("===== COMPARE TWO PRODUCTS =====");

            if (manager.GetTotalProductCount() < 2)
            {
                Console.WriteLine("At least two products are required.");
                Pause();
                return;
            }

            string firstBarcode = ReadRequired("First product barcode: ");
            string secondBarcode = ReadRequired("Second product barcode: ");

            var first = manager.FindByBarcode(firstBarcode);
            var second = manager.FindByBarcode(secondBarcode);

            if (first == null || second == null)
            {
                Console.WriteLine("Both products must exist in the product library.");
                Pause();
                return;
            }

            if (string.Equals(first.Barcode, second.Barcode,
                StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Choose two different products.");
                Pause();
                return;
            }

            Console.WriteLine($"\n{first.Name} vs {second.Name}");

            Console.WriteLine("Nutritional comparison per 100g:");
            PrintMetricDifference("Calories (kcal)", first.HasEnergyKcal, second.HasEnergyKcal, first.EnergyKcal, second.EnergyKcal);
            PrintMetricDifference("Proteins (g)", first.HasProteins, second.HasProteins, first.Proteins, second.Proteins);
            PrintMetricDifference("Sugar (g)", first.HasSugars, second.HasSugars, first.Sugars, second.Sugars);
            PrintMetricDifference("Salt (g)", first.HasSalt, second.HasSalt, first.Salt, second.Salt);
            PrintMetricDifference("Carbohydrates (g)", first.HasCarbs, second.HasCarbs, first.Carbs, second.Carbs);
            PrintMetricDifference("Fats (g)", first.HasFats, second.HasFats, first.Fats, second.Fats);
            Console.WriteLine($"Nutrition grades: {manager.GetNutritionGrade(first)} vs {manager.GetNutritionGrade(second)}");

            var firstOnlyIngredients = first.Ingredients
                .Where(item => !second.Ingredients.Any(other =>
                    string.Equals(item.Name, other.Name, StringComparison.OrdinalIgnoreCase)))
                .Select(item => item.Name)
                .ToList();

            Console.WriteLine("\nIngredients found only in the first product:");
            Console.WriteLine(firstOnlyIngredients.Count == 0
                ? "None"
                : string.Join(", ", firstOnlyIngredients));

            Pause();
        }

        static void PrintMetricDifference(
            string label, bool firstAvailable, bool secondAvailable,
            double firstValue, double secondValue)
        {
            if (!firstAvailable || !secondAvailable)
            {
                Console.WriteLine($"{label}: N/A (verified data missing)");
                return;
            }

            Console.WriteLine(
                $"{label}: {firstValue} vs {secondValue} | Difference: {Math.Abs(firstValue - secondValue)}");
        }

        // INPUT VALIDATION
        static string ReadRequired(string message)
        {
            string value;

            do
            {
                Console.Write(message);
                value = (Console.ReadLine() ?? "").Trim();

                if (string.IsNullOrWhiteSpace(value))
                    Console.WriteLine("This field cannot be empty.");

            } while (string.IsNullOrWhiteSpace(value));

            return value;
        }

        static bool ReadYesNo(string message)
        {
            while (true)
            {
                Console.Write(message);
                string answer = (Console.ReadLine() ?? "").Trim();

                if (answer.Equals("y", StringComparison.OrdinalIgnoreCase))
                    return true;

                if (answer.Equals("n", StringComparison.OrdinalIgnoreCase))
                    return false;

                Console.WriteLine("Please enter y or n.");
            }
        }

        static int ReadInt(string message, int minimum, int maximum = int.MaxValue)
        {
            int value;

            while (true)
            {
                Console.Write(message);

                if (int.TryParse(Console.ReadLine(), out value)
                    && value >= minimum && value <= maximum)
                    return value;

                Console.WriteLine("Please enter a valid number.");
            }
        }

        static double? ReadOptionalDouble(string message)
        {
            while (true)
            {
                Console.Write(message);
                string input = (Console.ReadLine() ?? "").Trim();

                if (input.Length == 0)
                    return null;

                if (double.TryParse(input, out double value) &&
                    value >= 0 && double.IsFinite(value))
                    return value;

                Console.WriteLine("Enter a valid non-negative number or press Enter to skip.");
            }
        }

        static double ReadDouble(string message)
        {
            double value;

            while (true)
            {
                Console.Write(message);

                if (double.TryParse(Console.ReadLine(), out value)
                    && value >= 0 && !double.IsInfinity(value))
                    return value;

                Console.WriteLine("Please enter a valid non-negative number.");
            }
        }

        static void Pause()
        {
            Console.WriteLine("\nPress Enter to continue...");
            Console.ReadLine();
        }
    }
}
