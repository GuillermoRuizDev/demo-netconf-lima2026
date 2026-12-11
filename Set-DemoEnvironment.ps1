#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$ProjectEndpoint,
    [string]$ModelDeployment,
    [string]$HostedAgentName,
    [switch]$NoPrompt
)
$ErrorActionPreference = 'Stop'

# Recuperamos la configuracion anterior para no repetir los datos en cada ensayo.
$taskSettingsPath = Join-Path $PSScriptRoot 'shared/demo-settings.local.json'
$taskSaved = @{}
if (Test-Path -LiteralPath $taskSettingsPath) {
    $taskJson = Get-Content -LiteralPath $taskSettingsPath -Raw | ConvertFrom-Json
    foreach ($taskKey in @('FOUNDRY_PROJECT_ENDPOINT','AZURE_AI_MODEL_DEPLOYMENT_NAME','HOSTED_AGENT_NAME')) {
        if ($taskJson.PSObject.Properties.Name -contains $taskKey) { $taskSaved[$taskKey] = $taskJson.$taskKey }
    }
}

# Los parametros recibidos tienen prioridad sobre los valores guardados.
if ([string]::IsNullOrWhiteSpace($ProjectEndpoint)) { $ProjectEndpoint = $taskSaved['FOUNDRY_PROJECT_ENDPOINT'] }
if ([string]::IsNullOrWhiteSpace($ModelDeployment)) { $ModelDeployment = $taskSaved['AZURE_AI_MODEL_DEPLOYMENT_NAME'] }
if ([string]::IsNullOrWhiteSpace($HostedAgentName)) { $HostedAgentName = $taskSaved['HOSTED_AGENT_NAME'] }
if ([string]::IsNullOrWhiteSpace($HostedAgentName)) { $HostedAgentName = 'cafe-lima-agent' }

# Pedimos solo los datos que faltan; NoPrompt permite ejecutar el script sin preguntas.
if (-not $NoPrompt) {
    if ([string]::IsNullOrWhiteSpace($ProjectEndpoint)) { $ProjectEndpoint = Read-Host 'Endpoint HTTPS del proyecto Foundry' }
    if ([string]::IsNullOrWhiteSpace($ModelDeployment)) { $ModelDeployment = Read-Host 'Nombre del deployment de chat con soporte de herramientas' }
}
if ([string]::IsNullOrWhiteSpace($ProjectEndpoint) -or [string]::IsNullOrWhiteSpace($ModelDeployment)) {
    throw 'Faltan ProjectEndpoint o ModelDeployment. No se guardo ningun cambio.'
}

# Validamos el endpoint y los nombres antes de escribir; no almacenamos claves ni tokens.
$ProjectEndpoint = $ProjectEndpoint.Trim().TrimEnd('/')
$ModelDeployment = $ModelDeployment.Trim()
$HostedAgentName = $HostedAgentName.Trim()
$taskUri = $null
if (-not [Uri]::TryCreate($ProjectEndpoint, [UriKind]::Absolute, [ref]$taskUri) -or
    $taskUri.Scheme -ne 'https' -or $taskUri.UserInfo -or $taskUri.Query -or $taskUri.Fragment -or
    $ProjectEndpoint -match '\s' -or $taskUri.AbsolutePath -notmatch '^/api/projects/[^/]+$') {
    throw 'Usa https://<recurso>.services.ai.azure.com/api/projects/<proyecto>.'
}
foreach ($taskName in @($ModelDeployment, $HostedAgentName)) {
    if ($taskName -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]{0,127}$') { throw 'Usa nombres de deployment/agente, no una URL o clave.' }
}

# Guardamos los datos para Visual Studio y los habilitamos en esta terminal.
$taskSettings = [ordered]@{
    FOUNDRY_PROJECT_ENDPOINT = $ProjectEndpoint
    AZURE_AI_MODEL_DEPLOYMENT_NAME = $ModelDeployment
    HOSTED_AGENT_NAME = $HostedAgentName
}
[IO.File]::WriteAllText($taskSettingsPath, ($taskSettings | ConvertTo-Json), [Text.UTF8Encoding]::new($false))
foreach ($taskKey in $taskSettings.Keys) { [Environment]::SetEnvironmentVariable($taskKey, $taskSettings[$taskKey], 'Process') }
Write-Host 'Configuracion guardada. No se crearon recursos ni se invoco el modelo.'
