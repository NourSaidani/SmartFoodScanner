using System.Collections.Generic;

namespace SmartFoodScanner.Core.Models
{
    public class AnalysisResult
    {
        public CompatibilityStatus Status { get; set; }
        public List<string> Reasons { get; set; } = new();
        public List<string> DetectedAllergens { get; set; } = new();
        public List<string> CriteriaNotSatisfied { get; set; } = new();
        public List<string> MissingInformation { get; set; } = new();
    }
}
