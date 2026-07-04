namespace ConfigurationReader.Tests;

public sealed class ConfigurationValueConverterTests
{
    [Theory]
    [InlineData("string", "soty.io")]
    [InlineData("String", "SERVICE-A")]
    public void ConvertTo_ReturnsStringValues(string type, string value)
    {
        var result = global::ConfigurationReader.ConfigurationValueConverter.ConvertTo<string>(
            CreateRecord(type, value));

        Assert.Equal(value, result);
    }

    [Theory]
    [InlineData("int", "50", 50)]
    [InlineData("Int", "42", 42)]
    [InlineData("integer", "7", 7)]
    public void ConvertTo_ReturnsIntegerValues(string type, string value, int expected)
    {
        var result = global::ConfigurationReader.ConfigurationValueConverter.ConvertTo<int>(
            CreateRecord(type, value));

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("bool", "1", true)]
    [InlineData("bool", "0", false)]
    [InlineData("boolean", "true", true)]
    [InlineData("boolean", "false", false)]
    public void ConvertTo_ReturnsBooleanValues(string type, string value, bool expected)
    {
        var result = global::ConfigurationReader.ConfigurationValueConverter.ConvertTo<bool>(
            CreateRecord(type, value));

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("double", "12.5", 12.5)]
    [InlineData("float", "8.25", 8.25)]
    public void ConvertTo_ReturnsDoubleValues(string type, string value, double expected)
    {
        var result = global::ConfigurationReader.ConfigurationValueConverter.ConvertTo<double>(
            CreateRecord(type, value));

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ConvertTo_ThrowsWhenRequestedTypeDoesNotMatchConfigurationType()
    {
        var exception = Assert.Throws<global::ConfigurationReader.ConfigurationValueConversionException>(
            () => global::ConfigurationReader.ConfigurationValueConverter.ConvertTo<int>(
                CreateRecord("bool", "1")));

        Assert.Equal("bool", exception.ConfigurationType);
        Assert.Equal(typeof(int), exception.TargetType);
    }

    private static global::ConfigurationReader.ConfigurationRecord CreateRecord(string type, string value)
    {
        return new global::ConfigurationReader.ConfigurationRecord(
            Id: 1,
            Name: "SiteName",
            Type: type,
            Value: value,
            IsActive: true,
            ApplicationName: "SERVICE-A");
    }
}
