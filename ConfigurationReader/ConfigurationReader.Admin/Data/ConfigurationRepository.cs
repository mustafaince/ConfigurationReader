using ConfigurationReaderAdmin.Models;
using Npgsql;

namespace ConfigurationReaderAdmin.Data;

public sealed class ConfigurationRepository
{
    private const string SelectConfigurationsSql = """
        SELECT
            id,
            name,
            type,
            value,
            is_active,
            application_name,
            to_char(updated_at AT TIME ZONE 'UTC', 'YYYY-MM-DD"T"HH24:MI:SS.US"Z"') AS updated_at_token,
            to_char(updated_at AT TIME ZONE 'UTC', 'YYYY-MM-DD HH24:MI:SS') AS updated_at_display
        FROM configurations
        ORDER BY application_name, name;
        """;

    private const string InsertConfigurationSql = """
        INSERT INTO configurations (name, type, value, is_active, application_name, updated_at)
        VALUES (@name, @type, @value, @isActive, @applicationName, NOW())
        RETURNING id;
        """;

    private const string UpdateConfigurationSql = """
        UPDATE configurations
        SET
            name = @name,
            type = @type,
            value = @value,
            is_active = @isActive,
            application_name = @applicationName,
            updated_at = NOW()
        WHERE id = @id AND updated_at = CAST(@updatedAtToken AS timestamptz);
        """;

    private readonly NpgsqlDataSource _dataSource;

    public ConfigurationRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<IReadOnlyList<ConfigurationItem>> ListAsync(CancellationToken cancellationToken)
    {
        var items = new List<ConfigurationItem>();

        await using var command = _dataSource.CreateCommand(SelectConfigurationsSql);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(new ConfigurationItem(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetBoolean(4),
                reader.GetString(5),
                reader.GetString(6),
                reader.GetString(7)));
        }

        return items;
    }

    public async Task<long> CreateAsync(CreateConfigurationInput input, CancellationToken cancellationToken)
    {
        Validate(input.Type, input.Value);

        await using var command = _dataSource.CreateCommand(InsertConfigurationSql);
        AddCommonParameters(command, input.Name, input.Type, input.Value, input.IsActive, input.ApplicationName);

        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return (long)result!;
    }

    public async Task<bool> UpdateAsync(UpdateConfigurationInput input, CancellationToken cancellationToken)
    {
        Validate(input.Type, input.Value);

        await using var command = _dataSource.CreateCommand(UpdateConfigurationSql);
        command.Parameters.AddWithValue("id", input.Id);
        command.Parameters.AddWithValue("updatedAtToken", input.UpdatedAtToken);
        AddCommonParameters(command, input.Name, input.Type, input.Value, input.IsActive, input.ApplicationName);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return affectedRows == 1;
    }

    private static void AddCommonParameters(
        NpgsqlCommand command,
        string name,
        string type,
        string value,
        bool isActive,
        string applicationName)
    {
        command.Parameters.AddWithValue("name", name.Trim());
        command.Parameters.AddWithValue("type", type.Trim().ToLowerInvariant());
        command.Parameters.AddWithValue("value", value.Trim());
        command.Parameters.AddWithValue("isActive", isActive);
        command.Parameters.AddWithValue("applicationName", applicationName.Trim());
    }

    private static void Validate(string type, string value)
    {
        if (!ConfigurationType.IsSupported(type))
        {
            throw new InvalidOperationException($"Unsupported configuration type '{type}'.");
        }

        switch (type.Trim().ToLowerInvariant())
        {
            case "string":
                return;
            case "int":
                _ = int.Parse(value);
                return;
            case "double":
                _ = double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                return;
            case "bool":
                _ = ParseBool(value);
                return;
            default:
                throw new InvalidOperationException($"Unsupported configuration type '{type}'.");
        }
    }

    private static bool ParseBool(string value)
    {
        return value.Trim().ToLowerInvariant() switch
        {
            "1" or "true" or "yes" or "y" or "on" => true,
            "0" or "false" or "no" or "n" or "off" => false,
            _ => bool.Parse(value)
        };
    }
}
