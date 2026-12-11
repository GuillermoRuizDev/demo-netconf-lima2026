using System.Net.Http.Json;
using System.Text.Json;

// 1. Esta es la direccion del agente que iniciamos en la otra terminal.
var endpoint = "http://localhost:8088/responses";

// 2. Leemos la pregunta del usuario.
Console.Write("Pregunta: ");
var pregunta = Console.ReadLine();
if (string.IsNullOrWhiteSpace(pregunta))
    pregunta = "Hola, presentate como asistente de Cafe Lima.";

// 3. Enviamos la pregunta como JSON mediante HTTP POST.
using var http = new HttpClient();
using var respuesta = await http.PostAsJsonAsync(endpoint, new
{
    input = pregunta,
    stream = false,
    store = false
});
respuesta.EnsureSuccessStatusCode();

// 4. Leemos el JSON que devuelve el agente.
var contenido = await respuesta.Content.ReadAsStringAsync();
using var json = JsonDocument.Parse(contenido);
if (json.RootElement.GetProperty("status").GetString() != "completed")
    throw new Exception("El agente no completo la respuesta. Revisa la otra terminal.");

// 5. Recorremos los mensajes y mostramos sus fragmentos de texto.
foreach (var mensaje in json.RootElement.GetProperty("output").EnumerateArray())
{
    if (mensaje.GetProperty("type").GetString() != "message")
        continue;

    foreach (var parte in mensaje.GetProperty("content").EnumerateArray())
    {
        if (parte.GetProperty("type").GetString() == "output_text")
            Console.WriteLine(parte.GetProperty("text").GetString());
    }
}
