<#
.SYNOPSIS
    Builds RDPForms in Release and produces a zip and a signed MSIX package.

.DESCRIPTION
    Output (in -OutputDir):
      RDPForms-<version>.zip    portable files (RDPForms, DPAPIEncrypt, sample rdpList.xml, README)
      RDPForms-<version>.msix   signed MSIX package
      RDPForms-<version>.cer    public certificate, only when signed with a generated self-signed certificate

    Signing: pass -CertificatePath/-CertificatePassword (PFX). Without them a self-signed
    certificate (CN=RDPForms) is generated for this run; users must trust the .cer to install the MSIX.

.EXAMPLE
    ./build/package.ps1
    ./build/package.ps1 -Tag v1.0.8 -CertificatePath cert.pfx -CertificatePassword secret
#>
[CmdletBinding()]
param(
    [string] $OutputDir = 'artifacts',
    # When given (e.g. "v1.0.8"), must match the csproj <Version>.
    [string] $Tag,
    [string] $CertificatePath,
    [string] $CertificatePassword,
    [string] $TimestampUrl = 'http://timestamp.digicert.com'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$OutputDir = [IO.Path]::GetFullPath((Join-Path $root $OutputDir))

function Invoke-Native {
    param([string] $Exe, [string[]] $Arguments)
    & $Exe @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$([IO.Path]::GetFileName($Exe)) failed with exit code $LASTEXITCODE" }
}

function Find-SdkTool([string] $Name) {
    $kits = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
    $tool = Get-ChildItem $kits -Directory -Filter '10.*' |
        Sort-Object { [version]$_.Name } -Descending |
        ForEach-Object { Join-Path $_.FullName "x64\$Name" } |
        Where-Object { Test-Path $_ } |
        Select-Object -First 1
    if (-not $tool) { throw "$Name not found under $kits" }
    return $tool
}

# --- Version ---------------------------------------------------------------
[xml] $csproj = Get-Content (Join-Path $root 'RDPForms\RDPForms.csproj') -Raw
$version = @($csproj.Project.PropertyGroup | ForEach-Object { $_.SelectSingleNode('*[local-name()="Version"]') } |
    Where-Object { $_ } | Select-Object -First 1)[0].InnerText
if (-not $version) { throw 'No <Version> in RDPForms.csproj' }
if ($Tag -and $Tag -ne "v$version") { throw "Tag '$Tag' does not match csproj <Version> $version (expected v$version)" }

$parts = $version.Split('.')
while ($parts.Count -lt 4) { $parts += '0' }
$msixVersion = ($parts[0..3]) -join '.'
Write-Host "Version $version (MSIX $msixVersion)"

# --- Build -----------------------------------------------------------------
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw 'MSBuild not found' }

$sln = Join-Path $root 'RDPForms.sln'
# Visual Studio's MSBuild, not `dotnet build`: the COM references (MSTSCLib, AxMSTSCLib) need it.
Invoke-Native $msbuild @($sln, '-t:restore', '-nologo', '-v:m')
Invoke-Native $msbuild @($sln, '-t:Rebuild', '-p:Configuration=Release', '-m', '-nologo', '-v:m')

# --- Stage -----------------------------------------------------------------
$work = Join-Path $OutputDir 'work'
$appDir = Join-Path $work 'app'
Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $appDir | Out-Null

$appBin = Join-Path $root 'RDPForms\bin\Release\net9.0-windows'
$toolBin = Join-Path $root 'DPAPIEncrypt\bin\Release\net9.0-windows'

# Both builds go into one folder (framework-dependent .NET 9: exe host, dll, runtimeconfig, deps, references).
# DPAPIEncrypt's files that RDPForms already ships (ProtectedData) are the same and are not copied twice.
function Copy-BuildOutput([string] $from) {
    Get-ChildItem $from -Recurse -File | Where-Object { $_.Extension -ne '.pdb' } | ForEach-Object {
        $target = Join-Path $appDir $_.FullName.Substring($from.Length).TrimStart('\')
        if (-not (Test-Path $target)) {
            New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
            Copy-Item $_.FullName $target
        }
    }
}
Copy-BuildOutput $appBin
Copy-BuildOutput $toolBin
foreach ($required in 'RDPForms.exe', 'RDPForms.dll', 'RDPForms.runtimeconfig.json', 'Interop.MSTSCLib.dll',
        'AxInterop.MSTSCLib.dll', 'CredentialManagement.dll', 'DPAPIEncrypt.exe', 'DPAPIEncrypt.dll') {
    if (-not (Test-Path (Join-Path $appDir $required))) { throw "Build output is missing $required" }
}

$baseName = "RDPForms-$version"
New-Item -ItemType Directory -Force $OutputDir | Out-Null
Get-ChildItem $OutputDir -File -Filter "$baseName.*" | Remove-Item -Force

# --- Zip -------------------------------------------------------------------
$zipDir = Join-Path $work 'zip'
Copy-Item $appDir $zipDir -Recurse
Copy-Item (Join-Path $root 'README.md') $zipDir
$zipPath = Join-Path $OutputDir "$baseName.zip"
Compress-Archive -Path (Join-Path $zipDir '*') -DestinationPath $zipPath
Write-Host "Created $zipPath"

# --- Certificate -----------------------------------------------------------
$cerPath = $null
if ($CertificatePath) {
    $pfxPath = (Resolve-Path $CertificatePath).Path
    $pfxPassword = $CertificatePassword
} else {
    Write-Host 'No certificate given; generating a self-signed one (CN=RDPForms).'
    $rsa = [System.Security.Cryptography.RSA]::Create(2048)
    $request = [System.Security.Cryptography.X509Certificates.CertificateRequest]::new(
        'CN=RDPForms', $rsa, [System.Security.Cryptography.HashAlgorithmName]::SHA256,
        [System.Security.Cryptography.RSASignaturePadding]::Pkcs1)
    $request.CertificateExtensions.Add(
        [System.Security.Cryptography.X509Certificates.X509BasicConstraintsExtension]::new($false, $false, 0, $true))
    $request.CertificateExtensions.Add(
        [System.Security.Cryptography.X509Certificates.X509KeyUsageExtension]::new(
            [System.Security.Cryptography.X509Certificates.X509KeyUsageFlags]::DigitalSignature, $true))
    $codeSigning = [System.Security.Cryptography.OidCollection]::new()
    [void] $codeSigning.Add([System.Security.Cryptography.Oid]::new('1.3.6.1.5.5.7.3.3'))
    $request.CertificateExtensions.Add(
        [System.Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension]::new($codeSigning, $false))
    $generated = $request.CreateSelfSigned([DateTimeOffset]::Now.AddDays(-1), [DateTimeOffset]::Now.AddYears(3))

    $pfxPassword = [Guid]::NewGuid().ToString('N')
    $pfxPath = Join-Path $work 'selfsigned.pfx'
    [IO.File]::WriteAllBytes($pfxPath, $generated.Export('Pfx', $pfxPassword))
    $cerPath = Join-Path $OutputDir "$baseName.cer"
    [IO.File]::WriteAllBytes($cerPath, $generated.Export('Cert'))
}

$cert = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new($pfxPath, $pfxPassword)
$publisher = $cert.Subject
$publisherDisplayName = $cert.GetNameInfo([System.Security.Cryptography.X509Certificates.X509NameType]::SimpleName, $false)
Write-Host "Signing as $publisher"

# --- MSIX ------------------------------------------------------------------
$msixDir = Join-Path $work 'msix'
Copy-Item $appDir $msixDir -Recurse
Copy-Item (Join-Path $root 'packaging\Assets') (Join-Path $msixDir 'Assets') -Recurse
$manifest = (Get-Content (Join-Path $root 'packaging\AppxManifest.xml') -Raw).
    Replace('$VERSION$', $msixVersion).
    Replace('$PUBLISHER$', [Security.SecurityElement]::Escape($publisher)).
    Replace('$PUBLISHER_DISPLAY_NAME$', [Security.SecurityElement]::Escape($publisherDisplayName))
[IO.File]::WriteAllText((Join-Path $msixDir 'AppxManifest.xml'), $manifest, [Text.UTF8Encoding]::new($false))

$msixPath = Join-Path $OutputDir "$baseName.msix"
Invoke-Native (Find-SdkTool 'makeappx.exe') @('pack', '/d', $msixDir, '/p', $msixPath, '/o')

$signArgs = @('sign', '/fd', 'SHA256', '/f', $pfxPath, '/p', $pfxPassword)
if ($TimestampUrl) { $signArgs += @('/tr', $TimestampUrl, '/td', 'SHA256') }
Invoke-Native (Find-SdkTool 'signtool.exe') ($signArgs + $msixPath)
Write-Host "Created $msixPath"

Remove-Item $work -Recurse -Force
Get-ChildItem $OutputDir -File -Filter "$baseName.*" | Select-Object Name, Length | Format-Table | Out-String | Write-Host
