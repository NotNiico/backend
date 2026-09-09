namespace Infrastructure.Repositories;

internal static class SqlLike
{
    public const string Insensitive = "COLLATE Modern_Spanish_CI_AI LIKE";

    public static string Contains(string term) =>
        $"%{term.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]")}%";
}
