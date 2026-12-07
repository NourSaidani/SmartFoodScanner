# SmartFoodScanner

SmartFoodScanner is a C# and React application for exploring food-product information, reviewing nutritional values, managing dietary profiles, and generating product/profile compatibility reports.

> **Data note:** Nutrition and ingredient information must come from a verified product label or trusted product source. The application does not infer missing ingredients or certify that a product is safe for an allergy.

## Project architecture

- **SmartFoodScanner.Core** — domain models and business rules for products, ingredients, certifications, nutrition, and dietary compatibility.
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
| POST | `/api/analyze` | Analyze a product for a profile |

## Data storage

The API writes product and profile data to JSON files in `src/SmartFoodScanner.API/App_Data/`. This folder is generated at runtime and excluded from Git so local profile data is not accidentally published. Back up this folder if you need to preserve locally entered data.

This lightweight file-based store is intended for a local academic project/demo. It is not a substitute for a transactional database in a multi-user production deployment.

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
- Side-by-side comparison of two registered products, with optional profile compatibility checks.
- Explicit incomplete-data handling: missing verified nutrition values are reported as unavailable, not interpreted as zero.

## Important limitations to validate before submission

- Product records must be entered with accurate nutrition and ingredient data; the app does not currently retrieve live barcode data from an external food database.
- The current JSON store is local to the API host.
- Compatibility checks are rule-based educational guidance, not medical advice or a guarantee against cross-contamination.
- Full browser-to-API end-to-end testing and the instructor's exact acceptance checklist still need to be completed.
