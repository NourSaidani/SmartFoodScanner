
using System;

namespace SmartFoodScanner.Core.Models
{
    public class Ingredient
    {
        // Properties
        public int Id { get; set; }
        public string Name { get; set; }
        public bool IsAllergen { get; set; }
        public bool IsAnimalOrigin { get; set; }
        public string OriginStatus { get; set; }

        // Constructor
        public Ingredient(
            int id,
            string name,
            bool isAllergen,
            bool isAnimalOrigin,
            string originStatus)
        {
            if (id <= 0)
                throw new ArgumentException("Ingredient ID must be positive.");

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Ingredient name cannot be empty.");

            if (string.IsNullOrWhiteSpace(originStatus))
                throw new ArgumentException("Origin status cannot be empty.");

            Id = id;
            Name = name;
            IsAllergen = isAllergen;
            IsAnimalOrigin = isAnimalOrigin;
            OriginStatus = originStatus;
        }

        // Display ingredient information
        public override string ToString()
        {
            return $"ID: {Id} | Name: {Name} | " +
                   $"Allergen: {IsAllergen} | " +
                   $"Animal Origin: {IsAnimalOrigin} | " +
                   $"Origin Status: {OriginStatus}";
        }
    }
}
