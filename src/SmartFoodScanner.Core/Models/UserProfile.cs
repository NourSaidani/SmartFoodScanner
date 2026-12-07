
using System;
using System.Collections.Generic;

namespace SmartFoodScanner.Core.Models
{
    public class UserProfile
    {
        // Required properties
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string DietType { get; set; }
        public List<string> Allergies { get; set; }
        public double MaxSugar { get; set; }
        public double MaxSalt { get; set; }

        // Additional properties
        public int Age { get; set; }
        public bool IsVegetarian { get; set; }
        public bool IsVegan { get; set; }
        public List<string> DietaryRestrictions { get; set; }
        public List<string> PreferredIngredients { get; set; }

        // Backward compatibility
        public string Name
        {
            get => FullName;
            set => FullName = value;
        }

        // Constructor
        public UserProfile(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Name cannot be empty.");

            UserId = 0;
            FullName = name;
            DietType = "Balanced";
            MaxSugar = 25;
            MaxSalt = 5;

            Allergies = new List<string>();
            DietaryRestrictions = new List<string>();
            PreferredIngredients = new List<string>();
        }
    }
}
