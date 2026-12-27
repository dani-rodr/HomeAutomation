$modulePath = Join-Path $PSScriptRoot "Home-Assistant"

# Paths
$projectDir = Join-Path $PSScriptRoot "../src/HomeAutomation"
$projectPath = Join-Path $projectDir "HomeAutomation.csproj"
$appSettings = Join-Path $projectDir "appsettings.json"
$appSettingsDev = Join-Path $projectDir "appsettings.Development.json"

$settings = (Get-Content $appSettings | ConvertFrom-Json)
$settingsDev = (Get-Content $appSettingsDev | ConvertFrom-Json)

if ([string]::IsNullOrWhiteSpace($settings.HomeAssistant.Host)) {
    $settings = $settingsDev
}

# The slug lives in Directory.Build.props
[xml]$props = Get-Content (Join-Path $PSScriptRoot "../Directory.Build.props")
$slug = $props.SelectSingleNode('//NetDaemonAddonSlug').InnerText
if ($slug -notmatch '_netdaemon\d+$') { throw "Invalid NetDaemonAddonSlug: $slug" }

$version = $slug.Split('_')[-1] # adapt if you are not using the default foldername for the addon
$json = '{"addon": "' + $slug + '"}'
$ip = $settings.HomeAssistant.Host
$port = $settings.HomeAssistant.Port

$token = $settingsDev.HomeAssistant.Token

# Point to the HA PowerShell Module

Unblock-File "$modulePath\Home-Assistant.psd1"
Unblock-File "$modulePath\Home-Assistant.psm1"
Import-Module "$modulePath\Home-Assistant.psd1"

New-HomeAssistantSession -ip  $ip -port $port -token $token

Remove-Item -Recurse -Force \\$ip\config\$version\*
dotnet publish -c Release $projectPath -o \\$ip\config\$version\

Invoke-HomeAssistantService -service hassio.addon_restart -json $json
