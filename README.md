# SmartFoodScanner

SmartFoodScanner is a C# and React application for exploring food-product information, reviewing nutritional values, managing dietary profiles, and generating product/profile compatibility reports.

> **Data note:** Nutrition and ingredient information must come from a verified product label or trusted product source. The application does not infer missing ingredients or certify that a product is safe for an allergy.

## Project architecture

- **SmartFoodScanner.Core** — domain models and business rules for products, ingredients, evidence-based certifications, nutrition, and explainable dietary compatibility.
- **SmartFoodScanner.Console** — interactive console application.
- **SmartFoodScanner.API** — ASP.NET Core minimal API used by the website.
- **SmartFoodScanner.Web** — React 19 + Vite frontend.
- **SmartFoodScanner.Tests** — xUnit tests for core business logic.

## Requirements

- .NET 10 SDK
- Node.js 22 or newer
- npm

## Run locally

### 1. Start the API

From the repository root:

```powershell
dotnet run --project .\src\SmartFoodScanner.API\SmartFoodScanner.API.csproj
```

The API listens on:

- http://localhost:5165/
- http://localhost:5165/api/products
- http://localhost:5165/api/profiles

### 2. Start the React website

Open a second PowerShell terminal:

```powershell
cd .\src\SmartFoodScanner.Web
npm ci
npm run dev
```

Open the Vite URL shown in the terminal (normally http://localhost:5173).

The frontend uses `http://localhost:5165` by default. To change it, create a local `.env` file in `src/SmartFoodScanner.Web`:

```env
VITE_API_BASE_URL=http://localhost:5165
```

### 3. Run the console application

From the repository root:

```powershell
dotnet run --project .\src\SmartFoodScanner.Console\SmartFoodScanner.Console.csproj
```

## API endpoints

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/` | API status |
| GET | `/api/products` | List products |
| GET | `/api/products/{barcode}` | Find a product by barcode |
| GET | `/api/products/search?name=...` | Search by name |
| GET | `/api/products/search?brand=...` | Search by brand |
| POST | `/api/products` | Create a product |
| GET | `/api/profiles` | List dietary profiles |
| GET | `/api/profiles/{userId}` | Get one profile |
| POST | `/api/profiles` | Create a dietary profile |
| POST | `/api/analyze` | Analyze a product for a profile, returning status, reasons, detected allergens, failed criteria, and missing information |
| POST | `/api/compare` | Compare two products |
| GET | `/api/profiles/{userId}/compatibility` | Get all product compatibility results for a profile |

## Included demonstration catalog

On the first API start, the application initializes the five required products and five example dietary profiles. The console application loads the same shared catalog.

| Product | Barcode | Energy | Protein | Sugar | Salt |
|---|---:|---:|---:|---:|---:|
| Chocolate Dark | 100001 | 550 kcal | 7 g | 45 g | 0.2 g |
| Vegetable Soup | 100002 | 80 kcal | 3 g | 5 g | 1.8 g |
| Protein Bar | 100003 | 420 kcal | 20 g | 30 g | 0.4 g |
| Vegan Biscuit | 100004 | 390 kcal | 6 g | 18 g | 0.6 g |
| Fruit Juice | 100005 | 110 kcal | 1 g | 25 g | 0.1 g |

The assignment data supplied for these examples does not include carbohydrates or fat values. Those fields are deliberately marked unavailable; the application does not invent values or substitute zero. The sample ingredient lists are retained from the assignment. The sample profiles cover Vegetarian, Vegan, GlutenFree, LowSugar, and Balanced. The Vegetarian demo profile declares a peanut allergy; the Vegan demo profile declares a milk allergy.

## Data storage

The API writes product and profile data to JSON files in `src/SmartFoodScanner.API/App_Data/`. This folder is generated at runtime and excluded from Git so local profile data is not accidentally published. Back up this folder if you need to preserve locally entered data.

This lightweight file-based store is intended for a local academic project/demo. It is not a substitute for a transactional database in a multi-user production deployment.

## Assignment coverage

The core `CompatibilityService.AnalyzeProduct(product, user)` returns a structured `AnalysisResult` containing:
- `Status`: Compatible, Incompatible, or NeedsVerification.
- `Reasons`: readable explanations for the result.
- `DetectedAllergens`: matching declared allergens and possible traces.
- `CriteriaNotSatisfied`: dietary rules that the product fails.
- `MissingInformation`: unavailable ingredients, nutrition fields, or ingredient-origin details.

Allergy matches have priority and always produce Incompatible, including trace warnings. Missing nutrition values are represented by per-field availability flags and are excluded from comparisons and statistics rather than being treated as zero.

Certification records contain CertificationId, ProductId, Type, Issuer, Status, EvidenceUrl, and CheckedAt. Supported statuses are Verified, Declared, NeedsVerification, and IngredientFlagged. A record can only be Verified when supporting evidence and a checked date are supplied. Ingredient analysis is not official proof of Halal certification.

The console menu has nine options: add product, list products, search barcode, search name, analyze a profile, list incompatible products, nutrition statistics, compare products, and quit.

## Quality checks

Run the .NET build and tests:

```powershell
dotnet build .\SmartFoodScanner.slnx --configuration Release
dotnet test .\SmartFoodScanner.slnx --configuration Release
```

Run frontend checks:

```powershell
cd .\src\SmartFoodScanner.Web
npm ci
npm run lint
npm run build
```

GitHub Actions runs these checks for feature-branch pushes and pull requests to `main`.

## Current website capabilities

- Dashboard with product/profile counts and API connection status.
- Barcode lookup for products already registered in the API, including ingredient, nutrition, and certification details.
- Product creation, filtering, and listing.
- Dietary profile creation and listing.
- Nutrition and compatibility analysis for a selected product/profile.
- Compatibility overview showing Compatible, Incompatible, and NeedsVerification outcomes.
- Nutrition statistics that exclude unavailable measurements.
- Side-by-side comparison of two registered products, including differences and first-product-only ingredients, with optional profile compatibility checks.
- Certification records with explicit verified / not verified status.

The console menu contains the nine required operations: add product, display all products, search by barcode, search by name, analyze by dietary profile, display incompatible products, nutrition statistics, compare two products, and quit.
- Explicit incomplete-data handling: missing verified nutrition values are reported as unavailable, not interpreted as zero.

## Important limitations to validate before submission

- Product records must be entered with accurate nutrition and ingredient data; the app does not currently retrieve live barcode data from an external food database.
- The current JSON store is local to the API host.
- Compatibility checks are rule-based educational guidance, not medical advice or a guarantee against cross-contamination.
- Full browser-to-API end-to-end testing and the instructor's exact acceptance checklist still need to be completed.

## Deploy the website (Render)

The repository includes a Render Blueprint (render.yaml) that creates:
- **smartfoodscanner-api** — the ASP.NET Core 10 API, built from the root Dockerfile.
- **smartfoodscanner-web** — the React/Vite static website, built from src/SmartFoodScanner.Web.

To publish both services, connect the GitHub repository in Render and create a new Blueprint using this repository. Render builds the frontend with the API hostname supplied through VITE_API_BASE_URL. The API allows the deployed website origin.

The free API service uses an ephemeral filesystem. Demonstration products and profiles are seeded automatically, but records created during a hosted demo may be lost when the service restarts or redeploys. Use a persistent database/disk before treating this as a production service.
