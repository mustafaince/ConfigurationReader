using System.Globalization;

namespace ConfigurationReader;

internal static class ConfigurationValueConverter
{
    public static T ConvertTo<T>(ConfigurationRecord record)
    {
        var targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        var normalizedType = NormalizeType(record.Type);

        try
        {
            object value = normalizedType switch
            {
                "string" => ConvertString(record.Value, targetType),
                "int" => ConvertInt(record.Value, targetType),
                "double" => ConvertDouble(record.Value, targetType),
                "bool" => ConvertBool(record.Value, targetType),
                _ => throw new ConfigurationValueConversionException(
                    record.Name,
                    record.Type,
                    typeof(T),
                    $"Unsupported configuration type '{record.Type}'.")
            };

            return (T)value;
        }
        catch (ConfigurationValueConversionException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new ConfigurationValueConversionException(
                record.Name,
                record.Type,
                typeof(T),
                exception.Message,
                exception);
        }
    }

    private static object ConvertString(string value, Type targetType)
    {
        if (targetType == typeof(string))
        {
            return value;
        }

        if (targetType.IsEnum)
        {
            return Enum.Parse(targetType, value, ignoreCase: true);
        }

        throw Incompatible("string", targetType);
    }

    private static object ConvertInt(string value, Type targetType)
    {
        var parsed = int.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture);

        if (targetType == typeof(int))
        {
            return parsed;
        }

        if (targetType == typeof(long) || targetType == typeof(short) || targetType == typeof(byte))
        {
            return System.Convert.ChangeType(parsed, targetType, CultureInfo.InvariantCulture);
        }

        throw Incompatible("int", targetType);
    }

    private static object ConvertDouble(string value, Type targetType)
    {
        var parsed = double.Parse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture);

        if (targetType == typeof(double))
        {
            return parsed;
        }

        if (targetType == typeof(float) || targetType == typeof(decimal))
        {
            return System.Convert.ChangeType(parsed, targetType, CultureInfo.InvariantCulture);
        }

        throw Incompatible("double", targetType);
    }

    private static object ConvertBool(string value, Type targetType)
    {
        if (targetType != typeof(bool))
        {
            throw Incompatible("bool", targetType);
        }

        return value.Trim().ToLowerInvariant() switch
        {
            "1" or "true" or "yes" or "y" or "on" => true,
            "0" or "false" or "no" or "n" or "off" => false,
            _ => bool.Parse(value)
        };
    }

    private static string NormalizeType(string type)
    {
        return type.Trim().ToLowerInvariant() switch
        {
            "integer" => "int",
            "int32" => "int",
            "boolean" => "bool",
            "float" => "double",
            "decimal" => "double",
            var normalized => normalized
        };
    }

    private static ConfigurationValueConversionException Incompatible(string sourceType, Type targetType)
    {
        return new ConfigurationValueConversionException(
            string.Empty,
            sourceType,
            targetType,
            $"Configuration type '{sourceType}' cannot be read as '{targetType.Name}'.");
    }
}
