# Deploy PartyClap stored procedures using the app's MySQL connection settings.
Set-Location $PSScriptRoot\..
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run -- --deploy-stored-procedures
