using Microsoft.EntityFrameworkCore;
using backendVFinale.Models;

namespace backendVFinale.Data;

public class GmdDbContext : DbContext
{
    public GmdDbContext(DbContextOptions<GmdDbContext> options) : base(options) { }

    public DbSet<Activite> Activites => Set<Activite>();
    public DbSet<Secteur> Secteurs => Set<Secteur>();
    public DbSet<Calendrier> Calendriers => Set<Calendrier>();
    public DbSet<Pdc> Pdcs => Set<Pdc>();
    public DbSet<Gamme> Gammes => Set<Gamme>();
    public DbSet<Superviseur> Superviseurs => Set<Superviseur>();
    public DbSet<Fabrication> Fabrications => Set<Fabrication>();
    public DbSet<FabReference> FabReferences => Set<FabReference>();
    public DbSet<FabRebut> FabRebuts => Set<FabRebut>();
    public DbSet<FabMod> FabMods => Set<FabMod>();
    public DbSet<ImportLog> ImportLogs => Set<ImportLog>();
    public DbSet<Source> Sources => Set<Source>();
    public DbSet<Credential> Credentials => Set<Credential>();
    public DbSet<DataDictionary> DataDictionaries => Set<DataDictionary>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // DIM_ACTIVITE
        mb.Entity<Activite>(e =>
        {
            e.ToTable("DIM_ACTIVITE");
            e.HasKey(x => x.ActiviteCode);
            e.Property(x => x.ActiviteCode).HasColumnName("Activite_Code").HasMaxLength(3);
            e.Property(x => x.ActiviteLibelle).HasColumnName("Activite_Libelle").HasMaxLength(50);
        });

        // DIM_SECTEUR
        mb.Entity<Secteur>(e =>
        {
            e.ToTable("DIM_SECTEUR");
            e.HasKey(x => x.SecteurCode);
            e.Property(x => x.SecteurCode).HasColumnName("Secteur_Code").HasMaxLength(10);
            e.Property(x => x.SecteurLibelle).HasColumnName("Secteur_Libelle").HasMaxLength(50);
            e.Property(x => x.ActiviteCode).HasColumnName("Activite_Code").HasMaxLength(3);
            e.HasOne(x => x.Activite).WithMany(a => a.Secteurs).HasForeignKey(x => x.ActiviteCode);
        });

        // DIM_CALENDRIER
        mb.Entity<Calendrier>(e =>
        {
            e.ToTable("DIM_CALENDRIER");
            e.HasKey(x => x.DateCalendrier);
            e.Property(x => x.DateCalendrier)
                .HasColumnName("Date_Calendrier")
                .HasConversion(
                    v => v.ToDateTime(TimeOnly.MinValue),
                    v => DateOnly.FromDateTime(v));
            e.Property(x => x.JourSemaine).HasColumnName("Jour_Semaine").HasMaxLength(15);
            e.Property(x => x.Trimestre).HasMaxLength(7);
            e.Property(x => x.Annee).HasMaxLength(6);
            e.Property(x => x.TypeJour).HasColumnName("Type_Jour").HasMaxLength(30);
            e.Property(x => x.Semaine).HasMaxLength(6);
            e.Property(x => x.Mois).HasMaxLength(6);
            e.Property(x => x.Conca).HasMaxLength(8);
            e.Property(x => x.CommentaireJour).HasColumnName("Commentaire_Jour").HasMaxLength(255);
        });

        // DIM_PDC
        mb.Entity<Pdc>(e =>
        {
            e.ToTable("DIM_PDC");
            e.HasKey(x => x.PdcId);
            e.Property(x => x.PdcId).HasColumnName("PDC_ID");
            e.Property(x => x.SecteurCode).HasColumnName("Secteur_Code").HasMaxLength(10);
            e.Property(x => x.PdcProd).HasColumnName("PDC_PROD").HasMaxLength(20);
            e.Property(x => x.PdcSap).HasColumnName("PDC_SAP").HasMaxLength(20);
            e.Property(x => x.Zap).HasMaxLength(50);
            e.Property(x => x.CodeZap).HasColumnName("Code_Zap").HasMaxLength(5);
            e.Property(x => x.Uap).HasColumnName("UAP").HasMaxLength(50);
            e.Property(x => x.Type).HasMaxLength(255);
            e.Property(x => x.Designation).HasMaxLength(255);
            e.Property(x => x.Secteur).HasMaxLength(255);
            e.HasOne(x => x.SecteurNav).WithMany(s => s.Pdcs).HasForeignKey(x => x.SecteurCode);
        });

        // DIM_GAMME
        mb.Entity<Gamme>(e =>
        {
            e.ToTable("DIM_GAMME");
            e.HasKey(x => x.GammeId);
            e.Property(x => x.GammeId).HasColumnName("Gamme_ID");
            e.Property(x => x.SecteurCode).HasColumnName("Secteur_Code").HasMaxLength(10);
            e.Property(x => x.IdGamme).HasColumnName("ID_GAMME").HasMaxLength(255);
            e.Property(x => x.Projet).HasColumnName("PROJET").HasMaxLength(255);
            e.Property(x => x.ArticleIntra1).HasColumnName("ARTICLE_INTRA1").HasMaxLength(255);
            e.Property(x => x.ArticleIntra2).HasColumnName("ARTICLE_INTRA2").HasMaxLength(255);
            e.Property(x => x.ArticleIntra3).HasColumnName("ARTICLE_INTRA3").HasMaxLength(255);
            e.Property(x => x.ArticleIntra4).HasColumnName("ARTICLE_INTRA4").HasMaxLength(255);
            e.Property(x => x.ArticleIntra5).HasColumnName("ARTICLE_INTRA5").HasMaxLength(255);
            e.Property(x => x.Op).HasColumnName("OP").HasMaxLength(255);
            e.Property(x => x.Categorie).HasColumnName("CATEGORIE").HasMaxLength(255);
            e.Property(x => x.IdPdc).HasColumnName("ID_PDC").HasMaxLength(255);
            e.Property(x => x.Uap).HasColumnName("UAP").HasMaxLength(255);
            e.Property(x => x.Uet).HasColumnName("UET").HasMaxLength(255);
            e.Property(x => x.Zap).HasColumnName("ZAP").HasMaxLength(255);
            e.Property(x => x.Mod).HasColumnName("MOD").HasMaxLength(255);
            e.Property(x => x.IdOutil).HasColumnName("ID_OUTIL").HasMaxLength(255);
            e.Property(x => x.NDossier).HasColumnName("N_DOSSIER").HasMaxLength(255);
            e.Property(x => x.CadenceCharge).HasColumnName("CADENCE_CHARGE");
            e.Property(x => x.Cadence).HasColumnName("CADENCE");
            e.Property(x => x.EmprOutil).HasColumnName("EMPR_OUTIL");
            e.Property(x => x.EmprRef).HasColumnName("EMPR_REF");
            e.Property(x => x.PrxStand).HasColumnName("PRX_STAND");
            e.Property(x => x.BaseSaisiActive).HasColumnName("BASE_SAISI_ACTIVE").HasMaxLength(255);
            e.HasOne(x => x.SecteurNav).WithMany(s => s.Gammes).HasForeignKey(x => x.SecteurCode);
        });

        // DIM_SUPERVISEUR
        mb.Entity<Superviseur>(e =>
        {
            e.ToTable("DIM_SUPERVISEUR");
            e.HasKey(x => x.SuperviseurId);
            e.Property(x => x.SuperviseurId).HasColumnName("Superviseur_ID");
            e.Property(x => x.SecteurCode).HasColumnName("Secteur_Code").HasMaxLength(10);
            e.Property(x => x.NomPrenom).HasColumnName("Nom_Prenom").HasMaxLength(255);
            e.Property(x => x.Uap).HasColumnName("UAP").HasMaxLength(255);
            e.HasOne(x => x.SecteurNav).WithMany(s => s.Superviseurs).HasForeignKey(x => x.SecteurCode);
        });

        // FACT_FABRICATION
        mb.Entity<Fabrication>(e =>
        {
            e.ToTable("FACT_FABRICATION");
            e.HasKey(x => x.FabricationId);
            e.Property(x => x.FabricationId).HasColumnName("Fabrication_ID");
            e.Property(x => x.SecteurCode).HasColumnName("Secteur_Code").HasMaxLength(10);
            e.Property(x => x.IdOfSource).HasColumnName("ID_OF_Source");
            e.Property(x => x.DateCpt)
                .HasColumnName("Date_Cpt")
                .HasConversion(
                    v => v.ToDateTime(TimeOnly.MinValue),
                    v => DateOnly.FromDateTime(v));
            e.Property(x => x.NumOf).HasColumnName("Num_OF").HasMaxLength(255);
            e.Property(x => x.HeureDebut).HasColumnName("Heure_Debut");
            e.Property(x => x.Periode).HasMaxLength(255);
            e.Property(x => x.PdcId).HasColumnName("PDC_ID");
            e.Property(x => x.GammeId).HasColumnName("Gamme_ID");
            e.Property(x => x.SuperviseurId).HasColumnName("Superviseur_ID");
            e.Property(x => x.Equipe).HasMaxLength(255);
            e.Property(x => x.NbRegleur).HasColumnName("NB_Regleur");
            e.Property(x => x.NbOperateur).HasColumnName("NB_Operateur");
            e.Property(x => x.Tfonct).HasColumnName("TFONCT");
            e.Property(x => x.Tdnet).HasColumnName("TDNET");
            e.Property(x => x.Tdreu).HasColumnName("TDREU");
            e.Property(x => x.Tdpau).HasColumnName("TDPAU");
            e.Property(x => x.Tdsch).HasColumnName("TDSCH");
            e.Property(x => x.Tdmet).HasColumnName("TDMET");
            e.Property(x => x.Tdmap).HasColumnName("TDMAP");
            e.Property(x => x.Tdmai).HasColumnName("TDMAI");
            e.Property(x => x.Tiene).HasColumnName("TIENE");
            e.Property(x => x.Tiper).HasColumnName("TIPER");
            e.Property(x => x.Tiqua).HasColumnName("TIQUA");
            e.Property(x => x.Timat).HasColumnName("TIMAT");
            e.Property(x => x.Timet).HasColumnName("TIMET");
            e.Property(x => x.Tibob).HasColumnName("TIBOB");
            e.Property(x => x.Nbchgbob).HasColumnName("NBCHGBOB");
            e.Property(x => x.Tpchg).HasColumnName("TPCHG");
            e.Property(x => x.Tpreg).HasColumnName("TPREG");
            e.Property(x => x.Tpout).HasColumnName("TPOUT");
            e.Property(x => x.Tponc).HasColumnName("TPONC");
            e.Property(x => x.Tppan).HasColumnName("TPPAN");
            e.Property(x => x.Grpan).HasColumnName("GRPAN");
            e.Property(x => x.Taqrqc).HasColumnName("TAQRQC");
            e.Property(x => x.NbPannes).HasColumnName("NB_Pannes");
            e.Property(x => x.EtatOutil).HasColumnName("Etat_Outil").HasMaxLength(255);
            e.Property(x => x.ChafabTheo).HasColumnName("Chafab_Theo");
            e.Property(x => x.TypeArticle).HasColumnName("Type_Article").HasMaxLength(20);
            e.Property(x => x.CadenceReference).HasColumnName("Cadence_Reference");
            e.Property(x => x.Cadence1ref).HasColumnName("Cadence_1ref");
            e.Property(x => x.NbRefCycle).HasColumnName("NbRef_Cycle");
            e.Property(x => x.NbEmpr).HasColumnName("Nb_Empr");
            e.Property(x => x.PdcSap).HasColumnName("PDC_SAP").HasMaxLength(50);
            e.Property(x => x.Uap).HasColumnName("UAP").HasMaxLength(15);
            e.Property(x => x.Zap).HasColumnName("ZAP").HasMaxLength(20);
            e.Property(x => x.ModTh).HasColumnName("MOD_TH");
            e.Property(x => x.NumeroOp).HasColumnName("Numero_OP").HasMaxLength(20);
            e.Property(x => x.PrixStandard).HasColumnName("Prix_Standard").HasColumnType("money");
            e.Property(x => x.ProjetLie).HasColumnName("Projet_Lie").HasMaxLength(100);
            e.Property(x => x.NumDossier).HasColumnName("NUM_DOSSIER").HasMaxLength(100);
            e.Property(x => x.NumOutil).HasColumnName("NUM_OUTIL").HasMaxLength(100);
            e.Property(x => x.Objectif).HasColumnName("OBJECTIF");
            e.HasOne(x => x.SecteurNav).WithMany(s => s.Fabrications).HasForeignKey(x => x.SecteurCode);
            e.HasOne(x => x.PdcNav).WithMany(p => p.Fabrications).HasForeignKey(x => x.PdcId);
            e.HasOne(x => x.GammeNav).WithMany(g => g.Fabrications).HasForeignKey(x => x.GammeId);
            e.HasOne(x => x.SuperviseurNav).WithMany(s => s.Fabrications).HasForeignKey(x => x.SuperviseurId);
        });

        // FACT_FAB_REFERENCE
        mb.Entity<FabReference>(e =>
        {
            e.ToTable("FACT_FAB_REFERENCE");
            e.HasKey(x => x.ReferenceId);
            e.Property(x => x.ReferenceId).HasColumnName("Reference_ID");
            e.Property(x => x.FabricationId).HasColumnName("Fabrication_ID");
            e.Property(x => x.NumReference).HasColumnName("Num_Reference");
            e.Property(x => x.ArticleReference).HasColumnName("Article_Reference").HasMaxLength(255);
            e.Property(x => x.QuantiteProduite).HasColumnName("Quantite_Produite");
            e.HasOne(x => x.Fabrication).WithMany(f => f.References).HasForeignKey(x => x.FabricationId);
        });

        // FACT_FAB_REBUT
        mb.Entity<FabRebut>(e =>
        {
            e.ToTable("FACT_FAB_REBUT");
            e.HasKey(x => x.RebutId);
            e.Property(x => x.RebutId).HasColumnName("Rebut_ID");
            e.Property(x => x.FabricationId).HasColumnName("Fabrication_ID");
            e.Property(x => x.TypeRebut).HasColumnName("Type_Rebut");
            e.Property(x => x.NumReference).HasColumnName("Num_Reference");
            e.Property(x => x.QuantiteRebut).HasColumnName("Quantite_Rebut");
            e.HasOne(x => x.Fabrication).WithMany(f => f.Rebuts).HasForeignKey(x => x.FabricationId);
        });

        // FACT_FAB_MOD
        mb.Entity<FabMod>(e =>
        {
            e.ToTable("FACT_FAB_MOD");
            e.HasKey(x => x.ModId);
            e.Property(x => x.ModId).HasColumnName("Mod_ID");
            e.Property(x => x.FabricationId).HasColumnName("Fabrication_ID");
            e.Property(x => x.SecteurCode).HasColumnName("Secteur_Code").HasMaxLength(10);
            e.Property(x => x.IdModSource).HasColumnName("ID_MOD_Source");
            e.Property(x => x.Matricule).HasMaxLength(4);
            e.Property(x => x.TypeMod).HasColumnName("Type_MOD").HasMaxLength(3);
            e.Property(x => x.Fonction).HasMaxLength(20);
            e.HasOne(x => x.Fabrication).WithMany(f => f.Mods).HasForeignKey(x => x.FabricationId);
            e.HasOne(x => x.SecteurNav).WithMany().HasForeignKey(x => x.SecteurCode).OnDelete(DeleteBehavior.NoAction);
        });

        // IMPORT_LOG
        mb.Entity<ImportLog>(e =>
        {
            e.ToTable("IMPORT_LOG");
            e.HasKey(x => x.Id);
            e.Property(x => x.Status).HasMaxLength(20);
            e.Property(x => x.Trigger).HasMaxLength(20);
            e.Property(x => x.Details).HasMaxLength(1000);
            e.Property(x => x.ErrorMessage).HasMaxLength(2000);
        });

        // SOURCES
        mb.Entity<Source>(e =>
        {
            e.ToTable("Sources");
            e.HasKey(x => x.SourceId);
            e.Property(x => x.SourceId).HasColumnName("source_id");
            e.Property(x => x.Name).HasColumnName("Name").HasMaxLength(255).IsRequired();
            e.Property(x => x.Propos).HasColumnName("propos").HasMaxLength(500);
            e.Property(x => x.Path).HasColumnName("path").HasMaxLength(1000);
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(2000);
            e.Property(x => x.Archived).HasColumnName("Archived").HasDefaultValue(false);
            e.Property(x => x.SiteId).HasColumnName("site_id");
            e.Property(x => x.SecteurCode).HasColumnName("secteur_code").HasMaxLength(50);
            e.Property(x => x.ActiviteCode).HasColumnName("activite_code").HasMaxLength(50);
        });

        // CREDENTIALS
        mb.Entity<Credential>(e =>
        {
            e.ToTable("Credentials");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.User).HasColumnName("user").HasMaxLength(255).IsRequired();
            e.Property(x => x.Password).HasColumnName("password").HasMaxLength(500).IsRequired();
            e.Property(x => x.SourceId).HasColumnName("source_id");
            e.Property(x => x.Type).HasColumnName("type").HasMaxLength(100);
            e.HasOne(x => x.Source).WithMany(s => s.Credentials).HasForeignKey(x => x.SourceId).OnDelete(DeleteBehavior.Cascade);
        });

        // DATA_DICTIONARY
        mb.Entity<DataDictionary>(e =>
        {
            e.ToTable("DataDictionary");
            e.HasKey(x => x.DataDictionaryID);
            e.Property(x => x.DataDictionaryID).HasColumnName("DataDictionaryID");
            e.Property(x => x.EntryDate).HasColumnName("EntryDate");
            e.Property(x => x.EntryBy).HasColumnName("EntryBy").HasMaxLength(100);
            e.Property(x => x.PlantCode).HasColumnName("PlantCode").HasMaxLength(50).IsRequired();
            e.Property(x => x.Purpose).HasColumnName("Purpose").HasMaxLength(100).IsRequired();
            e.Property(x => x.SourceSystem).HasColumnName("SourceSystem").HasMaxLength(100).IsRequired();
            e.Property(x => x.SourceValue).HasColumnName("SourceValue").HasMaxLength(100).IsRequired();
            e.Property(x => x.DepartmentName).HasColumnName("DepartmentName").HasMaxLength(255).IsRequired();
            e.Property(x => x.IsActive).HasColumnName("IsActive").HasDefaultValue(true);
            e.Property(x => x.Notes).HasColumnName("Notes").HasMaxLength(500);
            e.Property(x => x.UpdatedDate).HasColumnName("UpdatedDate");
        });
    }
}
