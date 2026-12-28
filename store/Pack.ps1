param([string]$Tag)
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $sdk=Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" |
        Sort-Object { [version]$_.Directory.Parent.Name } -Descending | Select-Object -First 1
    if(!$sdk){throw 'Install the Windows SDK with MakeAppx.exe'}
    $root=New-Item -ItemType Directory -Force dist/store
    $package=New-Item -ItemType Directory -Force dist/store/package
    $listing=New-Item -ItemType Directory -Force dist/store/partner-center
    & .\build.cmd store
    if($LASTEXITCODE){throw 'Store build failed'}
    $exe=Join-Path $package.FullName 'rozora.exe'
    $version=[Reflection.AssemblyName]::GetAssemblyName($exe).Version
    if($version.Revision -ne 0 -or $version.Major -lt 1){throw 'Store version must have a positive major and zero revision'}
    if($Tag -and $Tag -cne "v$($version.ToString(3))"){throw 'Tag does not match Store build'}
    $bytes=[IO.File]::ReadAllBytes($exe)
    $strings=[Text.Encoding]::ASCII.GetString($bytes)
    if($strings -match 'CompleteUpdate|CheckUpdates|SetStartup' -or !$strings.Contains('OpenStore')){
        throw 'Wrong edition or portable update/startup code included'
    }
    & .\build.cmd storeverify
    if($LASTEXITCODE){throw 'Store verification build failed'}
    $test=Start-Process -FilePath (Resolve-Path dist/store/Verify.exe) -WindowStyle Hidden -PassThru
    if(!$test.WaitForExit(120000)){$test.Kill();throw 'Store tests timed out'}
    if($test.ExitCode){
        if(Test-Path dist/store/failure.txt){Get-Content dist/store/failure.txt}
        throw 'Store tests failed'
    }
    [xml]$manifest=Get-Content store/AppxManifest.xml -Raw
    $manifest.Package.Identity.Version=$version.ToString()
    $manifest.Save((Join-Path $package.FullName 'AppxManifest.xml'))
    Copy-Item -LiteralPath 'rozora.exe.config','outlook.ps1','LICENSE' -Destination $package.FullName
    # Only explicit runtime files and rendered icons are eligible for inclusion.
    $files=@('AppxManifest.xml','rozora.exe','rozora.exe.config','outlook.ps1','LICENSE')
    $files+=Get-ChildItem dist/store/package/Assets/*.png | ForEach-Object { "Assets\$($_.Name)" }
    $map=@('[Files]') + @($files | ForEach-Object { '"{0}" "{1}"' -f (Join-Path $package.FullName $_),$_ })
    $map | Set-Content dist/store/files.txt -Encoding utf8BOM
    $msix=Join-Path $root.FullName "Rozora-$version-x64.msix"
    & $sdk.FullName pack /o /f dist/store/files.txt /p $msix /h SHA256
    if($LASTEXITCODE){throw 'MSIX validation or packaging failed'}
    $unpacked=Join-Path $root.FullName 'inspection'
    & $sdk.FullName unpack /o /p $msix /d $unpacked
    if($LASTEXITCODE){throw 'MSIX unpack failed'}
    foreach($file in $files){
        if((Get-FileHash (Join-Path $package.FullName $file)).Hash -ne (Get-FileHash (Join-Path $unpacked $file)).Hash){
            throw "Unexpected packaged bytes for $file"
        }
    }
    $shots=Get-ChildItem dist/store/screens/*.png
    $banners=Get-ChildItem dist/store/banners/*.png
    if($shots.Count -ne 10 -or $banners.Count -ne 10){throw "Incomplete listing artwork"}
    $assets=@($shots.FullName)+@('dist/store/Hero.png','dist/store/AppTile.png','store/Listing.md')
    Copy-Item -LiteralPath $assets -Destination $listing.FullName
    Compress-Archive -LiteralPath $assets -DestinationPath dist/store/Rozora-Listing.zip -Force
    Compress-Archive -LiteralPath $banners.FullName -DestinationPath dist/store/Rozora-Banners.zip -Force
    Write-Output "Verified $msix for Partner Center (unsigned)"
} finally { Pop-Location }
