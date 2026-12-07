
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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
            "http://localhost:3000"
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

// Temporary in-memory profile storage
var profiles = new List<UserProfile>();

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
        product.EnergyKcal = request.EnergyKcal;
        product.Proteins = request.Proteins;
        product.Carbs = request.Carbs;
        product.Sugars = request.Sugars;
        product.Fats = request.Fats;
        product.Salt = request.Salt;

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

        product.IsDataComplete = true;

        manager.AddProduct(product);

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
        var profile = new UserProfile(request.FullName)
        {
            UserId = profiles.Count + 1,
            Age = request.Age,
            DietType = request.DietType,
            IsVegetarian = request.IsVegetarian,
            IsVegan = request.IsVegan,
            MaxSugar = request.MaxSugar,
            MaxSalt = request.MaxSalt
        };

        if (request.Allergies != null)
            profile.Allergies.AddRange(request.Allergies);

        if (request.DietaryRestrictions != null)
            profile.DietaryRestrictions.AddRange(
                request.DietaryRestrictions);

        profiles.Add(profile);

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

    var compatibility =
        manager.CheckCompatibility(product, profile);

    var report =
        manager.GenerateProductReport(product, profile);

    return Results.Ok(new
    {
        Product = product.Name,
        NutritionGrade = grade,
        NutritionalAssessment = assessment,
        Compatibility = compatibility.ToString(),
        Report = report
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
    double EnergyKcal,
    double Proteins,
    double Carbs,
    double Sugars,
    double Fats,
    double Salt,
    List<CreateIngredientRequest>? Ingredients
);

public record CreateIngredientRequest(
    string Name,
    bool IsAllergen,
    bool IsAnimalOrigin,
    string OriginStatus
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
