namespace FitFix.Api.Contracts;

/// <summary>
/// What <c>GET /health</c> answers: enough for a container probe to tell a running service
/// from a port that merely accepts connections, and which build it is (Story 8.1). Hand-written
/// like every other body (AD-14).
/// </summary>
/// <param name="Status">Always <c>ok</c>; a service that cannot answer does not answer at all.</param>
/// <param name="Version">The short commit the image was built from; null on a local run.</param>
/// <param name="BuiltOn">The day the image was built, <c>yyyy-MM-dd</c>; null on a local run.</param>
public sealed record HealthResponse(string Status, string? Version = null, string? BuiltOn = null);
