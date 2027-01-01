using System.Text.Json.Serialization;
using KindleDashboard.Models;

namespace KindleDashboard.Json;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(HealthResponse))]
[JsonSerializable(typeof(GoogleEventsResponse))]
[JsonSerializable(typeof(GoogleEvent))]
[JsonSerializable(typeof(GoogleEventDate))]
internal partial class CamelCaseJsonContext : JsonSerializerContext;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(GoogleServiceAccountCredentials))]
[JsonSerializable(typeof(GoogleTokenResponse))]
[JsonSerializable(typeof(OpenMeteoForecast))]
[JsonSerializable(typeof(OpenMeteoCurrent))]
[JsonSerializable(typeof(OpenMeteoDaily))]
[JsonSerializable(typeof(TodoistFilterResponse))]
[JsonSerializable(typeof(TodoistApiTask))]
[JsonSerializable(typeof(TodoistDue))]
[JsonSerializable(typeof(TodoistProjectsResponse))]
[JsonSerializable(typeof(TodoistProject))]
internal partial class SnakeCaseJsonContext : JsonSerializerContext;
