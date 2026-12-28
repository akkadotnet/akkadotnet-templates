Set-StrictMode -Version latest
$ErrorActionPreference = "Stop"
$PSNativeCommandUseErrorActionPreference = $true

$output = Join-Path $PSScriptRoot "../artifacts/template-smoke"
if (Test-Path $output) {
    Remove-Item -Recurse -Force $output
}

foreach ($language in @("C#", "F#")) {
    $languageName = $language.Replace("#", "Sharp")
    foreach ($template in @("akka.console", "akka.streams")) {
        $projectName = $template.Replace(".", "") + $languageName
        $projectPath = Join-Path $output $projectName
        dotnet new $template --language $language --name $projectName --output $projectPath
        dotnet build $projectPath -c Release -bl:"$projectPath/build.binlog"
    }
}

foreach ($discovery in @("redis", "azure")) {
    $solutionName = "ClusterWeb$discovery"
    $solutionPath = Join-Path $output $solutionName
    dotnet new akka.cluster.webapi --Discovery $discovery --name $solutionName --output $solutionPath
    $appHostProgram = Join-Path $solutionPath "src/$solutionName.AppHost/Program.cs"
    $discoveryCall = if ($discovery -eq "azure") { 'AddAzureStorage(' } else { 'AddRedis(' }
    if (-not (Select-String -Path $appHostProgram -Pattern $discoveryCall -SimpleMatch -Quiet)) {
        throw "The generated AppHost is missing its $discovery discovery resource."
    }

    dotnet build $solutionPath -c Release -bl:"$solutionPath/build.binlog"
    Push-Location $solutionPath
    try {
        dotnet test -c Release --no-build
    }
    finally {
        Pop-Location
    }

    $appProject = Join-Path $solutionPath "src/$solutionName.App/$solutionName.App.csproj"
    dotnet publish $appProject -c Release -t:PublishContainer `
        -p:ContainerArchiveOutputPath="$solutionPath/app.tar.gz" -bl:"$solutionPath/container.binlog"
}
