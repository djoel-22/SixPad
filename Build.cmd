@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "SPDIR=%CD%"
set "NATIVE=%CD%\work"
if not exist work mkdir work
set "TEMP=%NATIVE%"
set "TMP=%NATIVE%"
set "DOTNET_CLI_HOME=%SPDIR%\stage"
set "DOTNET_GENERATE_ASPNET_CERTIFICATE=false"
set "DOTNET_NOLOGO=true"
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "NUGET_PACKAGES=%SPDIR%\stage\packages"
dotnet publish src\SixPad.csproj -c Release -o app -p:UseSharedCompilation=false -p:NuGetAudit=false || exit /b 1
popd
exit /b 0
