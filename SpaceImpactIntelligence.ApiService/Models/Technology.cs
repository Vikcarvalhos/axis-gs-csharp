namespace SpaceImpactIntelligence.ApiService.Models;

public class Technology
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? SpaceMission { get; set; }

    public int CreationYear { get; set; }

    public int CategoryId { get; set; }

    public ImpactCategory? Category { get; set; }

    public ICollection<ImpactRelation> ImpactRelations { get; set; } = new List<ImpactRelation>();
}
