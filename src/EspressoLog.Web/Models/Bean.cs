namespace EspressoLog.Web.Models;

/// <summary>
/// Eine Kaffeesorte eines Rösters. Bleibt über Nachkäufe hinweg bestehen –
/// das Röstdatum hängt an der jeweiligen <see cref="BeanBatch"/>.
/// </summary>
public sealed class Bean
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Roaster { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    /// <summary>"Röster – Name" bzw. nur der Name, wenn kein Röster hinterlegt ist.</summary>
    public string DisplayName =>
        string.IsNullOrWhiteSpace(Roaster) ? Name : $"{Roaster} – {Name}";
}
