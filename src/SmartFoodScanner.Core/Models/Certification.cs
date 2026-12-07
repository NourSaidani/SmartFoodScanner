
using System;

namespace SmartFoodScanner.Core.Models
{
    public class Certification
    {
        // Read-only properties
        public string Name { get; }
        public string Description { get; }
        public string IssuingOrganization { get; }
        public bool IsVerified { get; }

        // Constructor with validation
        public Certification(string name, string description, string issuingOrganization, bool isVerified = false)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Certification name cannot be empty.");

            if (string.IsNullOrWhiteSpace(description))
                throw new ArgumentException("Certification description cannot be empty.");

            if (string.IsNullOrWhiteSpace(issuingOrganization))
                throw new ArgumentException("Issuing organization cannot be empty.");

            Name = name;
            Description = description;
            IssuingOrganization = issuingOrganization;
            IsVerified = isVerified;
        }
    }
}
