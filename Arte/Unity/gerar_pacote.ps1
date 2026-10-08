# Gera o pacote de modelos (AssetBundle) a partir dos FBX e texturas de Arte\Modelos, sem abrir o Unity.
# Uso:  powershell -ExecutionPolicy Bypass -File Arte\Unity\gerar_pacote.ps1
# Depois e so compilar o mod (dotnet build): o pacote de Arte\Pacotes entra na DLL.
$ErrorActionPreference = "Stop"
$raiz   = Split-Path (Split-Path $PSScriptRoot)
$unity  = "C:\Program Files\Unity\Hub\Editor\6000.0.75f1\Editor\Unity.exe"   # tem de ser a versao do jogo
$proj   = "C:\UnityProjetos\CantigasDeValhalla"                              # fora do OneDrive (a pasta Library pesa muitos GB)
$log    = Join-Path $env:TEMP "unity_pacote.log"

if (-not (Test-Path $unity)) { throw "Unity 6000.0.75f1 nao encontrado: $unity" }
New-Item -ItemType Directory -Force -Path "$proj\Assets\Modelos\Texturas", "$proj\Assets\Editor" | Out-Null

Copy-Item "$raiz\Arte\Modelos\*.fbx" "$proj\Assets\Modelos\" -Force
Copy-Item "$raiz\Arte\Modelos\Texturas\*.png" "$proj\Assets\Modelos\Texturas\" -Force
Copy-Item "$PSScriptRoot\GerarPacote.cs" "$proj\Assets\Editor\GerarPacote.cs" -Force

$p = Start-Process -FilePath $unity -PassThru -WindowStyle Hidden -ArgumentList @(
  "-batchmode", "-nographics", "-quit", "-projectPath", "`"$proj`"",
  "-executeMethod", "GerarPacote.Gerar", "-logFile", "`"$log`"")
$p.WaitForExit(900000) | Out-Null
Select-String -Path $log -Pattern "\[GerarPacote\]|error CS|FALHA" | ForEach-Object { $_.Line.Trim() }
if ($p.ExitCode -ne 0) { throw "O Unity terminou com erro (codigo $($p.ExitCode)). Veja $log" }

New-Item -ItemType Directory -Force -Path "$raiz\Arte\Pacotes" | Out-Null
Copy-Item "$proj\Pacotes\instrumentos_modelos" "$raiz\Arte\Pacotes\instrumentos_modelos" -Force
"Pacote copiado para Arte\Pacotes."