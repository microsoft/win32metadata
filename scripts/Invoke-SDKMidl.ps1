#Requires -Version 7.0
param(
    [Parameter(Mandatory)][string]$HeaderRoot,
    [Parameter(Mandatory)][string]$ScratchDir,
    [Parameter(Mandatory)][string]$Midl,
    [Parameter(Mandatory)][string]$SdkVersion,
    [string[]]$SelectedPatches = @(),
    [string]$PatchRoot = "$PSScriptRoot\..\generation\WinSDK\patches"
)

$ErrorActionPreference = "Stop"
$midlInputs = @(& "$PSScriptRoot\Get-SDKMidlOutputs.ps1" -HeaderRoot $HeaderRoot -IncludeUnqueued)
$midlOutputs = @($midlInputs | Where-Object { $_.Header })
& "$PSScriptRoot\ApplySDKPatches.ps1" -Phase pre-midl -HeaderRoot $HeaderRoot `
    -SdkVersion $SdkVersion -SelectedPatches $SelectedPatches -PatchRoot $PatchRoot -MidlOutputs $midlOutputs

Write-Host "Converting MIDL attributes to SAL annotations..."
# Convert even unqueued IDLs: other inputs such as strmif.idl include them.
$midlInputs | ForEach-Object {
    $idl = Get-Item -LiteralPath (Join-Path $HeaderRoot $_.Idl)
    & "$PSScriptRoot\ConvertMidlAttributesToSalAnnotations.ps1" $idl.FullName (Join-Path $ScratchDir $idl.Name)
}

$ErrorActionPreference = "Continue"

Write-Host "Recompiling MIDL headers with SAL annotations into $HeaderRoot..."
Write-Host "Midl path: $Midl"
$errorsEncountered = [System.Collections.Concurrent.ConcurrentBag[string]]::new()
$midlOutputs | ForEach-Object -ThrottleLimit ([System.Math]::Max([System.Environment]::ProcessorCount / 2, 2)) -Parallel {
    $destination = Join-Path $using:HeaderRoot $_.Header
    $idl = Get-Item -LiteralPath (Join-Path $using:HeaderRoot $_.Idl)
    $inputFileName = (Join-Path $using:ScratchDir $idl.Name).ToLowerInvariant()
    $outputHeader = [System.IO.Path]::ChangeExtension($inputFileName, "h")
    $outputLog = [System.IO.Path]::ChangeExtension($inputFileName, "txt")
    $midlRsp = [System.IO.Path]::ChangeExtension($inputFileName, "rsp")

    Write-Verbose "MidlRsp: $midlRsp"

    # /sal preserves authored local SAL. /sal_local also guesses In for unannotated COM outputs.
    Set-Content -Path $midlRsp "$inputFileName /out $($using:ScratchDir) /header $outputHeader /no_warn /DUNICODE /D_UNICODE /DWINVER=0x0A00 -D_APISET_MINWIN_VERSION=0x010F /DNTDDI_VERSION=0x0A00000C /DBUILD_UMS_ENABLED=0 /DBUILD_WOW64_ENABLED=0 /DBUILD_ARM64X_ENABLED=0 /DEXECUTABLE_WRITES_SUPPORT=0 -D_USE_DECLSPECS_FOR_SAL=1 -D_CONTROL_FLOW_GUARD_SVCTAB=1 -DMIDL_PASS=1 /D_AMD64_ /D_WIN64 /D_WCHAR_T_DEFINED /no_stamp /nologo /no_settings_comment /lcid 1033 /sal /amd64 /target NT100 /Zp8 /I$($using:ScratchDir) /I$($using:HeaderRoot)\um /I$($using:HeaderRoot)\shared /I$($using:HeaderRoot)\winrt /I""$($using:PSScriptRoot)\inc"""

    & $using:Midl `@$midlRsp 3>&1 2>&1 > $outputLog

    # Grab the midl output because when midl compile fails, it doesn't return 0.
    $midlOutput = Get-Content $outputLog -Raw
    if (($LASTEXITCODE -ne 0) -or $midlOutput.Contains("midl : error")) {
        Write-Error "Failed for $($idl.FullName). See $outputLog"
        Write-Error "Compile manually with '$($using:Midl) @$midlRsp'"
        ($using:errorsEncountered).Add($idl.FullName)
    } else {
        Write-Host "Compiled $($idl.Name)"

        # This line gets pulled out in the Windows build of the header otherwise it won't compile.
        if ($idl.BaseName -eq "d3d10_1") {
            (Get-Content $outputHeader -Raw).Replace("#include ""d3d10.h""`r`n", "") | Set-Content $outputHeader
        }

        Copy-Item $outputHeader $destination
    }
}

if ($errorsEncountered.Count -gt 0) {
    throw "MIDL compile errors encountered. Scroll up to see which IDL files failed to compile."
}

# Post-MIDL patches must use the output map captured before any inputs changed.
$midlOutputs
