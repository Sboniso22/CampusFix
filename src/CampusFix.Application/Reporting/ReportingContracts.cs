using System.Security.Cryptography;
using System.Text;

namespace CampusFix.Application.Reporting;

public static class ReportReferenceGenerator
{
    private const string Alphabet = "23456789ABCDEFGHJKMNPQRSTVWXYZ";

    public static string Generate(DateTimeOffset instantUtc)
    {
        var suffix = new StringBuilder(10);
        for (var index = 0; index < 10; index++)
        {
            suffix.Append(Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)]);
        }

        return $"CF-{instantUtc.UtcDateTime:yyyy}-{suffix}";
    }
}

public sealed record CreateReportCommand(
    string ReporterId,
    int CampusId,
    int LocationId,
    int FaultCategoryId,
    string Description);

public sealed record ReportStatusItem(
    string Status,
    DateTimeOffset ChangedAtUtc,
    string ChangedByUserId,
    string? Note);

public sealed record ReportDetails(
    long Id,
    string Reference,
    string Description,
    int CampusId,
    string CampusName,
    int LocationId,
    string LocationName,
    int FaultCategoryId,
    string CategoryName,
    DateTimeOffset SubmittedAtUtc,
    string CurrentStatus,
    IReadOnlyList<ReportStatusItem> History);

public interface IReportService
{
    Task<IReadOnlyList<CampusOption>> GetCampusesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<LocationOption>> GetLocationsAsync(
        int campusId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CategoryOption>> GetCategoriesAsync(CancellationToken cancellationToken);

    Task<string> CreateAsync(CreateReportCommand command, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReportListItem>> GetMineAsync(
        string reporterId,
        CancellationToken cancellationToken);

    Task<ReportDetails?> GetMineByIdAsync(
        long id,
        string reporterId,
        CancellationToken cancellationToken);

    Task<ReportDetails?> GetMineByReferenceAsync(
        string reference,
        string reporterId,
        CancellationToken cancellationToken);
}

public sealed record CampusOption(int Id, string Name);

public sealed record LocationOption(int Id, string Name);

public sealed record CategoryOption(int Id, string Name);

public sealed record ReportListItem(
    long Id,
    string Reference,
    string Category,
    string Location,
    DateTimeOffset SubmittedAtUtc,
    string Status);
