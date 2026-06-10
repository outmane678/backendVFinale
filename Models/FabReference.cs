namespace backendVFinale.Models;

public class FabReference
{
    public int ReferenceId { get; set; }
    public int FabricationId { get; set; }
    public byte NumReference { get; set; }
    public string? ArticleReference { get; set; }
    public double? QuantiteProduite { get; set; }

    public Fabrication Fabrication { get; set; } = null!;
}
