namespace Bookings.OpenApi;

[AttributeUsage(AttributeTargets.Property, AllowMultiple = true)]
public class ExampleAttribute(object? value) : Attribute
{
    public object? Value { get; } = value;
}
