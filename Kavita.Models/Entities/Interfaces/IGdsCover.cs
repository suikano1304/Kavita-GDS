namespace Kavita.Models.Entities.Interfaces;
public interface IGdsCover : IHasLockableCoverImageFile
{
    string? CoverImage { get; set; }
    string PrimaryColor { get; set; }
    string SecondaryColor { get; set; }
}
