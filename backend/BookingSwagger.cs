using Microsoft.AspNetCore.Mvc.ApiExplorer;

namespace BookingApi;

public static class BookingSwagger
{
    public static void MapBookingSwagger(this WebApplication app)
    {
        app.MapGet("/swagger/v1/openapi.json", (IApiDescriptionGroupCollectionProvider explorer) =>
        {
            var paths = explorer.ApiDescriptionGroups.Items.SelectMany(group => group.Items)
                .Where(api => api.RelativePath?.StartsWith("api/") == true)
                .GroupBy(api => "/" + api.RelativePath)
                .ToDictionary(path => path.Key, path => path.ToDictionary(
                    api => api.HttpMethod!.ToLowerInvariant(), Describe));
            return Results.Json(new
            {
                openapi = "3.0.3",
                info = new { title = "Бронирование аудиторий", version = "1.0" },
                paths,
                components = new { securitySchemes = new { bearer = new { type = "http", scheme = "bearer" } } }
            });
        });
        app.MapGet("/swagger", () => Results.Content("""
            <!doctype html>
            <html lang="ru"><head><meta charset="utf-8"><title>API бронирования</title>
            <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/swagger-ui-dist@5.17.14/swagger-ui.css">
            </head><body><div id="swagger-ui"></div>
            <script src="https://cdn.jsdelivr.net/npm/swagger-ui-dist@5.17.14/swagger-ui-bundle.js"></script>
            <script>SwaggerUIBundle({url:'/swagger/v1/openapi.json',dom_id:'#swagger-ui'});</script>
            </body></html>
            """, "text/html; charset=utf-8"));
    }

    private static Dictionary<string, object> Describe(ApiDescription api)
    {
        var operation = new Dictionary<string, object>
        {
            ["responses"] = new Dictionary<string, object>
            {
                ["2XX"] = new { description = "Операция выполнена" },
                ["default"] = new { description = "Ошибка запроса (ProblemDetails)" }
            },
            ["parameters"] = api.ParameterDescriptions.Where(p => p.Source.Id is "Path" or "Query")
                .Select(p => new { name = p.Name, @in = p.Source.Id.ToLowerInvariant(),
                    required = p.Source.Id == "Path" || p.IsRequired, schema = Schema(p.Type) }).ToArray()
        };
        var body = api.ParameterDescriptions.FirstOrDefault(p => p.Source.Id == "Body");
        if (body is not null)
            operation["requestBody"] = new { required = true,
                content = new Dictionary<string, object> { ["application/json"] = new { schema = Schema(body.Type) } } };
        if (api.RelativePath != "api/auth/login")
            operation["security"] = new[] { new { bearer = Array.Empty<string>() } };
        return operation;
    }

    private static object Schema(Type input)
    {
        var type = Nullable.GetUnderlyingType(input) ?? input;
        if (type.IsEnum) return new { type = "string", @enum = Enum.GetNames(type) };
        if (type == typeof(int)) return new { type = "integer" };
        if (type == typeof(bool)) return new { type = "boolean" };
        if (type == typeof(string) || type == typeof(TimeOnly)) return new { type = "string" };
        if (type == typeof(DateOnly)) return new { type = "string", format = "date" };
        return new { type = "object", properties = type.GetProperties().ToDictionary(
            property => System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(property.Name),
            property => Schema(property.PropertyType)) };
    }
}
