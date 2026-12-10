# Monta o pacote do Thunderstore: Pacote\Cantigas_de_Valhalla-<versao>.zip
# Uso (na raiz do repositorio):  powershell -ExecutionPolicy Bypass -File Thunderstore\empacotar.ps1
# Compile antes:  dotnet build -c Release
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$raiz = Split-Path $PSScriptRoot
$dll = Join-Path $raiz "bin\Release\netstandard2.1\CantigasDeValhalla.dll"
if (-not (Test-Path $dll)) { throw "Compile antes: dotnet build -c Release" }

$manifest = Get-Content (Join-Path $PSScriptRoot "manifest.json") -Raw | ConvertFrom-Json
$destino = Join-Path $raiz "Pacote"
New-Item -ItemType Directory -Force -Path $destino | Out-Null
$zipPath = Join-Path $destino ("{0}-{1}.zip" -f $manifest.name, $manifest.version_number)
if (Test-Path $zipPath) { [IO.File]::Delete($zipPath) }

# Arquivos do pacote: nome dentro do zip -> arquivo em disco (barras normais, como o Thunderstore espera)
$itens = [ordered]@{}
$itens["manifest.json"] = Join-Path $PSScriptRoot "manifest.json"
$itens["icon.png"] = Join-Path $PSScriptRoot "icon.png"
$itens["README.md"] = Join-Path $raiz "README.md"
$itens["CHANGELOG.md"] = Join-Path $raiz "CHANGELOG.md"
$itens["LICENSE"] = Join-Path $raiz "LICENSE"
$itens["LICENSE-ASSETS.md"] = Join-Path $raiz "LICENSE-ASSETS.md"
# O gerenciador de mods junta numa pasta só tudo o que fica fora de "plugins/".
# Dentro dela a estrutura é mantida, e o mod precisa de Audio/<instrumento>/ ao lado da DLL.
$itens["plugins/CantigasDeValhalla.dll"] = $dll

$samples = Join-Path $raiz "Samples"
foreach ($f in Get-ChildItem $samples -Recurse -File -Filter *.wav) {
    $rel = $f.FullName.Substring($samples.Length + 1).Replace("\", "/")
    $itens["plugins/Audio/$rel"] = $f.FullName
}

$zip = [IO.Compression.ZipFile]::Open($zipPath, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($nome in $itens.Keys) {
        if (-not (Test-Path $itens[$nome])) { throw "Falta o arquivo: $($itens[$nome])" }
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $itens[$nome], $nome, [IO.Compression.CompressionLevel]::Optimal)
    }
}
finally { $zip.Dispose() }

"{0} ({1:N1} MB, {2} arquivos)" -f $zipPath, ((Get-Item $zipPath).Length / 1MB), $itens.Count
