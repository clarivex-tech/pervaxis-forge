namespace Pervaxis.Forge.Engine.Manifest;

/// <summary>
/// Connection settings for a Frappe site. Required when the frappe Genesis module is selected.
/// The API key and secret are never part of the print. The print reads them at startup from the Secrets Manager secret.
/// </summary>
/// <param name="CloudUrl">Absolute HTTPS URL of the Frappe site, for example <c>https://example.frappe.cloud</c>.</param>
/// <param name="SecretArn">ARN of the Secrets Manager secret holding JSON with <c>apiKey</c> and <c>apiSecret</c> fields.</param>
public sealed record FrappeConfig(string CloudUrl, string SecretArn);
