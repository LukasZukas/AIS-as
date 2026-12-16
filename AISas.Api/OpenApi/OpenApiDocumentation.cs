using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AISas.Api.OpenApi;

/// <summary>
/// Builds the OpenAPI document served at /openapi/v1.json, /openapi/v1.yaml and /docs.
/// Summaries come from the /// comments on the controllers (GenerateDocumentationFile);
/// request and response examples come from OpenApi/examples.json, which holds real
/// responses recorded from the running API.
/// </summary>
public static partial class OpenApiDocumentation
{
    private const string JsonType = "application/json";
    private const string ProblemType = "application/problem+json";

    public static IServiceCollection AddAisasOpenApi(this IServiceCollection services) =>
        services.AddOpenApi(o =>
        {
            o.AddDocumentTransformer(DescribeDocument);
            o.AddOperationTransformer(DescribeOperation);
        });

    private static Task DescribeDocument(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken ct)
    {
        document.Info.Title = "AISas API";
        document.Info.Description =
            "Modules, their students and the students' grades (module → student → grade). " +
            "Lecturers manage their own modules, parents view their children's results, admins manage users.\n\n" +
            "Log in with `POST /api/auth/login` and send the access token as `Authorization: Bearer <token>`. " +
            "Demo accounts (password `Password123!`): admin@example.test, lecturer.kairys@example.test, " +
            "rasa.petrauskiene@example.test.\n\n" +
            "Errors are returned as problem details (RFC 9457) with `type`, `title`, `status` and, where useful, `detail` or `errors`.";

        // Document that the API expects "Authorization: Bearer <access token>".
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Access token from POST /api/auth/login or /api/auth/refresh."
        };
        document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];
        return Task.CompletedTask;
    }

    private static Task DescribeOperation(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken ct)
    {
        var description = context.Description;

        // Anonymous endpoints (register, login, refresh...) do not need the Bearer token.
        if (description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
            operation.Security = [];

        SplitSummary(operation);
        KeepOnlyJson(operation);
        DescribeParameters(operation);

        var key = $"{description.HttpMethod} {description.RelativePath}";
        if (Examples.TryGetPropertyValue(key, out var node) && node is JsonObject example)
            AddExamples(operation, example);
        DescribeRemainingResponses(operation);

        return Task.CompletedTask;
    }

    private static readonly Dictionary<string, string> ParameterDescriptions = new()
    {
        ["moduleId"] = "Module id, e.g. 1",
        ["studentId"] = "Student id. In module URLs the student must be enrolled in that module.",
        ["gradeId"] = "Grade id. The grade must belong to the student and module in the URL.",
        ["userId"] = "User (account) id",
        ["page"] = "Page number, starting at 1 (default 1)",
        ["pageSize"] = "Items per page, 1-100 (default 20)",
        ["role"] = "Only users with this role: Admin, Lecturer or Parent",
        ["dateFrom"] = "Only grades on or after this date (yyyy-MM-dd)",
        ["dateTo"] = "Only grades on or before this date (yyyy-MM-dd)",
        ["name"] = "Only modules whose name contains this text",
        ["code"] = "Only modules whose code contains this text",
        ["credits"] = "Only modules with this number of credits (1-60)",
        ["value"] = "Only grades with this value (1-10)",
        ["firstName"] = "Only students whose first name contains this text",
        ["lastName"] = "Only students whose last name contains this text",
        ["email"] = "Only students whose e-mail contains this text",
    };

    private static void DescribeParameters(OpenApiOperation operation)
    {
        foreach (var parameter in operation.Parameters ?? [])
            if (parameter is OpenApiParameter concrete && string.IsNullOrEmpty(concrete.Description)
                && concrete.Name is { } name && ParameterDescriptions.TryGetValue(name, out var text))
                concrete.Description = text;
    }

    /// <summary>What a status code means in this API, for responses without a recorded example.</summary>
    private static readonly Dictionary<string, string> GenericDescriptions = new()
    {
        ["200"] = "Success",
        ["201"] = "Created; the Location header points to the new resource",
        ["204"] = "Success, no content",
        ["400"] = "Malformed JSON, missing fields or invalid query parameters",
        ["401"] = "No access token, or it is expired, tampered with or from a logged-out session",
        ["403"] = "Logged in, but not allowed: wrong role or not your module or child",
        ["404"] = "The resource (or one of its parents in the URL) does not exist",
        ["409"] = "Conflicts with existing data, e.g. a duplicate code or e-mail",
        ["422"] = "Well-formed request that breaks a rule, e.g. a grade outside 1-10",
        ["429"] = "Too many requests or wrong codes; see the Retry-After header",
    };

    private static void DescribeRemainingResponses(OpenApiOperation operation)
    {
        foreach (var (code, response) in operation.Responses ?? [])
        {
            if (response is not OpenApiResponse concrete) continue;
            var hasExample = concrete.Content?.Values.Any(m => m.Example is not null) == true;
            if (!hasExample && GenericDescriptions.TryGetValue(code, out var text))
                concrete.Description = text;

            // The 401 body is the same everywhere, so one shared example is enough.
            if (code == "401" && !hasExample)
            {
                concrete.Content ??= new Dictionary<string, OpenApiMediaType>();
                if (!concrete.Content.TryGetValue(ProblemType, out var media))
                    concrete.Content[ProblemType] = media = new OpenApiMediaType();
                media.Example = new JsonObject
                {
                    ["type"] = "https://tools.ietf.org/html/rfc9110#section-15.5.2",
                    ["title"] = "Unauthorized",
                    ["status"] = 401,
                };
            }
        }
    }

    /// <summary>The first sentence of the XML summary is the short summary; the full text is the description.</summary>
    private static void SplitSummary(OpenApiOperation operation)
    {
        if (string.IsNullOrWhiteSpace(operation.Summary)) return;
        var text = Whitespace().Replace(operation.Summary, " ").Trim();
        var end = text.IndexOf(". ", StringComparison.Ordinal);
        if (end > 0)
        {
            operation.Summary = text[..end];
            operation.Description = text;
        }
        else
        {
            operation.Summary = text.TrimEnd('.');
        }
    }

    /// <summary>
    /// The API reads and writes JSON only; drop the text/plain and text/json variants MVC lists.
    /// Error responses are problem details, so they are listed as application/problem+json.
    /// </summary>
    private static void KeepOnlyJson(OpenApiOperation operation)
    {
        if (operation.RequestBody?.Content is { } requestContent)
            foreach (var type in requestContent.Keys.Where(t => t != JsonType).ToList())
                requestContent.Remove(type);

        foreach (var (code, response) in operation.Responses ?? [])
        {
            if (response.Content is not { } content) continue;
            content.TryGetValue(JsonType, out var json);
            content.Clear();
            if (json is null) continue;
            content[code.StartsWith('4') || code.StartsWith('5') ? ProblemType : JsonType] = json;
        }
    }

    private static void AddExamples(OpenApiOperation operation, JsonObject example)
    {
        if (example["request"] is JsonNode request && operation.RequestBody?.Content is { } requestContent
            && requestContent.TryGetValue(JsonType, out var requestMedia))
        {
            requestMedia.Example = request.DeepClone();
        }

        if (example["responses"] is not JsonObject responses) return;
        operation.Responses ??= new OpenApiResponses();

        foreach (var (code, value) in responses.OrderBy(r => r.Key))
        {
            var summary = value?["summary"]?.GetValue<string>() ?? "";
            var body = value?["value"];

            if (!operation.Responses.TryGetValue(code, out var response))
            {
                response = new OpenApiResponse();
                operation.Responses[code] = response;
            }
            if (response is OpenApiResponse concrete)
            {
                // "Not Found" tells less than "No module with this id".
                concrete.Description = summary;
                if (body is null) continue;
                concrete.Content ??= new Dictionary<string, OpenApiMediaType>();
                var type = code.StartsWith('2') ? JsonType : ProblemType;
                if (!concrete.Content.TryGetValue(type, out var media))
                    concrete.Content[type] = media = new OpenApiMediaType();
                media.Example = body.DeepClone();
            }
        }

        // List the status codes in order: 200, 201, 204, 400, 401...
        var ordered = operation.Responses.OrderBy(r => r.Key).ToList();
        operation.Responses.Clear();
        foreach (var (code, response) in ordered) operation.Responses[code] = response;
    }

    private static readonly JsonObject Examples = LoadExamples();

    private static JsonObject LoadExamples()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AISas.Api.OpenApi.examples.json")
            ?? throw new InvalidOperationException("OpenApi/examples.json is not embedded in the assembly.");
        return JsonNode.Parse(stream)!.AsObject();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
