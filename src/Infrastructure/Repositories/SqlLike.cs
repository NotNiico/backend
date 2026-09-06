namespace Infrastructure.Repositories;

internal static class SqlLike
{
    public static string Contains(string term) =>
        $"%{term.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]")}%";
}
