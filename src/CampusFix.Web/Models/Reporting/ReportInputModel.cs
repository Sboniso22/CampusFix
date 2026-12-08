using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CampusFix.Web.Models.Reporting;
public sealed class ReportInputModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose a campus.")] public int CampusId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Choose a location.")] public int LocationId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Choose a fault category.")] public int FaultCategoryId { get; set; }
    [Required, StringLength(4000, MinimumLength = 10, ErrorMessage = "Describe the issue using 10 to 4000 characters.")] public string Description { get; set; } = "";
    public IReadOnlyList<SelectListItem> Campuses { get; set; } = [];
    public IReadOnlyList<SelectListItem> Locations { get; set; } = [];
    public IReadOnlyList<SelectListItem> Categories { get; set; } = [];
}
