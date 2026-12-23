#Requires -Version 5.1
<#
.SYNOPSIS
  Configura o Open Finance Pessoal para uso local self-hosted.
.DESCRIPTION
  Copia .env.example para .env, pede os valores, valida e só então sobe a aplicação.
#>
[CmdletBinding()]
param(
    [switch]$Docker,
    [switch]$Aspire,
    [switch]$NoStart,
    [switch]$NonInteractive
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $Root

function Read-EnvFile {
    param([string]$Path)
    $map = @{}
    if (-not (Test-Path $Path)) { return $map }
    foreach ($line in Get-Content -Path $Path -Encoding UTF8) {
        $trim = $line.Trim()
        if ($trim.Length -eq 0 -or $trim.StartsWith("#") -or -not $trim.Contains("=")) { continue }
        $idx = $trim.IndexOf("=")
        $key = $trim.Substring(0, $idx).Trim()
        $value = $trim.Substring($idx + 1).Trim()
        $map[$key] = $value
    }
    return $map
}

function Set-EnvValue {
    param([string]$Path, [string]$Key, [string]$Value)
    $lines = @()
    $found = $false
    if (Test-Path $Path) {
        foreach ($line in Get-Content -Path $Path -Encoding UTF8) {
            if ($line -match ("^\s*" + [regex]::Escape($Key) + "=")) {
                $lines += "$Key=$Value"
                $found = $true
            } else {
                $lines += $line
            }
        }
    }
    if (-not $found) { $lines += "$Key=$Value" }
    Set-Content -Path $Path -Value $lines -Encoding UTF8
}

function Read-SecretPlain {
    param([string]$Label)
    $secure = Read-Host -Prompt $Label -AsSecureString
    $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try {
        return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
    } finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    }
}

Write-Host "Open Finance Pessoal — setup local (self-hosted)"
Write-Host "Os segredos ficam só no .env desta máquina. Nada é enviado para um servidor deste projeto."
Write-Host ""

$example = Join-Path $Root ".env.example"
$envFile = Join-Path $Root ".env"
if (-not (Test-Path $example)) {
    throw "Não encontrei .env.example na raiz do repositório."
}

if (-not (Test-Path $envFile)) {
    Copy-Item $example $envFile
    Write-Host "Criei .env a partir de .env.example."
} else {
    Write-Host ".env já existe; vou atualizar só os valores que você informar."
}

New-Item -ItemType Directory -Force -Path (Join-Path $Root "data") | Out-Null
try {
    $uid = & id -u 2>$null
    $gid = & id -g 2>$null
    if ($uid) { Set-EnvValue $envFile "DOCKER_UID" "$uid" }
    if ($gid) { Set-EnvValue $envFile "DOCKER_GID" "$gid" }
} catch {
    # Windows nativo: Docker Desktop costuma aceitar o bind mount sem UID/GID.
}
$categories = Join-Path $Root "config/categories.json"
if (-not (Test-Path $categories)) {
    throw "Arquivo config/categories.json não encontrado."
}

if (Test-Path (Join-Path $Root ".git")) {
    git -C $Root config core.hooksPath .githooks | Out-Null
    Write-Host "Hook de pre-commit apontado para .githooks (detecção de segredos)."
}

$values = Read-EnvFile $envFile
$provider = if ($values["DATA_PROVIDER"]) { $values["DATA_PROVIDER"] } else { "Fake" }

if (-not $NonInteractive) {
    $entered = Read-Host "DATA_PROVIDER (Fake|Pluggy) [$provider]"
    if ($entered) { $provider = $entered }
}

switch -Regex ($provider.Trim()) {
    "^(?i)fake$" { $provider = "Fake" }
    "^(?i)pluggy$" { $provider = "Pluggy" }
    default { throw "DATA_PROVIDER inválido: use Fake ou Pluggy." }
}
Set-EnvValue $envFile "DATA_PROVIDER" $provider

if ($provider -eq "Pluggy" -and -not $NonInteractive) {
    $currentId = $values["CLIENT_ID"]
    $currentItems = $values["ITEM_IDS"]
    $enteredId = Read-Host "CLIENT_ID [$currentId]"
    if ($enteredId) { Set-EnvValue $envFile "CLIENT_ID" $enteredId }
    elseif ($currentId) { Set-EnvValue $envFile "CLIENT_ID" $currentId }

    if ($values["CLIENT_SECRET"]) {
        Write-Host "CLIENT_SECRET já está preenchido no .env. Pressione Enter para manter."
    }
    $enteredSecret = Read-SecretPlain "CLIENT_SECRET"
    if ($enteredSecret) { Set-EnvValue $envFile "CLIENT_SECRET" $enteredSecret }

    $enteredItems = Read-Host "ITEM_IDS (separados por vírgula) [$currentItems]"
    if ($enteredItems) { Set-EnvValue $envFile "ITEM_IDS" $enteredItems }
    elseif ($currentItems) { Set-EnvValue $envFile "ITEM_IDS" $currentItems }
}

Set-EnvValue $envFile "CATEGORIES_PATH" "config/categories.json"
Set-EnvValue $envFile "DATA_DIR" "data"

Write-Host ""
Write-Host "Validando configuração..."
$values = Read-EnvFile $envFile
$fail = $false

if ($values["DATA_PROVIDER"] -notin @("Fake", "Pluggy")) {
    Write-Host "- DATA_PROVIDER deve ser Fake ou Pluggy."
    $fail = $true
}

if ($values["DATA_PROVIDER"] -eq "Pluggy") {
    if (-not $values["CLIENT_ID"]) { Write-Host "- CLIENT_ID é obrigatório no modo Pluggy."; $fail = $true }
    if (-not $values["CLIENT_SECRET"]) { Write-Host "- CLIENT_SECRET é obrigatório no modo Pluggy."; $fail = $true }
    if (-not $values["ITEM_IDS"]) { Write-Host "- ITEM_IDS é obrigatório no modo Pluggy."; $fail = $true }
}

try {
    $json = Get-Content -Path $categories -Raw -Encoding UTF8 | ConvertFrom-Json
    if (-not $json.rules -or $json.rules.Count -lt 1) { throw "rules vazio" }
    foreach ($rule in $json.rules) {
        if (-not $rule.category -or -not $rule.keywords) { throw "regra incompleta" }
    }
    Write-Host "categories.json ok"
} catch {
    Write-Host "- config/categories.json inválido."
    $fail = $true
}

$exampleValues = Read-EnvFile $example
if ($exampleValues["CLIENT_ID"] -or $exampleValues["CLIENT_SECRET"]) {
    Write-Host "- .env.example não pode conter credenciais reais."
    $fail = $true
}

if ($fail) {
    throw "Configuração inválida. Corrija o .env e rode o setup de novo."
}

Write-Host "Configuração válida. DATA_PROVIDER=$($values['DATA_PROVIDER'])"
Write-Host "SQLite local: $(Join-Path $Root 'data')"
Write-Host ""

$startMode = "ask"
if ($NoStart) { $startMode = "none" }
elseif ($Docker) { $startMode = "docker" }
elseif ($Aspire) { $startMode = "aspire" }

if ($startMode -eq "ask" -and -not $NonInteractive) {
    Write-Host "Como deseja subir?"
    Write-Host "  1) Docker Compose"
    Write-Host "  2) .NET Aspire"
    Write-Host "  3) Não subir agora"
    $choice = Read-Host "Escolha [1]"
    if (-not $choice) { $choice = "1" }
    switch ($choice) {
        "1" { $startMode = "docker" }
        "2" { $startMode = "aspire" }
        default { $startMode = "none" }
    }
} elseif ($startMode -eq "ask") {
    $startMode = "none"
}

switch ($startMode) {
    "docker" {
        if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { throw "Docker não encontrado." }
        Write-Host "Subindo com Docker Compose em 127.0.0.1 ..."
        docker compose up --build
    }
    "aspire" {
        if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw ".NET SDK não encontrado." }
        Write-Host "Subindo com .NET Aspire..."
        dotnet run --project (Join-Path $Root "backend/src/OpenFinance.AppHost") --launch-profile http
    }
    default {
        Write-Host "Configuração pronta. Site: http://127.0.0.1:5173"
    }
}
