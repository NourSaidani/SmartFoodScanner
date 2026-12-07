# Rapport de validation — SMART FOOD SCANNER

## 1. Environnement et architecture

Le projet est développé en C# / .NET 10 pour le noyau métier et l'API, avec une interface React / Vite.

- `SmartFoodScanner.Core` : modèles, gestion des produits, nutrition et compatibilité.
- `SmartFoodScanner.Console` : menu interactif demandé dans le sujet.
- `SmartFoodScanner.API` : API HTTP utilisée par le site et persistance JSON locale.
- `SmartFoodScanner.Web` : interface web.
- `SmartFoodScanner.Tests` : tests unitaires automatisés.

## 2. Couverture des exigences

| Exigence | Implémentation |
|---|---|
| Enumération de compatibilité | `CompatibilityStatus` : Compatible, Incompatible, NeedsVerification |
| Modèles POO | Ingredient, Product, UserProfile, Certification |
| Gestion des produits | Ajout, unicité du code-barres, recherche par code, nom et marque |
| LINQ | Top 3 sucres, sel minimal, moyenne calorique, nombre total |
| Allergies | Correspondance des allergies, synonymes français/anglais et traces |
| Régimes | Vegetarian, Vegan, GlutenFree, LowSugar et Balanced |
| Informations manquantes | Disponibilité suivie séparément pour chaque valeur nutritionnelle |
| Analyse explicable | `AnalysisResult` : statut, raisons, allergènes, critères non satisfaits et informations manquantes |
| Priorité allergie | Un allergène correspondant entraîne toujours Incompatible |
| Certifications | Identifiants, type, organisme, statut, preuve et date de vérification |
| Exceptions | `ProductNotFoundException` et validation des saisies |
| Console | 9 choix, y compris Quitter |
| Comparaison | Calories, protéines, sucre, sel, autres valeurs disponibles et ingrédients propres au premier produit |

## 3. Données de démonstration obligatoires

Les cinq codes-barres du sujet sont initialisés au premier démarrage de l'API et dans la console :

- Chocolate Dark — 100001
- Vegetable Soup — 100002
- Protein Bar — 100003
- Vegan Biscuit — 100004
- Fruit Juice — 100005

Les calories, protéines, sucres et sels fournis par l'enseignante sont conservés. Le sujet ne fournit pas les glucides ni les lipides : ces deux champs sont donc marqués comme indisponibles, et non comme des valeurs égales à zéro.

Les profils de démonstration couvrent les cinq régimes. Les profils Vegetarian et Vegan possèdent aussi des allergies différentes (arachides et lait).

## 4. Règles d'interprétation importantes

- Une allergie déclarée qui correspond à un ingrédient ou à une mention de traces déclenche une alerte prioritaire et le statut Incompatible.
- Un produit dont la liste d'ingrédients ou les informations requises sont incomplètes reçoit NeedsVerification, sauf si une incompatibilité certaine est déjà détectée.
- Une valeur nutritionnelle absente n'est jamais utilisée comme zéro dans les statistiques ou les comparaisons.
- Une certification est Verified uniquement si une preuve et une date de vérification sont fournies.
- La présence ou l'absence d'un ingrédient ne constitue pas une preuve officielle de certification Halal.
- Les informations nutritionnelles et les ingrédients doivent être saisis à partir d'une étiquette ou d'une source fiable. L'application ne garantit pas l'absence de contamination allergène.

## 5. Vérifications automatisées

Les tests xUnit couvrent les modèles, les règles de compatibilité, les allergies, les régimes, les données manquantes, les doublons, les recherches, les statistiques LINQ, les certifications et les rapports.

Le script `tests/api-smoke.sh` démarre l'API compilée et vérifie les routes HTTP, le catalogue, les profils, l'analyse explicable, les comparaisons, les recherches, les erreurs, la création de produits et les certifications.

Dernière validation complète observée sur GitHub Actions : **60 tests xUnit réussis, 0 échec**, tests HTTP de l'API réussis, lint React réussi et build de production React réussi. Le workflow a également été relancé après les dernières modifications de code.

Les workflows GitHub Actions exécutent :
1. restauration et compilation .NET ;
2. tests xUnit ;
3. tests HTTP de l'API ;
4. installation des dépendances React ;
5. lint et build de production React.

## 6. Démarrage local sous Windows PowerShell

Depuis le dossier racine du dépôt :

**Terminal 1 — API**
```powershell
dotnet run --project .\src\SmartFoodScanner.API\SmartFoodScanner.API.csproj
```

**Terminal 2 — Site web**
```powershell
cd .\src\SmartFoodScanner.Web
npm ci
npm run dev
```

Ouvrir l'adresse Vite affichée dans le terminal (normalement http://localhost:5173).

**Console**
```powershell
dotnet run --project .\src\SmartFoodScanner.Console\SmartFoodScanner.Console.csproj
```

**Tests**
```powershell
dotnet build .\SmartFoodScanner.slnx --configuration Release
dotnet test .\SmartFoodScanner.slnx --configuration Release
```

Le script HTTP `tests/api-smoke.sh` est exécuté automatiquement dans GitHub Actions sous Linux. Les données locales de l'API sont stockées dans `src/SmartFoodScanner.API/App_Data/`, dossier ignoré par Git.
