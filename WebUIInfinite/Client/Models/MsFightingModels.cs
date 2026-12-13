namespace WebUIInfinite.Client.Models;

public class MsFightingCatalog
{
    public List<MsFightingSeries> Series { get; set; } = new();

    public List<MsFightingSuit> Suits { get; set; } = new();
}

public class MsFightingSeries
{
    public int SeriesId { get; set; }

    public string Logo { get; set; } = string.Empty;
}

public class MsFightingSuit
{
    public string Slug { get; set; } = string.Empty;

    public int SeriesId { get; set; }

    public uint MsId { get; set; }

    public string NameJp { get; set; } = string.Empty;

    public uint Cost { get; set; }

    public string PilotJp { get; set; } = string.Empty;

    public string ModelNumber { get; set; } = string.Empty;

    public string Height { get; set; } = string.Empty;

    public string Weight { get; set; } = string.Empty;

    public string Affiliation { get; set; } = string.Empty;

    public string MsImage { get; set; } = string.Empty;

    public List<MsFightingFormation> Formations { get; set; } = new();
}

public class MsFightingFormation
{
    public string Name { get; set; } = string.Empty;

    public List<MsFightingWeapon> Weapons { get; set; } = new();
}

public class MsFightingWeapon
{
    public string Slot { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public List<string> CmdIcons { get; set; } = new();
}

public class MsFightingLocalization
{
    public Dictionary<string, string> Slots { get; set; } = new();

    public Dictionary<string, string> Affiliations { get; set; } = new();

    public Dictionary<string, string> Formations { get; set; } = new();

    public Dictionary<string, string> Weapons { get; set; } = new();
}
