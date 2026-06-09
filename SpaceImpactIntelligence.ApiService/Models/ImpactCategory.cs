namespace SpaceImpactIntelligence.ApiService.Models;

public class ImpactCategory
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public ICollection<Technology> Technologies { get; set; } = new List<Technology>();

    public ICollection<ImpactRelation> ImpactRelations { get; set; } = new List<ImpactRelation>();
}
