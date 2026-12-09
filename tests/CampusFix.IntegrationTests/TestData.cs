namespace CampusFix.IntegrationTests;

internal static class TestData
{
    private static readonly string Suffix = Guid.NewGuid().ToString("N")[..10];

    public static string Reporter => $"reporter-{Suffix}@example.test";
    public static string Other => $"other-{Suffix}@example.test";
    public static string Reviewer => $"reviewer-{Suffix}@example.test";
    public static string Technician => $"technician-{Suffix}@example.test";
    public static string SecondTechnician => $"technician2-{Suffix}@example.test";
    public static string CampusCode => $"TEST-{Suffix}";
    public static string CampusName => $"Synthetic integration campus {Suffix}";
    public static string LocationName => $"Synthetic test building {Suffix}";
    public static string CategoryName => $"Electrical test {Suffix}";
}
