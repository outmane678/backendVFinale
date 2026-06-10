namespace backendVFinale.Models;

public class FabRebut
{
    public int RebutId { get; set; }
    public int FabricationId { get; set; }
    public byte TypeRebut { get; set; }
    public byte NumReference { get; set; }
    public double QuantiteRebut { get; set; }

    public Fabrication Fabrication { get; set; } = null!;
}
