using SpaceImpactIntelligence.ApiService.DTOs;
using SpaceImpactIntelligence.ApiService.Interfaces;

namespace SpaceImpactIntelligence.ApiService.Validation;

public class UserValidator
{
    public const int NameMaxLength = 200;
    public const int EmailMaxLength = 256;

    public const string NameField = "Name";
    public const string EmailField = "Email";
    public const string RoleField = "Role";
    public const string PasswordField = "Password";

    private static readonly string[] ValidRoles = { "Administrator", "Researcher" };

    private readonly IUserRepository _userRepository;

    public UserValidator(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<ValidationResult> ValidateAsync(CreateUserDto user, int? excludingUserId = null)
    {
        ArgumentNullException.ThrowIfNull(user);

        var errors = new List<ValidationError>();

        if (string.IsNullOrWhiteSpace(user.Name) || user.Name.Length > NameMaxLength)
        {
            errors.Add(new ValidationError(NameField, $"Name must contain at least one non-whitespace character and be at most {NameMaxLength} characters."));
        }

        var emailWellFormed = IsWellFormedEmail(user.Email);
        if (!emailWellFormed || user.Email!.Length > EmailMaxLength)
        {
            errors.Add(new ValidationError(EmailField, $"Email must be well-formed (a non-empty local part and domain separated by a single @) and at most {EmailMaxLength} characters."));
        }
        else if (await _userRepository.EmailExistsAsync(user.Email, excludingUserId))
        {
            errors.Add(new ValidationError(EmailField, "Email is already used by another user."));
        }

        if (!ValidRoles.Contains(user.Role))
        {
            errors.Add(new ValidationError(RoleField, "Role must be either Administrator or Researcher."));
        }

        var passwordResult = PasswordValidator.Validate(user.Password);
        if (!passwordResult.IsValid)
        {
            errors.AddRange(passwordResult.Errors);
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }

    public static bool IsWellFormedEmail(string? email)
    {
        if (string.IsNullOrEmpty(email))
        {
            return false;
        }

        var atIndex = email.IndexOf('@');
        if (atIndex <= 0 || atIndex != email.LastIndexOf('@') || atIndex == email.Length - 1)
        {
            return false;
        }

        return true;
    }
}
