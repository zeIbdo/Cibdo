namespace Cibdo.Infrastructure.Persistence.Configurations;

internal static class SqlCheck
{
    public static string In<TEnum>(string column)
        where TEnum : struct, Enum
    {
        var values = string.Join(", ", Enum.GetNames<TEnum>().Select(name => $"'{name}'"));
        return $"{column} IN ({values})";
    }
}
