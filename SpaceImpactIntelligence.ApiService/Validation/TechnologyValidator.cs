using SpaceImpactIntelligence.ApiService.DTOs;
using SpaceImpactIntelligence.ApiService.Interfaces;

namespace SpaceImpactIntelligence.ApiService.Validation;

public class TechnologyValidator
{
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 1000;
    public const int SpaceMissionMaxLength = 200;
    public const int MinCreationYear = 1957;

    public const string NameField = "Name";
    public const string DescriptionField = "Description";
    public const string SpaceMissionField = "SpaceMission";
    public const string CreationYearField = "CreationYear";
    public const string CategoryIdField = "CategoryId";

    private readonly IImpactCategoryRepository _categoryRepository;

    public TechnologyValidator(IImpactCategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<ValidationResult> ValidateAsync(CreateTechnologyDto technology)
    {
        ArgumentNullException.ThrowIfNull(technology);

        var errors = new List<ValidationError>();

        if (string.IsNullOrEmpty(technology.Name))
        {
            errors.Add(new ValidationError(NameField, "Name must be non-empty."));
        }
        else if (technology.Name.Length > NameMaxLength)
        {
            errors.Add(new ValidationError(NameField, $"Name must be at most {NameMaxLength} characters."));
        }

        if (technology.Description is { Length: > DescriptionMaxLength })
        {
            errors.Add(new ValidationError(DescriptionField, $"Description must be at most {DescriptionMaxLength} characters."));
        }

        if (technology.SpaceMission is { Length: > SpaceMissionMaxLength })
        {
            errors.Add(new ValidationError(SpaceMissionField, $"SpaceMission must be at most {SpaceMissionMaxLength} characters."));
        }

        var currentYear = DateTime.UtcNow.Year;
        if (technology.CreationYear < MinCreationYear || technology.CreationYear > currentYear)
        {
            errors.Add(new ValidationError(CreationYearField, $"CreationYear must be between {MinCreationYear} and {currentYear} inclusive."));
        }

        var category = await _categoryRepository.GetByIdAsync(technology.CategoryId);
        if (category is null)
        {
            errors.Add(new ValidationError(CategoryIdField, "CategoryId must reference an existing impact category."));
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}
