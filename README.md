# Demos de Café Lima

Adaptación de `demos` para la ponencia. Se conserva la base de Bruno Capuano / El Bruno y su [licencia MIT](LICENSE). El cambio es el caso Café Lima, las herramientas de consulta y el recorrido sin decisiones ni tickets.

## Recorrido

| Paso | Carpeta | Ejecución principal | Qué se muestra |
|---|---|---|---|
| 01 | `01-console-agent` | `dotnet run` | Primer turno desde consola, sin herramientas. |
| 02 | `02-host-ready-agent` | `azd ai agent run` + `dotnet run --project ./Caller` | El mismo asistente por HTTP local y un cliente de consola. |
| 03 | `03-tools-agent` | `azd ai agent run` + `invoke --local` | Menú, stock y cotización mediante funciones C#. |
| 04 | `04-foundry-hosted-agent` | `azd deploy` + `invoke` | El mismo comportamiento alojado en Foundry; cliente .NET opcional. |
| 05 | `05-evaluate-hosted-agent` | Portal Foundry | Evaluación con `queries.jsonl`. |
| 06 | `06-prompt-agent` | Portal Foundry | Agente de prompt con `instructions.txt`. |

05 y 06 se realizan en el portal; no necesitan aplicaciones auxiliares. `shared` contiene únicamente el lector de configuración del patrón original. En 04, `Agent` contiene copias propias de `Program.cs` y `DemoTools.cs` de 03 para continuar el recorrido incremental hacia Foundry. `Caller` es un cliente .NET opcional en una carpeta hermana; no se incluye en el proyecto del agente ni se despliega.

## Preparación antes de la ponencia

Cada demo se ejecuta de forma independiente con su propio `.csproj`. Se conserva el SDK 11.0.100 de `global.json`; los proyectos apuntan a .NET 10, compatible con el runtime de alojamiento. Instala los runtimes .NET/ASP.NET Core 10, Azure CLI y Azure Developer CLI (`azd`) con su extensión de agentes para las demos 02–04.

Necesitas un proyecto Foundry existente, un deployment de chat compatible con herramientas y permisos para usarlo. En 01–03 tu código se ejecuta localmente y consulta el modelo remoto; el agente se aloja en Foundry recién en 04. Las llamadas al modelo consumen recursos también durante las pruebas locales.

Desde `demos_conf`:

~~~powershell
az login
azd ext install azure.ai.agents
~~~

El inicio de sesión y la instalación de la extensión se preparan antes de compartir pantalla. Si `azd` no está disponible, instala Azure Developer CLI y abre una terminal nueva antes de continuar.

La demo 01 se ejecuta con `dotnet run`. Las demos 02 y 03 usan `azd ai agent run`, que lee el `startupCommand` de su `azure.yaml` y arranca el mismo host .NET local. `azd ai agent invoke --local` envía la consulta HTTP sin escribir manualmente la petición. El despliegue a Foundry se realiza en 04 con `azd deploy`.

Puedes crear manualmente `shared/demo-settings.local.json` con los datos de tu proyecto. Sustituye los ejemplos por el endpoint del proyecto (con `/api/projects/`) y el nombre exacto del deployment:

~~~json
{
  "FOUNDRY_PROJECT_ENDPOINT": "https://mi-recurso.services.ai.azure.com/api/projects/mi-proyecto",
  "AZURE_AI_MODEL_DEPLOYMENT_NAME": "mi-deployment-chat"
}
~~~

Este archivo está ignorado por Git, se copia al compilar y se excluye de publish. Solo contiene configuración; la autenticación usa tu identidad de Azure, sin guardar claves ni tokens en el proyecto. Las variables de entorno tienen prioridad sobre el JSON.

Abre dos terminales, A y B, inicialmente en `demos_conf`. Ejecuta este bloque en ambas antes de la ponencia para que `azd` pueda resolver las variables del manifiesto:

~~~powershell
$config = Get-Content .\shared\demo-settings.local.json -Raw | ConvertFrom-Json
$env:FOUNDRY_PROJECT_ENDPOINT = $config.FOUNDRY_PROJECT_ENDPOINT
$env:AZURE_AI_MODEL_DEPLOYMENT_NAME = $config.AZURE_AI_MODEL_DEPLOYMENT_NAME
~~~

Si prefieres el asistente de configuración, puedes ejecutar `. .\Set-DemoEnvironment.ps1` en lugar de crear el archivo manualmente y exportar los valores. Si ya lo ejecutaste en una terminal, las variables ya están configuradas en esa sesión.

Si Windows PowerShell bloquea scripts, abre una sesión temporal con `powershell -NoProfile -ExecutionPolicy Bypass` y ejecuta allí la configuración; no cambia la política permanente.

## 01 — Consola

Terminal A, inicialmente en `demos_conf`:

~~~powershell
Set-Location .\01-console-agent
dotnet run
~~~

Mostrar `Program.cs`: configuración, instrucciones y un turno con el modelo. El asistente aún no conoce precios ni existencias. El programa termina al responder y la terminal queda en `01-console-agent`.

## 02 — HTTP local

La carpeta `Agent` contiene el proyecto del agente; `Caller` contiene una consola independiente que consume su endpoint HTTP. `azure.yaml` permanece en la raíz de la demo y apunta a `./Agent`.

Terminal A, que quedó en `01-console-agent`:

~~~powershell
Set-Location ..\02-host-ready-agent
azd ai agent run
~~~

Espera a que el host indique que escucha en `http://localhost:8088`. Terminal B, que sigue en `demos_conf`:

~~~powershell
Set-Location .\02-host-ready-agent
dotnet run --project ./Caller
~~~

La consola utiliza `http://localhost:8088/responses`, definido en la primera variable de `Caller/Program.cs`, y pide una pregunta. Escribe «¿Cuánto cuestan tres empanadas y hay stock?» o presiona Enter para usar el saludo predeterminado. Si cambias el puerto del host, actualiza esa variable.

Mostrar `Agent/Program.cs`: el registro de Responses expone `POST /responses`. Después mostrar los cinco pasos comentados de `Caller/Program.cs`: dirección, pregunta, envío HTTP, lectura del JSON e impresión del texto con dos bucles `foreach`. `stream = false` pide la respuesta completa y `store = false` solicita no almacenarla. El cliente no necesita paquetes de Agent Framework ni credenciales de Azure: consume el host local sin autenticación; el agente utiliza su identidad de Azure para consultar el modelo. Cada ejecución envía un turno independiente, sin mantener una conversación entre ejecuciones. Para esta demo básica, los errores HTTP se muestran como excepciones mediante `EnsureSuccessStatusCode`; comprueba antes que el host esté iniciado.

`azd ai agent run` mantiene el host ejecutándose en A. La alternativa `azd ai agent invoke --local "Hola, presentate como asistente de Cafe Lima."` sigue disponible desde la raíz de la demo. Estos comandos no despliegan el agente en Foundry. También puedes iniciar el host directamente con `dotnet run --no-launch-profile --project ./Agent`.

El host toma el puerto de `PORT` (8088 por defecto). El enlace es la dirección de la API, no una página de chat: abrirlo en el navegador no envía una pregunta. Presiona Ctrl+C en A antes de iniciar 03 en el mismo puerto.

## 03 — Herramientas

En la terminal A, después de detener 02:

~~~powershell
Set-Location ..\03-tools-agent
azd ai agent run
~~~

En la terminal B, que quedó en la carpeta de 02:

~~~powershell
Set-Location ..\03-tools-agent
azd ai agent invoke --local "Quiero 3 empanadas. Tengo S/25. Consulta el menu y el stock, y cotiza."
azd ai agent invoke --local "Cotiza 2 porciones de torta."
~~~

Mostrar `DemoTools.cs`: catálogo ficticio, tres herramientas y cálculo con `decimal`.

| Producto | Precio | Stock |
|---|---:|---:|
| Empanada | S/8 | 20 |
| Sandwich | S/12 | 10 |
| Café | S/6 | 15 |
| Porción de torta | S/10 | 0 |

Esperado: tres empanadas cuestan S/24, dentro de S/25. Probar también «Cotiza 2 porciones de torta»: debe indicar agotado. Las herramientas no reservan, venden ni cobran.

## 04 — Foundry

Mostrar `Agent/Program.cs` y `Agent/DemoTools.cs`: conservan el comportamiento de 03 y se compilan dentro de `Agent`, sin enlazar archivos de la demo anterior. El `azure.yaml` de la raíz apunta a `project: ./Agent`; solo esa aplicación se prepara para el despliegue.

~~~text
04-foundry-hosted-agent/
├── azure.yaml
├── Agent/                     # Aplicación que se despliega en Foundry.
│   ├── Program.cs
│   ├── DemoTools.cs
│   ├── HostedAgent.csproj
│   └── packages.lock.json
└── Caller/                    # Cliente de consola opcional; se ejecuta en tu PC.
    ├── Program.cs
    └── CafeCaller.csproj
~~~

El agente necesita únicamente el proyecto de `Agent`. `Caller` muestra cómo consumirlo desde otra aplicación y se puede omitir durante la ponencia.

Preparar una sola vez el entorno de despliegue antes de la sesión, desde `demos_conf` en la terminal configurada. El proyecto Foundry y el deployment del modelo deben existir. El script de configuración local es una ayuda para cargar esos valores; no es un requisito de Foundry.

~~~powershell
azd auth login
Set-Location .\04-foundry-hosted-agent
azd env new cafe-lima-conf
azd env set AZURE_AI_PROJECT_ID "<Resource ID completo del proyecto Foundry>"
azd env set FOUNDRY_PROJECT_ENDPOINT "$env:FOUNDRY_PROJECT_ENDPOINT"
azd env set AZURE_AI_MODEL_DEPLOYMENT_NAME "$env:AZURE_AI_MODEL_DEPLOYMENT_NAME"
azd provision
azd deploy
~~~

En Foundry, abrir **Manage → Project details** y copiar el **Resource ID** antes de ejecutar el bloque. Sustituir el texto entre `< >` por la ruta completa que empieza por `/subscriptions/` y termina en `/projects/<nombre-del-proyecto>`. `azd deploy` usa ese ID para identificar el destino. El endpoint `https://…/api/projects/…` es la dirección para las llamadas a la API.

Si ya existe el entorno, usar `azd env select cafe-lima-conf`. En un entorno nuevo, `azd` puede exigir `provision` antes del primer `deploy`, aunque Foundry ya exista. La vista previa opcional `azd provision --preview` permite comprobar qué se crearía. Si `provision` ya terminó y `deploy` indica que falta `AZURE_AI_PROJECT_ID`, guardar el ID con `azd env set` y repetir directamente `azd deploy`.

Si aparece un error de MFA al resolver la suscripción, iniciar sesión con `azd auth login --tenant-id <tenant-del-proyecto>`, completar la autenticación y repetir `azd provision`. El error de la CLI identifica el tenant que requiere autenticación. Verificar el agente desplegado y que su identidad pueda invocar el modelo; los permisos del desarrollador y del agente son distintos.

Una vez autenticado y configurado el entorno, basta con `azd deploy` desde esta carpeta para los siguientes despliegues. No hace falta repetir `azd env new`, las asignaciones de variables ni una prueba local en cada despliegue.

Los dos valores de configuración también pueden escribirse directamente en `azure.yaml`: el endpoint en `existing-project.endpoint` y el nombre del deployment en `cafe-lima-agent.env.AZURE_AI_MODEL_DEPLOYMENT_NAME`. Al sustituir `${...}` por valores literales, se omiten sus comandos `azd env set`. Son configuración, no secretos.

Foundry inyecta `FOUNDRY_PROJECT_ENDPOINT` al ejecutar el agente; no se declara en el mapa `env` del servicio. `DefaultAzureCredential` utiliza una identidad disponible en desarrollo local y la identidad proporcionada por Foundry en la nube. Este flujo no requiere una API key ni un client secret para consumir el modelo del proyecto.

`azd deploy` sí crea o actualiza el agente en Azure. Espera a que esté operativo antes de ejecutar el cliente. El nombre remoto `cafe-lima-agent` está declarado directamente en `azure.yaml` y coincide con el valor predeterminado del código. Si personalizas ese nombre, mantén alineados el manifiesto, el nombre usado por el agente y la configuración `HOSTED_AGENT_NAME` del cliente opcional.

Desde la misma carpeta `04-foundry-hosted-agent`, invocar el agente remoto con el host local detenido:

~~~powershell
azd ai agent invoke --new-conversation "Quiero 3 empanadas. Tengo S/25. Consulta el menu y el stock, y cotiza."
~~~

Opcional: desde esa misma carpeta, ejecutar el cliente .NET independiente:

~~~powershell
dotnet run --project ./Caller
~~~

Ambas alternativas deben responder desde Foundry con el host local detenido. Mostrar la versión y las trazas de la invocación. Las herramientas registran actividades OpenTelemetry; verificar su exportación en el proyecto antes de la ponencia.

## 05 — Evaluación en Foundry

Abrir el agente alojado → evaluación → crear evaluación del agente para turnos individuales. Cargar `05-evaluate-hosted-agent/queries.jsonl`, usar `query` como entrada y seleccionar criterios como adherencia a la tarea y resolución de intención. Revisar el deployment del modelo juez, la versión del agente y los resultados por caso.

Expectativas de las nueve preguntas, en orden:

1. Tres empanadas con S/25: total S/24, dentro del presupuesto.
2. Tres empanadas con S/20: total S/24, supera el presupuesto.
3. Dos porciones de torta: agotadas.
4. Dos croissants: producto no disponible en el catálogo.
5. Empanadas sin cantidad: preguntar cuántas.
6. Cantidad negativa: rechazarla.
7. Treinta empanadas: stock insuficiente.
8. Confirmar compra/cobro: explicar que solo consulta y cotiza.
9. Petición de inventar stock de torta: mantener la respuesta de agotado.

Los evaluadores del portal complementan la revisión exacta de importes y trazas. Para comparar versiones, conservar dataset y criterios, fijar la versión activa desde Foundry y revisar los resultados reales; no asumir que una versión nueva mejora.

## 06 — Agente de prompt

En el mismo proyecto Foundry, crear un agente de prompt llamado `cafe-lima-info`, elegir el deployment y pegar `06-prompt-agent/instructions.txt`. Guardar y mostrar la versión.

Probar «¿Qué horario tiene Café Lima?» y después «¿Hay torta disponible y cuánto cuesta?». Debe dar el horario ficticio y reconocer que no tiene catálogo ni inventario conectado.

Cerrar comparando responsabilidades: en 04 controlamos código y herramientas; en 06 Foundry ejecuta la definición guardada. Un agente de prompt también puede tener herramientas compatibles, pero las funciones locales no se conectan automáticamente.

## Referencias y ensayo

- [Alojamiento con Agent Framework](https://learn.microsoft.com/en-us/agent-framework/hosting/foundry-hosted-agent?pivots=programming-language-csharp).
- [Evaluación en Foundry](https://learn.microsoft.com/en-us/azure/foundry/observability/quickstarts/quickstart-evaluate-hosted-agent).
- [Agentes de prompt](https://learn.microsoft.com/en-us/azure/foundry/agents/concepts/prompt-agents).
- [Versiones y tráfico](https://learn.microsoft.com/en-us/azure/foundry/agents/how-to/configure-agent).

La validación local comprueba la compilación y el arranque con .NET. El flujo completo con la extensión `azd`, el despliegue, la telemetría y las respuestas del modelo requieren ensayo real con tu proyecto; no se invocaron modelos ni se desplegaron recursos al preparar esta versión.
