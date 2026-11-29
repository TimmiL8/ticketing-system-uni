using Npgsql;

namespace TicketingSystem.Infrastructure.Data;

/// <summary>
/// Render передає адресу бази у форматі URL (postgres://user:password@host:port/database),
/// а Npgsql очікує формат «ключ=значення». Метод перетворює URL і залишає звичайний рядок без змін,
/// тому в Program.cs досить одного виклику GetConnectionString("DefaultConnection").
/// </summary>
public static class PostgresConnection
{
    public static string Normalize(string connectionString)
    {
        if (!connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            return connectionString.Contains("GSS", StringComparison.OrdinalIgnoreCase)
                ? connectionString
                : WithoutGss(new NpgsqlConnectionStringBuilder(connectionString));

        var uri = new Uri(connectionString);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort || uri.Port <= 0 ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : null,
            // Зовнішня адреса Render (*.render.com) приймає лише TLS; внутрішня мережа – без нього
            SslMode = uri.Host.EndsWith(".render.com", StringComparison.OrdinalIgnoreCase) ? SslMode.Require : SslMode.Prefer
        };
        return WithoutGss(builder);
    }

    /// <summary>Kerberos (GSS) не використовується, тому Npgsql не шукатиме бібліотеку libgssapi в контейнері.</summary>
    private static string WithoutGss(NpgsqlConnectionStringBuilder builder)
    {
        builder.GssEncryptionMode = GssEncryptionMode.Disable;
        return builder.ConnectionString;
    }

    /// <summary>Опис підключення для журналу: сервер і база, без користувача та пароля.</summary>
    public static string Describe(string connectionString)
    {
        var b = new NpgsqlConnectionStringBuilder(connectionString);
        return $"{b.Host}/{b.Database}";
    }
}
