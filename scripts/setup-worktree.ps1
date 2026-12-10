<#
.SYNOPSIS
    Prepara una worktree de SmartPocket para desarrollar.

.DESCRIPTION
    - Copia la base SQLite de la worktree principal (backend/db/smartpocket_lite.db) a backend/db/
      de la worktree actual. Si sqlite3 está instalado usa VACUUM INTO, que genera una copia
      consistente aunque la API de la worktree principal esté corriendo. Si no, copia los archivos.
    - Corre pnpm install en webapp/.
    - No aplica migraciones: se aplican a mano durante el trabajo.

    La worktree actual es la del directorio desde donde se ejecuta el script. El hook
    .githooks/post-checkout lo llama automáticamente después de git worktree add.

.PARAMETER Force
    Reemplaza la base de la worktree actual si ya existe.

.PARAMETER SkipInstall
    No corre pnpm install.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File scripts/setup-worktree.ps1
    powershell -ExecutionPolicy Bypass -File scripts/setup-worktree.ps1 -Force
#>
[CmdletBinding()]
param(
    [switch]$Force,
    [switch]$SkipInstall
)

$ErrorActionPreference = 'Stop'
# Sin esto, Windows PowerShell 5.1 escribe los acentos con la página de códigos de la consola
# y se ven mal desde Git Bash (por ejemplo, en la salida del hook).
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$DatabaseFileName = 'smartpocket_lite.db'
$DatabaseRelativeDir = 'backend/db'

function Write-Step([string]$Message) {
    Write-Host "[setup-worktree] $Message" -ForegroundColor Cyan
}

function Write-Warn([string]$Message) {
    Write-Host "[setup-worktree] $Message" -ForegroundColor Yellow
}

function Get-NormalizedPath([string]$Path) {
    return [System.IO.Path]::GetFullPath($Path).TrimEnd('\', '/')
}

function Get-MainWorktreePath {
    # La primera entrada de git worktree list --porcelain es siempre la worktree principal.
    $line = git worktree list --porcelain | Where-Object { $_ -like 'worktree *' } | Select-Object -First 1
    if (-not $line) {
        throw 'No se pudo obtener la worktree principal con git worktree list.'
    }
    return Get-NormalizedPath $line.Substring('worktree '.Length)
}

function Remove-DatabaseFiles([string]$DatabasePath) {
    foreach ($suffix in '', '-wal', '-shm') {
        $file = "$DatabasePath$suffix"
        if (Test-Path -LiteralPath $file) {
            Remove-Item -LiteralPath $file -Force
        }
    }
}

function Copy-Database([string]$SourcePath, [string]$TargetPath) {
    $sqlite = Get-Command sqlite3 -ErrorAction SilentlyContinue
    if ($sqlite) {
        Write-Step 'Copiando la base con sqlite3 (VACUUM INTO)...'
        $escapedTarget = $TargetPath.Replace('\', '/').Replace("'", "''")
        & $sqlite.Source -readonly $SourcePath "VACUUM INTO '$escapedTarget'"
        if ($LASTEXITCODE -ne 0) {
            throw "sqlite3 terminó con código $LASTEXITCODE."
        }

        # VACUUM INTO deja la copia en modo journal "delete". La app abre con Cache=Shared y pide
        # WAL al conectar, y ese cambio falla ("attempt to write a readonly database"), así que
        # la copia se deja en WAL, igual que la original.
        & $sqlite.Source $TargetPath 'PRAGMA journal_mode=WAL;' | Out-Null
        if ($LASTEXITCODE -ne 0) {
            throw "sqlite3 terminó con código $LASTEXITCODE al activar WAL."
        }
        return
    }

    Write-Warn 'sqlite3 no está instalado: se copian los archivos (.db y -wal).'
    Write-Warn 'La API de la worktree principal debería estar detenida; si está escribiendo, la copia puede quedar inconsistente.'
    Write-Warn 'Para evitarlo, instalá sqlite3: winget install SQLite.SQLite'

    Copy-Item -LiteralPath $SourcePath -Destination $TargetPath
    $walPath = "$SourcePath-wal"
    if (Test-Path -LiteralPath $walPath) {
        Copy-Item -LiteralPath $walPath -Destination "$TargetPath-wal"
    }
}

function Initialize-Database([string]$MainWorktree, [string]$CurrentWorktree) {
    if ($MainWorktree -eq $CurrentWorktree) {
        Write-Step 'Esta es la worktree principal: no se copia la base.'
        return
    }

    $sourcePath = Join-Path $MainWorktree "$DatabaseRelativeDir/$DatabaseFileName"
    $targetDir = Join-Path $CurrentWorktree $DatabaseRelativeDir
    $targetPath = Join-Path $targetDir $DatabaseFileName

    if (-not (Test-Path -LiteralPath $sourcePath)) {
        Write-Warn "No hay base en la worktree principal ($sourcePath)."
        Write-Warn 'Creá una vacía con: dotnet ef database update --project SmartPocket.Persistence (desde backend/src)'
        return
    }

    if (Test-Path -LiteralPath $targetPath) {
        if (-not $Force) {
            Write-Step "Ya existe una base en $targetPath; no se reemplaza (usá -Force para reemplazarla)."
            return
        }
        Write-Step 'Reemplazando la base existente (-Force).'
        Remove-DatabaseFiles $targetPath
    }

    New-Item -ItemType Directory -Force -Path $targetDir | Out-Null
    Copy-Database -SourcePath $sourcePath -TargetPath $targetPath
    Write-Step "Base copiada en $targetPath"
}

function Install-WebappDependencies([string]$CurrentWorktree) {
    if ($SkipInstall) {
        Write-Step 'Se omite pnpm install (-SkipInstall).'
        return
    }

    if (-not (Get-Command pnpm -ErrorAction SilentlyContinue)) {
        Write-Warn 'pnpm no está instalado: corré pnpm install en webapp/ a mano.'
        return
    }

    Write-Step 'Instalando dependencias de webapp/ (pnpm install)...'
    Push-Location (Join-Path $CurrentWorktree 'webapp')
    try {
        pnpm install
        if ($LASTEXITCODE -ne 0) {
            throw "pnpm install terminó con código $LASTEXITCODE."
        }
    }
    finally {
        Pop-Location
    }
}

$currentWorktree = Get-NormalizedPath (git rev-parse --show-toplevel)
if ($LASTEXITCODE -ne 0) {
    throw 'El directorio actual no está dentro de un repositorio git.'
}
$mainWorktree = Get-MainWorktreePath

Write-Step "Worktree actual:    $currentWorktree"
Write-Step "Worktree principal: $mainWorktree"

Initialize-Database -MainWorktree $mainWorktree -CurrentWorktree $currentWorktree
Install-WebappDependencies -CurrentWorktree $currentWorktree

Write-Host ''
Write-Step 'Listo. Las migraciones no se aplican automáticamente. Cuando las necesites:'
Write-Host '    cd backend/src'
Write-Host '    dotnet ef database update --project SmartPocket.Persistence'
