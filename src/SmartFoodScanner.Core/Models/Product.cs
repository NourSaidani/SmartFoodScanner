
using System;
using System.Collections.Generic;

namespace SmartFoodScanner.Core.Models
{
    public class Product
    {
        // Identification
        public int Id { get; set; }
        public string Barcode { get; set; }
        public string Name { get; set; }
        public string Brand { get; set; }
        public string Category { get; set; }

        // Ingredients
        public List<Ingredient> Ingredients { get; set; }
        public List<string> TraceAllergens { get; set; }

        // Nutritional information per 100g
        public double EnergyKcal { get; set; }
        public double Proteins { get; set; }
        public double Carbs { get; set; }
        public double Sugars { get; set; }
        public double Fats { get; set; }
        public double Salt { get; set; }

        // Data completeness
        public bool IsDataComplete { get; set; }
        public bool IsNutritionDataComplete { get; set; }
        public bool HasEnergyKcal { get; set; }
        public bool HasProteins { get; set; }
        public bool HasCarbs { get; set; }
        public bool HasSugars { get; set; }
        public bool HasFats { get; set; }
        public bool HasSalt { get; set; }

        // Certifications
        public List<Certification> Certifications { get; set; }

        // Backward-compatible property names
        public double Calories
        {
            get => EnergyKcal;
            set => EnergyKcal = value;
        }

        public double Protein
        {
            get => Proteins;
            set => Proteins = value;
        }

        public double Carbohydrates
        {
            get => Carbs;
            set => Carbs = value;
        }

        public double Sugar
        {
            get => Sugars;
            set => Sugars = value;
        }

        public double Fat
        {
            get => Fats;
            set => Fats = value;
        }

        // Constructor
        public Product(string name, string brand, string barcode)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Product name cannot be empty.");

            if (string.IsNullOrWhiteSpace(brand))
                throw new ArgumentException("Product brand cannot be empty.");

            if (string.IsNullOrWhiteSpace(barcode))
                throw new ArgumentException("Product barcode cannot be empty.");

            Id = 0;
            Name = name;
            Brand = brand;
            Barcode = barcode;
            Category = "Uncategorized";

            Ingredients = new List<Ingredient>();
            TraceAllergens = new List<string>();
            Certifications = new List<Certification>();

            IsDataComplete = false;
        }
    }
}
