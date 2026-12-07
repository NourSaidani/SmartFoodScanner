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

        // Legacy property aliases keep previously saved project data readable.
        public string Name
        {
            get => Type;
            set { if (string.IsNullOrWhiteSpace(Type)) Type = value?.Trim() ?? string.Empty; }
        }

        public string Description
        {
            get => EvidenceUrl;
            set { if (string.IsNullOrWhiteSpace(EvidenceUrl)) EvidenceUrl = value?.Trim() ?? string.Empty; }
        }

        public string IssuingOrganization
        {
            get => Issuer;
            set { if (string.IsNullOrWhiteSpace(Issuer)) Issuer = value?.Trim() ?? string.Empty; }
        }

        public bool IsVerified
        {
            get => string.Equals(Status, "Verified", StringComparison.OrdinalIgnoreCase);
            set
            {
                if (value)
                    Status = CheckedAt.HasValue && !string.IsNullOrWhiteSpace(EvidenceUrl)
                        ? "Verified"
                        : "NeedsVerification";
            }
        }

        [JsonConstructor]
        public Certification(
            int certificationId,
            int productId,
            string? type,
            string? issuer,
            string? status,
            string? evidenceUrl = "",
            DateTime? checkedAt = null)
        {
            bool legacyPayload = type == null && issuer == null && status == null;

            if (certificationId < 0)
                throw new ArgumentException("Certification ID cannot be negative.");
            if (productId < 0)
                throw new ArgumentException("Product ID cannot be negative.");

            string[] allowedStatuses = { "Verified", "Declared", "NeedsVerification", "IngredientFlagged" };

            if (!legacyPayload)
            {
                if (string.IsNullOrWhiteSpace(type))
                    throw new ArgumentException("Certification type cannot be empty.");
                if (string.IsNullOrWhiteSpace(issuer))
                    throw new ArgumentException("Certification issuer cannot be empty.");
                if (string.IsNullOrWhiteSpace(status) ||
                    !Array.Exists(allowedStatuses, value =>
                        string.Equals(value, status, StringComparison.OrdinalIgnoreCase)))
                    throw new ArgumentException(
                        "Certification status must be Verified, Declared, NeedsVerification, or IngredientFlagged.");

                if (string.Equals(status, "Verified", StringComparison.OrdinalIgnoreCase) &&
                    checkedAt == null)
                    throw new ArgumentException(
                        "A verified certification must include the date it was checked.");

                if (string.Equals(status, "Verified", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(evidenceUrl) ||
                        !Uri.TryCreate(evidenceUrl, UriKind.Absolute, out Uri? evidenceUri) ||
                        (evidenceUri.Scheme != Uri.UriSchemeHttp &&
                         evidenceUri.Scheme != Uri.UriSchemeHttps))
                        throw new ArgumentException(
                            "A verified certification must include a valid HTTP or HTTPS evidence URL.");
                }
            }

            CertificationId = certificationId;
            ProductId = productId;
            Type = type?.Trim() ?? string.Empty;
            Issuer = issuer?.Trim() ?? string.Empty;
            Status = legacyPayload
                ? "Declared"
                : allowedStatuses.First(value =>
                    string.Equals(value, status, StringComparison.OrdinalIgnoreCase));
            EvidenceUrl = evidenceUrl?.Trim() ?? string.Empty;
            CheckedAt = checkedAt;
        }

        // Compatibility overload for earlier code and UI.
        public Certification(
            string name,
            string description,
            string issuingOrganization,
            bool isVerified = false)
            : this(
                0, 0, name, issuingOrganization,
                isVerified ? "NeedsVerification" : "Declared",
                description,
                null)
        {
        }
    }
}
