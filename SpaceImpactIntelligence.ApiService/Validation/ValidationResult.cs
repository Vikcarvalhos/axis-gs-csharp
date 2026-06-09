namespace SpaceImpactIntelligence.ApiService.Validation;

public record ValidationError(string Field, string Message);

public record ValidationResult(bool IsValid, IReadOnlyList<ValidationError> Errors)
{
    public static ValidationResult Success() => new(true, Array.Empty<ValidationError>());

    public static ValidationResult Failure(IReadOnlyList<ValidationError> errors) => new(false, errors);

    public static ValidationResult Failure(string field, string message) =>
        new(false, new[] { new ValidationError(field, message) });
}
