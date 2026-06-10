namespace backendVFinale.DTOs.Analytics;

// ─── Groupement générique (label / valeur / count) ─────────────────────────
public class GroupValueDto
{
    public string Label { get; set; } = "";
    public double Value { get; set; }
    public int    Count { get; set; }
}

// ─── KPIs ──────────────────────────────────────────────────────────────────
public class ProductionKpiDto
{
    public double             Total          { get; set; }
    public double             AvgPerDay      { get; set; }
    public double             AvgPerEmployee { get; set; }
    public int                NbDays         { get; set; }
    public int                NbEmployees    { get; set; }
    public List<GroupValueDto> ByEquipe      { get; set; } = [];
    public List<GroupValueDto> BySecteur     { get; set; } = [];
}

public class RetardKpiDto
{
    public int                Count         { get; set; }
    public double             Avg           { get; set; }
    public double             Max           { get; set; }
    public double             TauxEmployes  { get; set; }
    public double             TauxJournees  { get; set; }
    public List<GroupValueDto> ByEquipe     { get; set; } = [];
    public List<GroupValueDto> BySecteur    { get; set; } = [];
}

public class AbsenceKpiDto
{
    public int                Count       { get; set; }
    public double             Taux        { get; set; }
    public int                NjCount     { get; set; }
    public double             DureeNjMoy  { get; set; }
    public List<GroupValueDto> ByEquipe   { get; set; } = [];
    public List<GroupValueDto> BySecteur  { get; set; } = [];
}

public class PresenceKpiDto
{
    public double             Avg       { get; set; }
    public double             Taux      { get; set; }
    public List<GroupValueDto> ByEquipe  { get; set; } = [];
    public List<GroupValueDto> BySecteur { get; set; } = [];
}

public class OvertimeKpiDto
{
    public double             Total     { get; set; }
    public double             Avg       { get; set; }
    public List<GroupValueDto> ByEquipe  { get; set; } = [];
    public List<GroupValueDto> BySecteur { get; set; } = [];
}

public class TrsKpiDto
{
    public double             Avg       { get; set; }
    public List<GroupValueDto> ByEquipe  { get; set; } = [];
    public List<GroupValueDto> BySecteur { get; set; } = [];
}

public class RebutKpiDto
{
    public double             TotalQte  { get; set; }
    public double             TauxMoy   { get; set; }
    public List<GroupValueDto> ByEquipe  { get; set; } = [];
    public List<GroupValueDto> BySecteur { get; set; } = [];
}

public class PerformanceKpiDto
{
    public double             Taux      { get; set; }   // production / objectif * 100
    public List<GroupValueDto> ByEquipe  { get; set; } = [];
    public List<GroupValueDto> BySecteur { get; set; } = [];
}

public class PannesKpiDto
{
    public double             TotalPannes { get; set; }
    public double             MoyParJour  { get; set; }
    public List<GroupValueDto> ByEquipe    { get; set; } = [];
    public List<GroupValueDto> BySecteur   { get; set; } = [];
}

public class KpisDto
{
    public ProductionKpiDto?  Production  { get; set; }
    public RetardKpiDto?      Retard      { get; set; }
    public AbsenceKpiDto?     Absence     { get; set; }
    public PresenceKpiDto?    Presence    { get; set; }
    public OvertimeKpiDto?    Overtime    { get; set; }
    public TrsKpiDto?         Trs         { get; set; }
    public RebutKpiDto?       Rebut       { get; set; }
    public PerformanceKpiDto? Performance { get; set; }
    public PannesKpiDto?      Pannes      { get; set; }
}

// ─── Analyses avancées ─────────────────────────────────────────────────────
public class ScatterPointDto
{
    public double X { get; set; }
    public double Y { get; set; }
}

public class TrancheRetardDto
{
    public string Label      { get; set; } = "";
    public int    Count      { get; set; }
    public double AvgProd    { get; set; }
    public double AvgPres    { get; set; }
    public double AvgOT      { get; set; }
    public double Efficacite { get; set; }
}

public class ImpactRetardDto
{
    public double                 ProdSansRetard { get; set; }
    public double                 ProdAvecRetard { get; set; }
    public double                 Perte          { get; set; }
    public double                 SeuilCritique  { get; set; }
    public List<ScatterPointDto>  Scatter        { get; set; } = [];
    public List<TrancheRetardDto> Tranches       { get; set; } = [];
}

public class EquipeAnalyseDto
{
    public string Label        { get; set; } = "";
    public int    Count        { get; set; }
    public double ProdTotal    { get; set; }
    public double AvgProd      { get; set; }
    public double AvgObjectif  { get; set; }
    public double AvgPerf      { get; set; }
    public double TauxAbsence  { get; set; }
    public double RetardMoy    { get; set; }
    public double PresenceMoy  { get; set; }
    public double OvertimeMoy  { get; set; }
    public double TauxRetard   { get; set; }
    public double Stabilite    { get; set; }
}

public class SecteurAnalyseDto
{
    public string Label          { get; set; } = "";
    public int    Count          { get; set; }
    public double ProdTotal      { get; set; }
    public double AvgProd        { get; set; }
    public double TauxAbsence    { get; set; }
    public double RetardMoy      { get; set; }
    public double PresenceMoy    { get; set; }
    public double OvertimeTotal  { get; set; }
    public double TauxRetard     { get; set; }
    public double DependanceOT   { get; set; }
    public double Stabilite      { get; set; }
}

public class MonthlyDto
{
    public string Label       { get; set; } = "";
    public double Production  { get; set; }
    public double RetardMoy   { get; set; }
    public double TauxAbsence { get; set; }
    public double Overtime    { get; set; }
    public double PresenceMoy { get; set; }
    public int    NbEmployes  { get; set; }
}

public class TemporelDto
{
    public List<MonthlyDto> Monthly { get; set; } = [];
}

public class ScoreDetailDto
{
    public double Productivite { get; set; }
    public double Stabilite    { get; set; }
    public double AntiRetard   { get; set; }
    public double Assiduite    { get; set; }
    public double Presence     { get; set; }
}

public class EmployeAnalyseDto
{
    public string       Matricule    { get; set; } = "";
    public string       Fonction     { get; set; } = "";
    public string       Equipe       { get; set; } = "";
    public string       Secteur      { get; set; } = "";
    public int          NbJours      { get; set; }
    public double       AvgProd      { get; set; }
    public double       AvgPres      { get; set; }
    public double       AvgRet       { get; set; }
    public double       FreqRet      { get; set; }
    public double       TauxAbs      { get; set; }
    public double       AvgOT        { get; set; }
    public double       FreqOT       { get; set; }
    public double       CvProd       { get; set; }
    public double       IndProd      { get; set; }
    public double       ProdPct      { get; set; }
    public double       ProdPerc     { get; set; }
    public double       Score        { get; set; }
    public string       Categorie    { get; set; } = "";
    public string       NiveauRisque { get; set; } = "";
    public string       CauseSucces  { get; set; } = "";
    public string       CausePb      { get; set; } = "";
    public ScoreDetailDto ScoreDetail { get; set; } = new();
}

public class StabiliteDto
{
    public double Global { get; set; }
}

public class AnalysesDto
{
    public ImpactRetardDto?         ImpactRetard { get; set; }
    public List<EquipeAnalyseDto>   Equipes      { get; set; } = [];
    public List<SecteurAnalyseDto>  Secteurs     { get; set; } = [];
    public TemporelDto?             Temporel     { get; set; }
    public List<EmployeAnalyseDto>  Employes     { get; set; } = [];
    public StabiliteDto?            Stabilite    { get; set; }
}

// ─── Insight ───────────────────────────────────────────────────────────────
public class InsightDto
{
    public string Type     { get; set; } = "";
    public string Icon     { get; set; } = "";
    public string Title    { get; set; } = "";
    public string Message  { get; set; } = "";
    public int    Priority { get; set; }
}

// ─── Réponse complète analytics ───────────────────────────────────────────
public class AnalyticsMetaDto
{
    public int    RecordCount { get; set; }
    public long   DurationMs  { get; set; }
    public string StartDate   { get; set; } = "";
    public string EndDate     { get; set; } = "";
}

public class AnalyticsResponseDto
{
    public bool             Success  { get; set; } = true;
    public KpisDto?         Kpis     { get; set; }
    public AnalysesDto?     Analyses { get; set; }
    public List<InsightDto> Insights { get; set; } = [];
    public AnalyticsMetaDto? Meta    { get; set; }
}

// ─── Filtre analytics ──────────────────────────────────────────────────────
public class AnalyticsFilterDto
{
    public string? StartDate   { get; set; }
    public string? EndDate     { get; set; }
    public string? Equipe      { get; set; }
    public string? Fonction    { get; set; }
    public string? Uap         { get; set; }
    public string? Secteur     { get; set; }
    public string? Departement { get; set; }
    public string? Activite    { get; set; }   // code activité : ASS, EMB…
}
