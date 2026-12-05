namespace CampusFix.Domain.Common;

/// <summary>Contract for domain records whose creation and update times are audited.</summary>
public interface IAuditableEntity
{
    DateTimeOffset CreatedAtUtc { get; set; }

    DateTimeOffset? UpdatedAtUtc { get; set; }
}
