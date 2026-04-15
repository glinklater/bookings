using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using DisplayAttribute = System.ComponentModel.DataAnnotations.DisplayAttribute;

namespace Bookings.OpenApi;

public class MetadataSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;

        if (schema.Properties is null || type is null)
            return Task.CompletedTask;

        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var jsonName = property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name
                           ?? char.ToLowerInvariant(property.Name[0]) + property.Name[1..];

            if (!schema.Properties.TryGetValue(jsonName, out var propertySchema))
                continue;

            if (propertySchema is not OpenApiSchema openApiSchema)
                continue;

            var example = property.GetCustomAttributes(typeof(ExampleAttribute), true);
            openApiSchema.Example = example
                .Select(attr => JsonSerializer.SerializeToNode(((ExampleAttribute)attr).Value))
                .Where(x => x is not null)
                .Shuffle()
                .FirstOrDefault();
        }

        var display = type.GetCustomAttribute<DisplayAttribute>();
        if (!string.IsNullOrEmpty(display?.Name))
        {
            schema.Title = display.Name;
            schema.Description = display.Description;
        }

        return Task.CompletedTask;
    }
}
