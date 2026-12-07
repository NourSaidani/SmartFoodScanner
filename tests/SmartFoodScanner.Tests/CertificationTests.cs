using System;
using System.Text.Json;
using SmartFoodScanner.Core.Models;
using Xunit;

namespace SmartFoodScanner.Tests;

public class CertificationTests
{
    [Fact]
    public void Certification_StoresAllRequiredAssignmentFields()
    {
        var checkedAt = new DateTime(2026, 12, 7, 10, 30, 0, DateTimeKind.Utc);
        var certification = new Certification(
            4, 12, "Halal", "Recognized Certification Body",
            "Verified", "https://example.org/evidence/12", checkedAt);

        Assert.Equal(4, certification.CertificationId);
        Assert.Equal(12, certification.ProductId);
        Assert.Equal("Halal", certification.Type);
        Assert.Equal("Recognized Certification Body", certification.Issuer);
        Assert.Equal("Verified", certification.Status);
        Assert.Equal("https://example.org/evidence/12", certification.EvidenceUrl);
        Assert.Equal(checkedAt, certification.CheckedAt);
        Assert.True(certification.IsVerified);
    }

    [Fact]
    public void Certification_VerifiedStatusRequiresCheckedDate()
    {
        Assert.Throws<ArgumentException>(() =>
            new Certification(1, 1, "Organic", "Issuer", "Verified"));
    }

    [Fact]
    public void Certification_VerifiedStatusRequiresSupportingEvidence()
    {
        Assert.Throws<ArgumentException>(() =>
            new Certification(
                1, 1, "Organic", "Issuer", "Verified", "", DateTime.UtcNow));
    }

    [Fact]
    public void Certification_LegacyBooleanCannotProveVerification()
    {
        var certification = new Certification(
            "Halal", "A user-entered note", "Issuer", true);

        Assert.Equal("NeedsVerification", certification.Status);
        Assert.False(certification.IsVerified);
    }

    [Fact]
    public void Certification_RejectsNonHttpEvidenceForVerifiedStatus()
    {
        Assert.Throws<ArgumentException>(() =>
            new Certification(
                1, 1, "Organic", "Issuer", "Verified",
                "javascript:alert(1)", DateTime.UtcNow));
    }

    [Theory]
    [InlineData("Declared")]
    [InlineData("NeedsVerification")]
    [InlineData("IngredientFlagged")]
    public void Certification_SupportsNonVerifiedInformationStates(string status)
    {
        var certification = new Certification(
            1, 1, "Halal", "Issuer", status);

        Assert.Equal(status, certification.Status);
        Assert.False(certification.IsVerified);
    }

    [Theory]
    [InlineData(false, "Declared")]
    [InlineData(true, "NeedsVerification")]
    public void Certification_LoadsLegacyJsonWithoutClaimingUnverifiedRecordsAreVerified(
        bool oldVerifiedFlag, string expectedStatus)
    {
        string json = "[{\"Name\":\"Halal\",\"Description\":\"Legacy evidence note\",\"IssuingOrganization\":\"Legacy Issuer\",\"IsVerified\":" +
            oldVerifiedFlag.ToString().ToLowerInvariant() + "}]";

        var restored = JsonSerializer.Deserialize<Certification[]>(json);

        Assert.NotNull(restored);
        Assert.Single(restored);
        Assert.Equal("Halal", restored[0].Type);
        Assert.Equal("Legacy Issuer", restored[0].Issuer);
        Assert.Equal("Legacy evidence note", restored[0].EvidenceUrl);
        Assert.Equal(expectedStatus, restored[0].Status);
    }

    [Fact]
    public void Certification_RoundTripsThroughJson()
    {
        var original = new Certification(
            2, 8, "Organic", "Issuer", "Verified",
            "https://example.org/certificate", DateTime.UtcNow);

        string json = JsonSerializer.Serialize(original);
        var restored = JsonSerializer.Deserialize<Certification>(json);

        Assert.NotNull(restored);
        Assert.Equal(original.CertificationId, restored.CertificationId);
        Assert.Equal(original.ProductId, restored.ProductId);
        Assert.Equal(original.Type, restored.Type);
        Assert.Equal(original.Status, restored.Status);
        Assert.Equal(original.EvidenceUrl, restored.EvidenceUrl);
    }
}
