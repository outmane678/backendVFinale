namespace backendVFinale.Config;

/// <summary>
/// Options de connexion aux bases externes (Production et Pointage).
/// Résolu une seule fois au démarrage via DependencyInjection.AddAppServices().
/// </summary>
public class GmdOptions
{
    public string ProductionConn { get; set; } = string.Empty;
    public string PointageConn   { get; set; } = string.Empty;
}
