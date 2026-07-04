using Npgsql;

namespace ConfigurationReader.Storage;

internal sealed class PostgreSqlConfigurationStore
{
    private const string SelectActiveConfigurationsSql = """
        SELECT id, name, type, value, is_active, application_name
        FROM configurations
        WHERE application_name = @applicationName AND is_active = TRUE
        ORDER BY id;
        """;

    private readonly string _connectionString;

    public PostgreSqlConfigurationStore(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<IReadOnlyList<ConfigurationRecord>> GetActiveRecordsAsync(
        string applicationName,
        CancellationToken cancellationToken)
    {
        var records = new List<ConfigurationRecord>();

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var command = new NpgsqlCommand(SelectActiveConfigurationsSql, connection);
        command.Parameters.AddWithValue("applicationName", applicationName);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            records.Add(new ConfigurationRecord(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetBoolean(4),
                reader.GetString(5)));
        }

        return records;
    }
}
