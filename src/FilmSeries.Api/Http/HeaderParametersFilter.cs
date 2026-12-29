using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace FilmSeries.Api.Http;

/// <summary>Zorunlu başlıkları Swagger'da doldurulabilir alan olarak gösterir.</summary>
public class HeaderParametersFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.MethodInfo.IsDefined(typeof(IdempotentAttribute), true))
            Add(operation, IdempotentAttribute.Header, "Her yeni istek için yeni bir değer, örneğin GUID");
        if (context.MethodInfo.IsDefined(typeof(RequiresIfMatchAttribute), true))
            Add(operation, "If-Match", "Kaydı okurken gelen ETag, tırnaklarıyla birlikte");
    }

    private static void Add(OpenApiOperation operation, string name, string description)
    {
        operation.Parameters ??= [];
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = name,
            In = ParameterLocation.Header,
            Required = true,
            Description = description,
            Schema = new OpenApiSchema { Type = JsonSchemaType.String }
        });
    }
}
