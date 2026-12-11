using Azure.AI.AgentServer.Core;
using Azure.AI.Projects;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Foundry.Hosting;

// Usamos el mismo proyecto, deployment e identidad de desarrollo que en la demo 01.
var endpoint = new Uri(DemoSettings.Read("FOUNDRY_PROJECT_ENDPOINT"));
var model = DemoSettings.Read("AZURE_AI_MODEL_DEPLOYMENT_NAME");

// Conservamos el asistente sin herramientas para mostrar solo el cambio de consola a HTTP.
AIAgent agent = new AIProjectClient(endpoint, new AzureCliCredential()).AsAIAgent(
    model: model,
    instructions: """
        Eres el asistente de Cafe Lima, un cafe ficticio. Responde en espanol y brevemente.
        No tienes acceso al menu ni al inventario. No inventes precios, stock ni compras.
        Si te preguntan por esos datos, explica que necesitas consultar el catalogo.
        """,
    name: "cafe-lima-saludo");

// Registramos el agente y exponemos el protocolo Responses en el host local.
var builder = AgentHost.CreateBuilder(args);
builder.WebApplicationBuilder.AddFoundryResponses(agent);
builder.RegisterProtocol("responses", endpoints => endpoints.MapFoundryResponses());

// El host recibe las peticiones HTTP; por defecto escucha en el puerto 8088.
var app = builder.Build();
app.Run();
