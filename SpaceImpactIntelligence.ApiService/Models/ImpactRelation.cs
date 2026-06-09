namespace SpaceImpactIntelligence.ApiService.Models;

public class ImpactRelation
{
    public int Id { get; set; }

    public int TechnologyId { get; set; }

    public Technology? Technology { get; set; }

    public int CategoryId { get; set; }

    public ImpactCategory? Category { get; set; }

    public string ImpactLevel { get; set; } = string.Empty;
}
