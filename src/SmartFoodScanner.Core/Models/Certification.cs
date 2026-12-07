using System;
using System.Linq;
using System.Text.Json.Serialization;

namespace SmartFoodScanner.Core.Models
{
    public class Certification
    {
        public int CertificationId { get; set; }
        public int ProductId { get; set; }
        public string Type { get; set; }
        public string Issuer { get; set; }
        public string Status { get; set; }
        public string EvidenceUrl { get; set; }
        public DateTime? CheckedAt { get; set; }

        // Backward-compatible display properties used by the existing UI.
        public string Name => Type;
        public string Description => string.IsNullOrWhiteSpace(EvidenceUrl)
            ? "No supporting evidence supplied."
            : EvidenceUrl;
        public string IssuingOrganization => Issuer;
        public bool IsVerified => string.Equals(
            Status, "Verified", StringComparison.OrdinalIgnoreCase);

        [JsonConstructor]
        public Certification(
            int certificationId,
            int productId,
            string type,
            string issuer,
            string status,
            string evidenceUrl = "",
            DateTime? checkedAt = null)
        {
            if (certificationId < 0)
                throw new ArgumentException("Certification ID cannot be negative.");
            if (productId < 0)
                throw new ArgumentException("Product ID cannot be negative.");
            if (string.IsNullOrWhiteSpace(type))
                throw new ArgumentException("Certification type cannot be empty.");
            if (string.IsNullOrWhiteSpace(issuer))
                throw new ArgumentException("Certification issuer cannot be empty.");

            string[] allowedStatuses = { "Verified", "Declared", "NeedsVerification", "IngredientFlagged" };
            if (string.IsNullOrWhiteSpace(status) ||
                !Array.Exists(allowedStatuses, value =>
                    string.Equals(value, status, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException(
                    "Certification status must be Verified, Declared, NeedsVerification, or IngredientFlagged.");

            if (string.Equals(status, "Verified", StringComparison.OrdinalIgnoreCase) &&
                checkedAt == null)
                throw new ArgumentException(
                    "A verified certification must include the date it was checked.");

            if (string.Equals(status, "Verified", StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrWhiteSpace(evidenceUrl))
                throw new ArgumentException(
                    "A verified certification must include supporting evidence.");

            CertificationId = certificationId;
            ProductId = productId;
            Type = type.Trim();
            Issuer = issuer.Trim();
            Status = allowedStatuses.First(value =>
                string.Equals(value, status, StringComparison.OrdinalIgnoreCase));
            EvidenceUrl = evidenceUrl?.Trim() ?? string.Empty;
            CheckedAt = checkedAt;
        }

        // Compatibility overload for earlier project data and UI.
        public Certification(
            string name,
            string description,
            string issuingOrganization,
            bool isVerified = false)
            : this(
                0, 0, name, issuingOrganization,
                isVerified ? "Verified" : "Declared",
                description,
                isVerified ? DateTime.UtcNow : null)
        {
        }
    }
}
