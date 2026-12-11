using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Azure.Core;
using Azure.Identity;

try
{
    // Leemos el proyecto y el nombre del agente remoto; no utilizamos el host de localhost.
    var project = DemoSettings.Read("FOUNDRY_PROJECT_ENDPOINT");
    var agentName = DemoSettings.Read("HOSTED_AGENT_NAME", "cafe-lima-agent");
    var endpoint = $"{project}/agents/{Uri.EscapeDataString(agentName)}/endpoint/protocols/openai/responses?api-version=v1";
    var prompt = args.Length == 0
        ? "Quiero 3 empanadas. Tengo S/25. Consulta el menu y el stock, y cotiza."
        : string.Join(' ', args);

    // Obtenemos un token Entra con la sesion de Azure CLI; no usamos claves del modelo.
    var token = await new AzureCliCredential().GetTokenAsync(
        new TokenRequestContext(["https://ai.azure.com/.default"]));
    using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
    http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

    // Enviamos un turno independiente al agente guardado, sin streaming ni almacenamiento de la respuesta.
    using var response = await http.PostAsJsonAsync(endpoint, new { input = prompt, stream = false, store = false });
    if (!response.IsSuccessStatusCode)
        throw new InvalidOperationException($"Foundry devolvio HTTP {(int)response.StatusCode}.");

    // Un HTTP correcto no basta: la ejecucion tambien debe haber terminado satisfactoriamente.
    using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    var result = json.RootElement;
    if (result.GetProperty("status").GetString() != "completed")
        throw new InvalidOperationException("El agente no completo la respuesta.");

    // Recogemos todos los fragmentos de texto del asistente, omitiendo los elementos internos.
    var texts = result.GetProperty("output").EnumerateArray()
        .Where(item => item.GetProperty("type").GetString() == "message"
            && item.GetProperty("role").GetString() == "assistant")
        .SelectMany(item => item.GetProperty("content").EnumerateArray())
        .Where(part => part.GetProperty("type").GetString() == "output_text")
        .Select(part => part.GetProperty("text").GetString())
        .Where(text => !string.IsNullOrWhiteSpace(text));
    var text = string.Join(Environment.NewLine, texts);
    if (text.Length == 0) throw new InvalidOperationException("La respuesta no contiene texto del asistente.");

    // Mostramos la respuesta y su identificador para buscar la solicitud en las trazas de Foundry.
    Console.WriteLine(text);
    Console.WriteLine($"\nresponse_id: {result.GetProperty("id").GetString()}");
}
catch (Exception error)
{
    // Indicamos el fallo sin imprimir tokens ni cuerpos HTTP que puedan contener datos privados.
    Console.Error.WriteLine(error is InvalidOperationException or ArgumentException
        ? error.Message : $"No se pudo invocar al agente ({error.GetType().Name}). Revisa login, permisos y conectividad.");
    Environment.ExitCode = 1;
}
