namespace SpaceImpactIntelligence.ApiService.Validation;

public static class PasswordValidator
{
    public const int MinLength = 8;
    public const int MaxLength = 128;
    public const string Field = "Password";

    public static ValidationResult Validate(string? password)
    {
        var length = password?.Length ?? 0;

        if (length < MinLength || length > MaxLength)
        {
            return ValidationResult.Failure(
                Field,
                $"Password must be between {MinLength} and {MaxLength} characters.");
        }

        return ValidationResult.Success();
    }
}
