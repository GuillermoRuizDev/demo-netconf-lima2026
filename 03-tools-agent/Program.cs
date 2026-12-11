using Azure.AI.AgentServer.Core;
using Azure.AI.Projects;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Foundry.Hosting;
using Microsoft.Extensions.AI;
using OpenTelemetry.Trace;

// La identidad se resuelve en el entorno: desarrollo local o ejecucion alojada en Foundry.
var endpoint = new Uri(DemoSettings.Read("FOUNDRY_PROJECT_ENDPOINT"));
var model = DemoSettings.Read("AZURE_AI_MODEL_DEPLOYMENT_NAME");

// El modelo interpreta la consulta; las herramientas C# aportan datos y calculan el importe.
AIAgent agent = new AIProjectClient(endpoint, new DefaultAzureCredential()).AsAIAgent(
    model: model,
    instructions: """
        Eres el asistente de Cafe Lima, un cafe ficticio. Responde en espanol y brevemente.
        Usa GetMenu para productos y precios, GetStock para existencias y QuoteOrder para cotizar.
        No inventes datos ni calcules importes por tu cuenta: utiliza los resultados de las herramientas.
        Si falta el producto o la cantidad, preguntalos. Respeta los errores y el stock del cotizador.
        Solo consultas y cotizas; no confirmas compras, reservas ni cobros.
        """,
    name: DemoSettings.Read("HOSTED_AGENT_NAME", "cafe-lima-agent"),
    tools: DemoTools.Create(),
    clientFactory: client => client.AsBuilder()
        .UseOpenTelemetry(sourceName: DemoTools.TelemetrySource).Build());

// Registramos Responses y la fuente de trazas del modelo y de las herramientas.
var builder = AgentHost.CreateBuilder(args);
builder.ConfigureTracing(tracing => tracing.AddSource(DemoTools.TelemetrySource));
builder.WebApplicationBuilder.AddFoundryResponses(agent);
builder.RegisterProtocol("responses", endpoints => endpoints.MapFoundryResponses());

// Arrancamos el host HTTP del agente.
var app = builder.Build();
app.Run();
