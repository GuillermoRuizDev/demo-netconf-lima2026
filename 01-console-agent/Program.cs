using Azure.AI.Projects;
using Azure.Identity;
using Microsoft.Agents.AI;

// Leemos el proyecto y el deployment; la sesion de Azure CLI autentica esta aplicacion.
var endpoint = new Uri(DemoSettings.Read("FOUNDRY_PROJECT_ENDPOINT"));
var model = DemoSettings.Read("AZURE_AI_MODEL_DEPLOYMENT_NAME");

// Definimos un asistente sin herramientas; todavia no puede consultar precios ni existencias.
AIAgent agent = new AIProjectClient(endpoint, new AzureCliCredential()).AsAIAgent(
    model: model,
    instructions: """
        Eres el asistente de Cafe Lima, un cafe ficticio. Responde en espanol y brevemente.
        No tienes acceso al menu ni al inventario. No inventes precios, stock ni compras.
        Si te preguntan por esos datos, explica que necesitas consultar el catalogo.
        """,
    name: "cafe-lima-saludo");

// Ejecutamos un unico turno; el proceso es local y el modelo se consulta en Foundry.
var prompt = args.Length == 0
    ? "Hola, tengo una duda sobre su tienda ¿como se llaman?." : string.Join(' ', args);

Console.WriteLine(await agent.RunAsync(prompt));
