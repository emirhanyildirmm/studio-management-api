# Supabase baglanti bilgisini bu bilgisayardaki user-secrets alanina kaydeder. Proje dosyalarina sifre yazmaz.
# Calistirma: powershell -ExecutionPolicy Bypass -File scripts/supabase-baglan.ps1
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
Write-Host 'Supabase > Connect > Session pooler bolumundeki bilgileri girin.'
$hostName = (Read-Host 'Host (ornek: aws-0-eu-central-1.pooler.supabase.com)').Trim()
$port = (Read-Host 'Port (bos birakirsaniz 5432)').Trim()
if (-not $port) { $port = '5432' }
$ref = (Read-Host 'Proje kodu (pooler kullanici adinda postgres. sonrasindaki kisim)').Trim()
$secure = Read-Host 'studio_backend sifresi (ALTER ROLE ile belirlediginiz)' -AsSecureString
$password = (New-Object System.Net.NetworkCredential('', $secure)).Password
$certificate = (Read-Host 'Supabase CA sertifikasinin yolu (yoksa bos birakin)').Trim('" ')
# Sertifika varsa sunucunun kimligi de dogrulanir; yoksa baglanti yalnizca sifrelenir.
$ssl = if ($certificate) { "SSL Mode=VerifyFull;Root Certificate=$certificate" } else { 'SSL Mode=Require' }
$quoted = '"' + $password.Replace('"', '""') + '"'
$connection = "Host=$hostName;Port=$port;Database=postgres;Username=studio_backend.$ref;Password=$quoted;$ssl;Timeout=15"
@{ 'ConnectionStrings:StudioDatabase' = $connection } | ConvertTo-Json | dotnet user-secrets set
if ($LASTEXITCODE -ne 0) { throw 'Baglanti kaydedilemedi.' }
Write-Host 'Kaydedildi. Simdi calistirin: dotnet run --launch-profile supabase'
