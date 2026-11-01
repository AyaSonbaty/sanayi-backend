namespace Sanayi.Domain.Entities;

public class Category
{
    public Guid Id { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Material Symbols Rounded ligature name, for example "plumbing".</summary>
    public string IconName { get; set; } = string.Empty;

    /// <summary>Base categories keep their fixed icon.</summary>
    public bool IsBase { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}
