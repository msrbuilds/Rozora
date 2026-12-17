[CmdletBinding(DefaultParameterSetName='Build')]
param(
    [string]$Tag,
    [Parameter(Mandatory,ParameterSetName='Signed')]
    [ValidateNotNullOrEmpty()]
    [string]$SignedExecutable
)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Force dist | Out-Null
    if($PSCmdlet.ParameterSetName -eq 'Signed'){
        if(!$Tag){throw 'A matching release tag is required for a signed build'}
        $source=Get-Item -LiteralPath $SignedExecutable
        if($source.Name -cne 'rozora.exe' -or $source.PSIsContainer){throw 'Expected signed rozora.exe'}
        $signature=Get-AuthenticodeSignature -LiteralPath $source.FullName
        if($signature.Status -ne 'Valid' -or $signature.SignatureType -ne 'Authenticode'){
            throw "Invalid Authenticode signature: $($signature.Status)"
        }
        if(!$signature.TimeStamperCertificate){throw 'Missing Authenticode timestamp'}
        $publisher=$signature.SignerCertificate.GetNameInfo('SimpleName',$false)
        if($publisher -cne 'SignPath Foundation'){throw "Unexpected publisher: $publisher"}
        $assembly=[Reflection.AssemblyName]::GetAssemblyName($source.FullName)
        if($assembly.Name -cne 'rozora' -or "v$($assembly.Version.ToString(3))" -cne $Tag -or $assembly.Version.Revision -ne 0){
            throw 'Signed executable does not match Rozora release tag'
        }
        Copy-Item -LiteralPath $source.FullName -Destination dist\rozora.exe -Force
        Write-Output "Verified timestamped signature by $publisher"
    } else {
        & .\build.cmd release
        if($LASTEXITCODE){throw 'Release compilation failed'}
    }
    $version=[Reflection.AssemblyName]::GetAssemblyName((Resolve-Path dist\rozora.exe).Path).Version.ToString(3)
    if($Tag -and $Tag -cne "v$version"){throw "Tag must match v$version in Updates.cs"}
    $zip='dist\Rozora-win-x64.zip'
    $files=@('dist\rozora.exe','rozora.exe.config','outlook.ps1','claude-usage.cjs','README.md')
    Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
    if($PSCmdlet.ParameterSetName -eq 'Signed'){
        # Verify the exact bytes distributed to users, after compression.
        $archive=[IO.Compression.ZipFile]::OpenRead((Resolve-Path $zip).Path)
        try {
            $stream=$archive.GetEntry('rozora.exe').Open()
            try {
                if((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $source.FullName).Hash){
                    throw 'Packaged executable differs from SignPath output'
                }
            } finally { $stream.Dispose() }
        } finally { $archive.Dispose() }
    }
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
    # Only promote the portable executable after the complete package passes.
    if ($env:GITHUB_ACTIONS -ne 'true') {
        $exe = Get-Item -LiteralPath 'dist\rozora.exe'
        $expected = (Get-FileHash -LiteralPath $exe.FullName).Hash
        $targets = @('rozora.exe')
        if (Test-Path -LiteralPath 'Updated.exe') { $targets += 'Updated.exe' }
        foreach ($name in $targets) {
            $target = Join-Path $PSScriptRoot $name
            if ((Test-Path -LiteralPath $target) -and (Get-FileHash -LiteralPath $target).Hash -eq $expected) { continue }
            $stage = Join-Path $exe.DirectoryName ([guid]::NewGuid().ToString() + '.exe')
            try {
                Copy-Item -LiteralPath $exe.FullName -Destination $stage
                if ((Get-FileHash -LiteralPath $stage).Hash -ne $expected) { throw 'Copy verification failed' }
                if (Test-Path -LiteralPath $target) {
                    [IO.File]::Replace($stage, $target, [NullString]::Value)
                } else {
                    [IO.File]::Move($stage, $target)
                }
                Write-Output "Updated $name to v$version"
            } catch {
                throw "Could not refresh $target. Close any running copy and retry. $($_.Exception.Message)"
            } finally {
                if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage }
            }
        }
    }
    Write-Output "Verified Rozora v$version  $hash"
} finally { Pop-Location }
