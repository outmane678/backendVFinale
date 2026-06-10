namespace backendVFinale.Models;

public class Fabrication
{
    public int FabricationId { get; set; }
    public string SecteurCode { get; set; } = null!;
    public int IdOfSource { get; set; }
    public DateOnly DateCpt { get; set; }
    public string NumOf { get; set; } = null!;
    public DateTime? HeureDebut { get; set; }
    public string Periode { get; set; } = null!;
    public int? PdcId { get; set; }
    public int? GammeId { get; set; }
    public int? SuperviseurId { get; set; }
    public string Equipe { get; set; } = null!;
    public double? NbRegleur { get; set; }
    public double? NbOperateur { get; set; }
    public double? Chafab { get; set; }
    public string? Remarque { get; set; }

    public double Tfonct { get; set; }
    public double Tdnet { get; set; }
    public double Tdreu { get; set; }
    public double Tdpau { get; set; }
    public double Tdsch { get; set; }
    public double Tdmet { get; set; }
    public double Tdmap { get; set; }
    public double Tdmai { get; set; }
    public double Tiene { get; set; }
    public double Tiper { get; set; }
    public double Tiqua { get; set; }
    public double Timat { get; set; }
    public double Timet { get; set; }
    public double Tibob { get; set; }
    public double Nbchgbob { get; set; }
    public double Tpchg { get; set; }
    public double Tpreg { get; set; }
    public double Tpout { get; set; }
    public double Tponc { get; set; }
    public double Tppan { get; set; }
    public double Grpan { get; set; }
    public double Taqrqc { get; set; }

    public double? NbPannes { get; set; }
    public string? EtatOutil { get; set; }
    public double? ChafabTheo { get; set; }
    public string? TypeArticle { get; set; }
    public double? CadenceReference { get; set; }
    public double? Cadence1ref { get; set; }
    public double? NbRefCycle { get; set; }
    public double? NbEmpr { get; set; }
    public string? PdcSap { get; set; }
    public string? Uap { get; set; }
    public string? Zap { get; set; }
    public double? ModTh { get; set; }
    public string? NumeroOp { get; set; }
    public decimal? PrixStandard { get; set; }
    public string? ProjetLie { get; set; }
    public string? NumDossier { get; set; }
    public string? NumOutil { get; set; }
    public double? Objectif { get; set; }

    public Secteur SecteurNav { get; set; } = null!;
    public Pdc? PdcNav { get; set; }
    public Gamme? GammeNav { get; set; }
    public Superviseur? SuperviseurNav { get; set; }

    public ICollection<FabReference> References { get; set; } = [];
    public ICollection<FabRebut> Rebuts { get; set; } = [];
    public ICollection<FabMod> Mods { get; set; } = [];
}
