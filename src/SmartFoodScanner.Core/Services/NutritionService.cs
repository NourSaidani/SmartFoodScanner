
using System;
using System.Collections.Generic;
using SmartFoodScanner.Core.Models;

namespace SmartFoodScanner.Core.Services
{
    public enum NutritionLevel
    {
        Low,
        Moderate,
        High,
        Unknown
    }

    public class NutritionService
    {
        private bool HasInvalidValues(Product product)
        {
            return product.Sugar < 0 ||
                   product.Fat < 0 ||
                   product.Protein < 0 ||
                   product.Calories < 0 ||
                   product.Carbohydrates < 0 ||
                   double.IsNaN(product.Sugar) ||
                   double.IsNaN(product.Fat) ||
                   double.IsNaN(product.Protein) ||
                   double.IsNaN(product.Calories) ||
                   double.IsNaN(product.Carbohydrates) ||
                   double.IsInfinity(product.Sugar) ||
                   double.IsInfinity(product.Fat) ||
                   double.IsInfinity(product.Protein) ||
                   double.IsInfinity(product.Calories) ||
                   double.IsInfinity(product.Carbohydrates);
        }

        public NutritionLevel EvaluateSugar(Product product)
        {
            ArgumentNullException.ThrowIfNull(product);

            if (!product.HasSugars)
                return NutritionLevel.Unknown;

            if (product.Sugar <= 5)
                return NutritionLevel.Low;

            if (product.Sugar <= 22.5)
                return NutritionLevel.Moderate;

            return NutritionLevel.High;
        }

        public NutritionLevel EvaluateFat(Product product)
        {
            ArgumentNullException.ThrowIfNull(product);

            if (!product.HasFats)
                return NutritionLevel.Unknown;

            if (product.Fat <= 3)
                return NutritionLevel.Low;

            if (product.Fat <= 17.5)
                return NutritionLevel.Moderate;

            return NutritionLevel.High;
        }

        public NutritionLevel EvaluateProtein(Product product)
        {
            ArgumentNullException.ThrowIfNull(product);

            if (!product.HasProteins)
                return NutritionLevel.Unknown;

            if (product.Protein < 5)
                return NutritionLevel.Low;

            if (product.Protein < 10)
                return NutritionLevel.Moderate;

            return NutritionLevel.High;
        }

        // Calculate simplified nutritional risk score
        private int CalculateRiskScore(Product product)
        {
            int score = 0;

            if (product.Sugar > 22.5)
                score += 2;
            else if (product.Sugar > 5)
                score++;

            if (product.Fat > 17.5)
                score += 2;
            else if (product.Fat > 3)
                score++;

            if (product.Calories > 400)
                score++;

            return score;
        }

        // Generate nutritional recommendations
        public List<string> GenerateRecommendations(Product product)
        {
            ArgumentNullException.ThrowIfNull(product);

            List<string> recommendations = new List<string>();

            if (!product.HasEnergyKcal && !product.HasSugars &&
                !product.HasFats && !product.HasProteins)
            {
                recommendations.Add(
                    "Insufficient data: verified nutritional values per 100g are missing.");

                return recommendations;
            }

            if (HasInvalidValues(product))
            {
                recommendations.Add(
                    "Invalid nutritional values. Please verify product data.");

                return recommendations;
            }

            if (product.HasSugars)
            {
                if (product.Sugar > 22.5)
                    recommendations.Add("High sugar: limit consumption.");
                else if (product.Sugar > 5)
                    recommendations.Add("Moderate sugar: consume in moderation.");
                else
                    recommendations.Add("Low sugar content.");
            }
            else
            {
                recommendations.Add("Sugar information unavailable.");
            }

            if (product.HasFats)
            {
                if (product.Fat > 17.5)
                    recommendations.Add("High fat content: consume in moderation.");
            }
            else
            {
                recommendations.Add("Fat information unavailable.");
            }

            if (product.HasProteins)
            {
                if (product.Protein >= 10)
                    recommendations.Add("Good source of protein.");
            }
            else
            {
                recommendations.Add("Protein information unavailable.");
            }

            if (product.HasEnergyKcal)
            {
                if (product.Calories > 400)
                    recommendations.Add("High energy content per 100g.");
            }
            else
            {
                recommendations.Add("Energy information unavailable.");
            }

            if (!product.IsNutritionDataComplete)
                recommendations.Add("Partial nutrition assessment: some values are not provided.");

            return recommendations;
        }

        // Overall nutritional assessment
        public string GetNutritionalAssessment(Product product)
        {
            ArgumentNullException.ThrowIfNull(product);

            if (!product.HasEnergyKcal || !product.HasSugars || !product.HasFats)
                return "Insufficient data: energy, sugar, and fat values are required for the overall assessment.";

            if (HasInvalidValues(product))
                return "Insufficient data: invalid nutritional values.";

            int score = CalculateRiskScore(product);

            if (score >= 4)
                return "Poor nutritional profile";

            if (score >= 2)
                return "Moderate nutritional profile";

            return "Good nutritional profile";
        }

        // Simplified educational Nutri-Score-style grade
        public string GetNutritionGrade(Product product)
        {
            ArgumentNullException.ThrowIfNull(product);

            if (!product.HasEnergyKcal || !product.HasSugars ||
                !product.HasFats || HasInvalidValues(product))
                return "N/A";

            int score = CalculateRiskScore(product);

            if (score == 0)
                return "A";

            if (score == 1)
                return "B";

            if (score == 2)
                return "C";

            if (score == 3)
                return "D";

            return "E";
        }
    }
}
