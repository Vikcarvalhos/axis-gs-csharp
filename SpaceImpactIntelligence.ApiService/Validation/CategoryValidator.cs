using SpaceImpactIntelligence.ApiService.DTOs;

namespace SpaceImpactIntelligence.ApiService.Validation;

public static class CategoryValidator
{
    public const string NameField = "Name";

    public static ValidationResult Validate(CategoryDto category)
    {
        ArgumentNullException.ThrowIfNull(category);
        return Validate(category.Name);
    }

    public static ValidationResult Validate(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return ValidationResult.Failure(NameField, "Name must contain at least one non-whitespace character.");
        }

        return ValidationResult.Success();
    }
}
