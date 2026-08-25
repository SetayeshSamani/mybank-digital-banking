param(
    [string]$BaseUrl = "http://127.0.0.1:5184"
)

$ErrorActionPreference = "Stop"
$bankSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession

Write-Host "[1/4] Landing page"
$landingResponse = Invoke-WebRequest -Uri "$BaseUrl/" -WebSession $bankSession -UseBasicParsing
if ($landingResponse.StatusCode -ne 200 -or -not $landingResponse.Content.Contains("<!DOCTYPE html>")) {
    throw "Landing page smoke test failed."
}

Write-Host "[2/4] Login and anti-forgery token"
$loginPage = Invoke-WebRequest -Uri "$BaseUrl/auth/login" -WebSession $bankSession -UseBasicParsing
$tokenMatch = [regex]::Match(
    $loginPage.Content,
    'name="__RequestVerificationToken" type="hidden" value="([^"]+)"')

if (-not $tokenMatch.Success) {
    throw "Anti-forgery token was not found."
}

$loginBody = @{
    Email = "demo@mybank.local"
    Password = "Demo1234"
    RememberMe = "false"
    __RequestVerificationToken = $tokenMatch.Groups[1].Value
}

$loginResponse = Invoke-WebRequest `
    -Uri "$BaseUrl/auth/login" `
    -Method Post `
    -Body $loginBody `
    -WebSession $bankSession `
    -UseBasicParsing

if ($loginResponse.StatusCode -ne 200) {
    throw "Login smoke test failed."
}

Write-Host "[3/4] Authenticated dashboard"
$dashboardResponse = Invoke-WebRequest `
    -Uri "$BaseUrl/dashboard" `
    -WebSession $bankSession `
    -UseBasicParsing

if ($dashboardResponse.StatusCode -ne 200 -or -not $dashboardResponse.Content.Contains("data-dashboard")) {
    throw "Dashboard smoke test failed."
}

Write-Host "[4/4] Dashboard API"
$apiResponse = Invoke-RestMethod `
    -Uri "$BaseUrl/api/dashboard" `
    -WebSession $bankSession `
    -Method Get

if (-not $apiResponse.success -or $apiResponse.data.accounts.Count -lt 1) {
    throw "Dashboard API smoke test failed."
}

Write-Host "SMOKE TEST PASSED" -ForegroundColor Green
