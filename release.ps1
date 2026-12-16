param([string]$Tag)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Force dist | Out-Null
    & .\build.cmd release
    if($LASTEXITCODE){throw 'Release compilation failed'}
    $version=[Reflection.AssemblyName]::GetAssemblyName((Resolve-Path dist\rozora.exe).Path).Version.ToString(3)
    if($Tag -and $Tag -cne "v$version"){throw "Tag must match v$version in Updates.cs"}
    $zip='dist\Rozora-win-x64.zip'
    $files=@('dist\rozora.exe','rozora.exe.config','outlook.ps1','claude-usage.cjs','README.md')
    Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
    $hash=(Get-FileHash -Algorithm SHA256 -LiteralPath $zip).Hash.ToLowerInvariant()
    "$hash  Rozora-win-x64.zip" | Set-Content "$zip.sha256" -Encoding Ascii
    & .\build.cmd verify
    if($LASTEXITCODE){throw 'Verification build failed'}
    $test=Start-Process -FilePath (Resolve-Path dist\Verify.exe).Path -WindowStyle Hidden -PassThru
    if(!$test.WaitForExit(30000)){ $test.Kill();throw 'Verification timed out' }
    if($test.ExitCode -ne 0){
        if(Test-Path dist\failure.txt){Get-Content dist\failure.txt}
        throw 'Verification failed'
    }
    Write-Output "Verified Rozora v$version  $hash"
} finally { Pop-Location }
