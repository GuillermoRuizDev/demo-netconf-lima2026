using System.Text.Json;
using System.Text.RegularExpressions;

internal static class DemoSettings
{
    public static string Read(string name, string? fallback = null)
    {
        // Las variables de entorno tienen prioridad; el archivo local sirve para ejecutar desde Visual Studio.
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
        {
            var path = Path.Combine(AppContext.BaseDirectory, "demo-settings.local.json");
            if (File.Exists(path))
            {
                using var settings = JsonDocument.Parse(File.ReadAllText(path));
                value = settings.RootElement.TryGetProperty(name, out var saved) ? saved.GetString() : null;
            }
        }

        // Aplicamos un valor predeterminado solo cuando el dato no se encontro.
        value = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"Falta {name}. Ejecuta Set-DemoEnvironment.ps1.");

        // Verificamos que sea el endpoint HTTPS de un proyecto, sin credenciales ni parametros.
        if (name == "FOUNDRY_PROJECT_ENDPOINT")
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != "https"
                || uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0
                || value.Any(char.IsWhiteSpace) || !Regex.IsMatch(uri.AbsolutePath, @"^/api/projects/[^/]+/?$"))
                throw new ArgumentException("Usa https://<recurso>.services.ai.azure.com/api/projects/<proyecto>.");
            return uri.AbsoluteUri.TrimEnd('/');
        }

        // Los otros valores son nombres de deployment o agente, no claves ni URLs.
        if (!Regex.IsMatch(value, @"^[A-Za-z0-9][A-Za-z0-9._-]{0,127}\z"))
            throw new ArgumentException($"Nombre no valido para {name}.");
        return value;
    }
}
