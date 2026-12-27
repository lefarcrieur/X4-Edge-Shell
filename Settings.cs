using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace X4EdgeShell;

public sealed class Settings
{
    /// <summary>Adresse du serveur du mod, telle qu'affichee dans sa console.</summary>
    public string ServerUrl { get; set; } = "http://localhost:8080/";

    /// <summary>Ecran cible : 0 = principal, 1 = deuxieme (l'Edge). -1 = fenetre de selection.</summary>
    public int MonitorIndex { get; set; } = 0;

    /// <summary>Largeur de l'ecran vise (0 = desactive). 2560 pour le Xeneon Edge.</summary>
    public int TargetWidth { get; set; } = 2560;

    /// <summary>Hauteur de l'ecran vise (0 = desactive). 720 pour le Xeneon Edge.</summary>
    public int TargetHeight { get; set; } = 720;

    /// <summary>Afficher la fenetre des le demarrage.</summary>
    public bool ShowOnStart { get; set; } = true;

    /// <summary>Masquer le cockpit quand X4 est au premier plan (voie "a la demande").</summary>
    public bool HideWhenGameFocused { get; set; } = false;

    /// <summary>Debut du nom du processus du jeu.</summary>
    public string TargetProcessName { get; set; } = "X4";

    /// <summary>Dossier contenant X4Telemetry_Server.exe (vide = recherche par nom).</summary>
    /// <summary>Dossier contenant X4Telemetry_Server.exe. Vide = le serveur
    /// est cherche par son nom dans les processus en cours.</summary>
    public string ServerPath { get; set; } = "";

    /// <summary>Arreter le serveur du mod quand on ferme l'application.</summary>
    public bool StopServerOnExit { get; set; } = true;

    /// <summary>Duree d'un appui de touche, en millisecondes.</summary>
    public int KeyHoldMs { get; set; } = 60;

    /// <summary>Frequence de recherche de la fenetre X4, en millisecondes.</summary>
    public int PollIntervalMs { get; set; } = 400;

    [JsonIgnore]
    public static string FileName => "X4EdgeShell.json";

    public static string FilePath =>
        Path.Combine(AppContext.BaseDirectory, FileName);

    private static readonly JsonSerializerOptions Opts = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                var s = JsonSerializer.Deserialize<Settings>(json, Opts);
                if (s is not null) return s;
            }
        }
        catch (Exception ex)
        {
            // Un fichier illisible ne doit pas empecher le demarrage : on repart des defauts.
            System.Diagnostics.Debug.WriteLine($"[X4EdgeShell] Reglages illisibles : {ex.Message}");
        }

        var fresh = new Settings();
        fresh.Save();
        return fresh;
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Opts));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[X4EdgeShell] Reglages non enregistres : {ex.Message}");
        }
    }
}
