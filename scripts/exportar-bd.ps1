<#
  Exporta a base de dados MyHotels (LocalDB) para entrega:
    - um backup completo (MyHotels.bak)
    - uma cópia dos ficheiros MyHotels.mdf / MyHotels_log.ldf (com a BD desligada)
  Uso (na raiz do repositório, com a API/Admin parados):
    powershell -ExecutionPolicy Bypass -File scripts\exportar-bd.ps1
#>
param(
    [string]$Instancia = "(localdb)\mssqllocaldb",
    [string]$BaseDados = "MyHotels",
    [string]$Destino = (Join-Path $PSScriptRoot "..\entrega\BaseDados")
)

$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force $Destino | Out-Null
$Destino = (Resolve-Path $Destino).Path
$bak = Join-Path $Destino "$BaseDados.bak"

Write-Host "1/3 Backup para $bak"
sqlcmd -S $Instancia -E -b -Q "BACKUP DATABASE [$BaseDados] TO DISK = N'$bak' WITH INIT, FORMAT"

Write-Host "2/3 Localizar ficheiros .mdf/.ldf"
$ficheiros = sqlcmd -S $Instancia -E -h -1 -W -Q "SET NOCOUNT ON; SELECT physical_name FROM sys.master_files WHERE database_id = DB_ID('$BaseDados')"
$ficheiros = $ficheiros | Where-Object { $_ -and $_.Trim() -ne "" } | ForEach-Object { $_.Trim() }

Write-Host "3/3 Desligar a BD, copiar os ficheiros e voltar a ligar"
sqlcmd -S $Instancia -E -b -Q "ALTER DATABASE [$BaseDados] SET OFFLINE WITH ROLLBACK IMMEDIATE"
try {
    foreach ($f in $ficheiros) { Copy-Item $f $Destino -Force; Write-Host "   copiado $f" }
}
finally {
    sqlcmd -S $Instancia -E -b -Q "ALTER DATABASE [$BaseDados] SET ONLINE"
}

Write-Host "Concluído: $Destino"
