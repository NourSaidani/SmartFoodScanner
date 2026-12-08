
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SmartFoodScanner.API;
using SmartFoodScanner.Core.Data;
using SmartFoodScanner.Core.Models;
using SmartFoodScanner.Core.Services;

var builder = WebApplication.CreateBuilder(args);

// =====================================================
// SERVICES CONFIGURATION
// =====================================================

// Allow React frontend to communicate with the API
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(
            "http://localhost:5173",
            "http://localhost:5174",
            "http://localhost:3000",
            "https://smartfoodscanner-web-jo9w.onrender.com"
        )
        .AllowAnyHeader()
        .AllowAnyMethod());
});

// Register existing business logic
builder.Services.AddSingleton<ProductManager>();

// =====================================================
// APPLICATION CONFIGURATION
// =====================================================

var app = builder.Build();

app.UseCors("Frontend");

var manager = app.Services.GetRequiredService<ProductManager>();

// Persist products and dietary profiles between API restarts.
var dataDirectory = Path.Combine(app.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(dataDirectory);
var productsPath = Path.Combine(dataDirectory, "products.json");
var profilesPath = Path.Combine(dataDirectory, "profiles.json");

foreach (var savedProduct in JsonDataStore.LoadList<Product>(productsPath))
{
    try
    {
        manager.AddProduct(savedProduct);
    }
    catch (ArgumentException)
    {
        // Ignore duplicate or invalid records; new writes remain validated.
    }
}

if (manager.GetTotalProductCount() == 0)
{
    foreach (var sampleProduct in SampleData.CreateProducts())
        manager.AddProduct(sampleProduct);

    JsonDataStore.SaveList(productsPath, manager.GetAllProducts());
}

var profiles = JsonDataStore.LoadList<UserProfile>(profilesPath);
int nextSeedProfileId = profiles.Count == 0 ? 1 : profiles.Max(p => p.UserId) + 1;
bool profilesChanged = false;

// Always ensure that the required demonstration profiles exist, even when
// an older App_Data file already contains user-created profiles.
foreach (UserProfile sampleProfile in SampleData.CreateProfiles())
{
    UserProfile? existing = profiles.FirstOrDefault(p =>
        string.Equals(p.FullName, sampleProfile.FullName, StringComparison.OrdinalIgnoreCase));

    if (existing == null)
    {
        sampleProfile.UserId = nextSeedProfileId++;
        profiles.Add(sampleProfile);
        profilesChanged = true;
        continue;
    }

    existing.Allergies ??= new List<string>();
    existing.DietaryRestrictions ??= new List<string>();

    foreach (string allergy in sampleProfile.Allergies)
    {
        if (!existing.Allergies.Contains(allergy, StringComparer.OrdinalIgnoreCase))
        {
            existing.Allergies.Add(allergy);
            profilesChanged = true;
        }
    }

    foreach (string restriction in sampleProfile.DietaryRestrictions)
    {
        if (!existing.DietaryRestrictions.Contains(restriction, StringComparer.OrdinalIgnoreCase))
        {
            existing.DietaryRestrictions.Add(restriction);
            profilesChanged = true;
        }
    }

    if (sampleProfile.IsVegetarian && !existing.IsVegetarian)
    {
        existing.IsVegetarian = true;
        profilesChanged = true;
    }

    if (sampleProfile.IsVegan && !existing.IsVegan)
    {
        existing.IsVegan = true;
        profilesChanged = true;
    }

    if (string.IsNullOrWhiteSpace(existing.DietType))
    {
        existing.DietType = sampleProfile.DietType;
        profilesChanged = true;
    }
}

if (profilesChanged)
    JsonDataStore.SaveList(profilesPath, profiles);

var nextProfileId = profiles.Count == 0 ? 1 : profiles.Max(p => p.UserId) + 1;

// =====================================================
// HOME / API STATUS
// =====================================================

app.MapGet("/", () => Results.Ok(new
{
    message = "Welcome to SmartFoodScanner API",
    status = "Running",
    version = "1.0.0"
}));

// =====================================================
// PRODUCTS ENDPOINTS
// =====================================================

// GET ALL PRODUCTS
app.MapGet("/api/products", () =>
{
    return Results.Ok(manager.GetAllProducts());
});

app.MapGet("/api/products/search", (string? name, string? brand) =>
{
    if (!string.IsNullOrWhiteSpace(name))
        return Results.Ok(manager.FindByName(name));

    if (!string.IsNullOrWhiteSpace(brand))
        return Results.Ok(manager.FindByBrand(brand));

    return Results.BadRequest(new { error = "Provide a name or brand query." });
});

// GET PRODUCT BY BARCODE
app.MapGet("/api/products/{barcode}", (string barcode) =>
{
    var product = manager.FindByBarcode(barcode);

    if (product == null)
        return Results.NotFound(new
        {
            error = "Product not found."
        });

    return Results.Ok(product);
});

// ADD PRODUCT
app.MapPost("/api/products", (CreateProductRequest request) =>
{
    try
    {
        var product = new Product(
            request.Name,
            request.Brand,
            request.Barcode);

        product.Category = request.Category ?? "";
        product.EnergyKcal = request.EnergyKcal ?? 0;
        product.Proteins = request.Proteins ?? 0;
        product.Carbs = request.Carbs ?? 0;
        product.Sugars = request.Sugars ?? 0;
        product.Fats = request.Fats ?? 0;
        product.Salt = request.Salt ?? 0;

        if (request.Ingredients != null)
        {
            int id = 1;

            foreach (var item in request.Ingredients)
            {
                product.Ingredients.Add(new Ingredient(
                    id++,
                    item.Name,
                    item.IsAllergen,
                    item.IsAnimalOrigin,
                    item.OriginStatus));
            }
        }

        if (request.TraceAllergens != null)
            product.TraceAllergens.AddRange(request.TraceAllergens
                .Where(trace => !string.IsNullOrWhiteSpace(trace))
                .Select(trace => trace.Trim()));

        if (request.Certifications != null)
        {
            foreach (var item in request.Certifications)
            {
                string type = item.Type ?? item.Name ?? "Unspecified";
                string issuer = item.Issuer ?? item.IssuingOrganization ?? "Unspecified";
                string status = item.Status ??
                    (item.IsVerified ? "Verified" : "Declared");
                DateTime? checkedAt = item.CheckedAt ??
                    (string.Equals(status, "Verified", StringComparison.OrdinalIgnoreCase)
                        ? DateTime.UtcNow
                        : null);

                product.Certifications.Add(new Certification(
                    item.CertificationId ?? product.Certifications.Count + 1,
                    0,
                    type,
                    issuer,
                    status,
                    item.EvidenceUrl ?? item.Description ?? string.Empty,
                    checkedAt));
            }
        }

        var nutritionValues = new[]
        {
            request.EnergyKcal, request.Proteins, request.Carbs,
            request.Sugars, request.Fats, request.Salt
        };

        if (nutritionValues.Any(value => value.HasValue &&
            (!double.IsFinite(value.Value) || value.Value < 0)))
            return Results.BadRequest(new { error = "Nutritional values must be finite, non-negative numbers." });

        product.HasEnergyKcal = request.EnergyKcal.HasValue;
        product.HasProteins = request.Proteins.HasValue;
        product.HasCarbs = request.Carbs.HasValue;
        product.HasSugars = request.Sugars.HasValue;
        product.HasFats = request.Fats.HasValue;
        product.HasSalt = request.Salt.HasValue;
        product.IsNutritionDataComplete = nutritionValues.All(value => value.HasValue);
        product.IsDataComplete = product.IsNutritionDataComplete &&
            product.Ingredients.Count > 0;

        manager.AddProduct(product);
        foreach (Certification certification in product.Certifications)
            certification.ProductId = product.Id;
        JsonDataStore.SaveList(productsPath, manager.GetAllProducts());

        return Results.Created(
            $"/api/products/{product.Barcode}",
            product);
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new
        {
            error = ex.Message
        });
    }
});

// =====================================================
// DIETARY PROFILES ENDPOINTS
// =====================================================

// CREATE DIETARY PROFILE
app.MapPost("/api/profiles", (CreateProfileRequest request) =>
{
    try
    {
        if (request.Age < 1 || request.Age > 120)
            return Results.BadRequest(new { error = "Age must be between 1 and 120." });

        if (!double.IsFinite(request.MaxSugar) || request.MaxSugar < 0 ||
            !double.IsFinite(request.MaxSalt) || request.MaxSalt < 0)
            return Results.BadRequest(new { error = "Sugar and salt limits must be finite, non-negative numbers." });

        if (string.IsNullOrWhiteSpace(request.DietType))
            return Results.BadRequest(new { error = "Diet type is required." });
        var profile = new UserProfile(request.FullName)
        {
            UserId = nextProfileId++,
            Age = request.Age,
            DietType = request.DietType,
            IsVegetarian = request.IsVegetarian ||
                string.Equals(request.DietType, "Vegetarian", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(request.DietType, "Vegan", StringComparison.OrdinalIgnoreCase),
            IsVegan = request.IsVegan ||
                string.Equals(request.DietType, "Vegan", StringComparison.OrdinalIgnoreCase),
            MaxSugar = request.MaxSugar,
            MaxSalt = request.MaxSalt
        };

        if (request.Allergies != null)
            profile.Allergies.AddRange(request.Allergies);

        if (request.DietaryRestrictions != null)
            profile.DietaryRestrictions.AddRange(
                request.DietaryRestrictions);

        if (new[] { "Vegetarian", "Vegan", "GlutenFree", "LowSugar", "Balanced" }
            .Any(restriction => string.Equals(
                restriction, request.DietType, StringComparison.OrdinalIgnoreCase)) &&
            !profile.DietaryRestrictions.Any(restriction =>
                string.Equals(restriction, request.DietType, StringComparison.OrdinalIgnoreCase)))
        {
            profile.DietaryRestrictions.Add(request.DietType);
        }

        profiles.Add(profile);
        JsonDataStore.SaveList(profilesPath, profiles);

        return Results.Created(
            $"/api/profiles/{profile.UserId}",
            profile);
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new
        {
            error = ex.Message
        });
    }
});

// GET ALL PROFILES
app.MapGet("/api/profiles", () =>
{
    return Results.Ok(profiles);
});

app.MapGet("/api/profiles/{userId:int}", (int userId) =>
{
    var profile = profiles.FirstOrDefault(p => p.UserId == userId);
    return profile is null
        ? Results.NotFound(new { error = "Dietary profile not found." })
        : Results.Ok(profile);
});

app.MapGet("/api/profiles/{userId:int}/compatibility", (int userId) =>
{
    var profile = profiles.FirstOrDefault(p => p.UserId == userId);
    if (profile == null)
        return Results.NotFound(new { error = "Dietary profile not found." });

    var results = manager.GetAllProducts().Select(product => new
    {
        Product = product,
        Compatibility = manager.CheckCompatibility(product, profile).ToString(),
        AllergenWarnings = manager.GetAllergenWarnings(product, profile),
        DietaryWarnings = manager.GetDietaryWarnings(product, profile),
        MissingNutritionData = !product.IsNutritionDataComplete,
        MissingIngredients = product.Ingredients == null || product.Ingredients.Count == 0
    }).ToList();

    return Results.Ok(results);
});

// =====================================================
// PRODUCT ANALYSIS ENDPOINT
// =====================================================

app.MapPost("/api/analyze", (AnalyzeRequest request) =>
{
    var product = manager.FindByBarcode(request.Barcode);

    if (product == null)
        return Results.NotFound(new
        {
            error = "Product not found."
        });

    var profile = profiles.FirstOrDefault(
        p => p.UserId == request.UserId);

    if (profile == null)
        return Results.NotFound(new
        {
            error = "Dietary profile not found."
        });

    var grade = manager.GetNutritionGrade(product);

    var assessment =
        manager.GetNutritionalAssessment(product);

    var detailedAnalysis = manager.AnalyzeProductDetailed(product, profile);
    var report = manager.GenerateProductReport(product, profile);

    return Results.Ok(new
    {
        Product = product.Name,
        NutritionGrade = grade,
        NutritionalAssessment = assessment,
        Compatibility = detailedAnalysis.Status.ToString(),
        Reasons = detailedAnalysis.Reasons,
        DetectedAllergens = detailedAnalysis.DetectedAllergens,
        CriteriaNotSatisfied = detailedAnalysis.CriteriaNotSatisfied,
        MissingInformation = detailedAnalysis.MissingInformation,
        Report = report
    });
});

// =====================================================
// PRODUCT COMPARISON ENDPOINT
// =====================================================

app.MapPost("/api/compare", (CompareRequest request) =>
{
    var first = manager.FindByBarcode(request.FirstBarcode);
    var second = manager.FindByBarcode(request.SecondBarcode);

    if (first == null || second == null)
        return Results.NotFound(new { error = "Both products must exist before they can be compared." });

    if (string.Equals(first.Barcode, second.Barcode, StringComparison.OrdinalIgnoreCase))
        return Results.BadRequest(new { error = "Choose two different products to compare." });

    UserProfile? profile = null;
    if (request.UserId.HasValue)
    {
        profile = profiles.FirstOrDefault(p => p.UserId == request.UserId.Value);
        if (profile == null)
            return Results.NotFound(new { error = "Dietary profile not found." });
    }

    var availableFields = new
    {
        EnergyKcal = first.HasEnergyKcal && second.HasEnergyKcal,
        Proteins = first.HasProteins && second.HasProteins,
        Carbs = first.HasCarbs && second.HasCarbs,
        Sugars = first.HasSugars && second.HasSugars,
        Fats = first.HasFats && second.HasFats,
        Salt = first.HasSalt && second.HasSalt
    };
    var requiredComparisonAvailable =
        availableFields.EnergyKcal && availableFields.Proteins &&
        availableFields.Sugars && availableFields.Salt;

    var firstOnlyIngredients = first.Ingredients
        .Where(item => !second.Ingredients.Any(other =>
            string.Equals(item.Name, other.Name, StringComparison.OrdinalIgnoreCase)))
        .Select(item => item.Name)
        .ToList();

    return Results.Ok(new
    {
        FirstProduct = new
        {
            first.Name,
            first.Brand,
            first.Barcode,
            first.EnergyKcal,
            first.Proteins,
            first.Carbs,
            first.Sugars,
            first.Fats,
            first.Salt,
            NutritionGrade = manager.GetNutritionGrade(first),
            Compatibility = profile == null ? null : manager.CheckCompatibility(first, profile).ToString()
        },
        SecondProduct = new
        {
            second.Name,
            second.Brand,
            second.Barcode,
            second.EnergyKcal,
            second.Proteins,
            second.Carbs,
            second.Sugars,
            second.Fats,
            second.Salt,
            NutritionGrade = manager.GetNutritionGrade(second),
            Compatibility = profile == null ? null : manager.CheckCompatibility(second, profile).ToString()
        },
        AvailableFields = availableFields,
        Differences = new
        {
            EnergyKcal = availableFields.EnergyKcal ? Math.Abs(first.EnergyKcal - second.EnergyKcal) : (double?)null,
            Proteins = availableFields.Proteins ? Math.Abs(first.Proteins - second.Proteins) : (double?)null,
            Carbs = availableFields.Carbs ? Math.Abs(first.Carbs - second.Carbs) : (double?)null,
            Sugars = availableFields.Sugars ? Math.Abs(first.Sugars - second.Sugars) : (double?)null,
            Fats = availableFields.Fats ? Math.Abs(first.Fats - second.Fats) : (double?)null,
            Salt = availableFields.Salt ? Math.Abs(first.Salt - second.Salt) : (double?)null
        },
        NutritionComparisonAvailable = requiredComparisonAvailable,
        FirstOnlyIngredients = firstOnlyIngredients,
        ComparisonNote = requiredComparisonAvailable
            ? "Required comparison values are available per 100g. Other unavailable fields are marked N/A."
            : "Some required comparison values are missing; unavailable fields are marked N/A."
    });
});

// =====================================================
// RUN APPLICATION
// =====================================================

app.Run();

// =====================================================
// REQUEST MODELS (DTOs)
// =====================================================

public record CreateProductRequest(
    string Name,
    string Brand,
    string Barcode,
    string? Category,
    double? EnergyKcal,
    double? Proteins,
    double? Carbs,
    double? Sugars,
    double? Fats,
    double? Salt,
    List<CreateIngredientRequest>? Ingredients,
    List<CreateCertificationRequest>? Certifications,
    List<string>? TraceAllergens
);

public record CreateIngredientRequest(
    string Name,
    bool IsAllergen,
    bool IsAnimalOrigin,
    string OriginStatus
);

public record CreateCertificationRequest(
    string? Name = null,
    string? Description = null,
    string? IssuingOrganization = null,
    bool IsVerified = false,
    int? CertificationId = null,
    int? ProductId = null,
    string? Type = null,
    string? Issuer = null,
    string? Status = null,
    string? EvidenceUrl = null,
    DateTime? CheckedAt = null
);

public record CreateProfileRequest(
    string FullName,
    int Age,
    string DietType,
    bool IsVegetarian,
    bool IsVegan,
    double MaxSugar,
    double MaxSalt,
    List<string>? Allergies,
    List<string>? DietaryRestrictions
);

public record AnalyzeRequest(
    string Barcode,
    int UserId
);

public record CompareRequest(
    string FirstBarcode,
    string SecondBarcode,
    int? UserId
);
