param(
    [string[]]$SelectedPatches = $null
)

. "$PSScriptRoot\CommonUtils.ps1"

Install-BuildTools
if ($null -eq $SelectedPatches) { $SelectedPatches = Get-SdkHeaderPatchSelections }

$cppPkgPath = Get-WinSdkCppPkgPath
$sdkBinDir = "$cppPkgPath\c\bin\$([System.IO.Path]::GetFileName($cppPkgPath) -replace "\d+$", "0")\x86"
$sdkIncludeDir = (Get-ChildItem -Path "$cppPkgPath\c\include").FullName
$midl = Join-Path $sdkBinDir "midl.exe"
if (!(Test-Path $sdkBinDir)) {
    Write-Error "Couldn't find $sdkBinDir."
    exit -1
}
if (!(Test-Path $sdkIncludeDir)) {
    Write-Error "Couldn't find $sdkIncludeDir."
    exit -1
}

$vcDirPath = Get-VcDirPath -Arch x86 -HostArch x86
if (!$env:Path.Contains($vcDirPath)) {
    $env:Path += ";$vcDirPath"
}

$annotationHelpers = [IO.File]::ReadAllBytes("$windowsWin32ProjectRoot\RecompiledIdlHeaders\shared\win32metadata_annotations.h")
Write-Host "Cleaning $recompiledIdlHeadersDir and $recompiledIdlHeadersScratchDir..."
Reset-Directory $recompiledIdlHeadersDir
Reset-Directory $recompiledIdlHeadersScratchDir

Write-Host "Copying SDK headers from $sdkIncludeDir to $recompiledIdlHeadersDir..."
Copy-Item "$sdkIncludeDir\um" "$recompiledIdlHeadersDir" -Recurse
Copy-Item "$sdkIncludeDir\shared" "$recompiledIdlHeadersDir" -Recurse
Copy-Item "$sdkIncludeDir\winrt" "$recompiledIdlHeadersDir" -Recurse
Copy-Item "$sdkIncludeDir\ucrt" "$recompiledIdlHeadersDir" -Recurse
[IO.File]::WriteAllBytes("$recompiledIdlHeadersDir\shared\win32metadata_annotations.h", $annotationHelpers)

Write-Host "Copying additional headers from $windowsWin32ProjectRoot\AdditionalHeaders to $recompiledIdlHeadersDir\um..."
Copy-Item "$windowsWin32ProjectRoot\AdditionalHeaders\*" "$recompiledIdlHeadersDir\um" -Recurse

$midlInputs = @(& "$PSScriptRoot\Get-SDKMidlOutputs.ps1" -HeaderRoot $recompiledIdlHeadersDir -IncludeUnqueued)
$midlOutputs = @($midlInputs | Where-Object { $_.Header })
& "$PSScriptRoot\ApplySDKPatches.ps1" -Phase pre-midl -HeaderRoot $recompiledIdlHeadersDir `
    -SdkVersion ([IO.Path]::GetFileName($cppPkgPath)) -SelectedPatches $SelectedPatches -MidlOutputs $midlOutputs

Write-Host "Converting MIDL attributes to SAL annotations..."
$midlInputs | ForEach-Object {
    $idl = Get-Item -LiteralPath (Join-Path $recompiledIdlHeadersDir $_.Idl)
    $useNativeSal = $SelectedPatches -contains "pre-midl/$($idl.Name).patch"
    # Convert MIDL attributes to SAL annotations in all IDL files. Some IDL files are included in others like strmif.idl.
    & $PSScriptRoot\ConvertMidlAttributesToSalAnnotations.ps1 $idl.FullName (Join-Path $recompiledIdlHeadersScratchDir $idl.Name) -Legacy:(!$useNativeSal)
}

$ErrorActionPreference = "Continue"

Write-Host "Recompiling MIDL headers with SAL annotations into $recompiledIdlHeadersDir..."
Write-Host "Midl path: $midl"
$errorsEncountered = [System.Collections.Concurrent.ConcurrentBag[string]]::new()
$midlOutputs | ForEach-Object -ThrottleLimit ([System.Math]::Max([System.Environment]::ProcessorCount / 2, 2)) -Parallel {
    $destination = Join-Path $using:recompiledIdlHeadersDir $_.Header
    $idl = Get-Item -LiteralPath (Join-Path $using:recompiledIdlHeadersDir $_.Idl)
    $inputFileName = (Join-Path $using:recompiledIdlHeadersScratchDir $idl.Name).ToLowerInvariant()
    $outputHeader = [System.IO.Path]::ChangeExtension($inputFileName, "h")
    $outputLog = [System.IO.Path]::ChangeExtension($inputFileName, "txt")
    $midlRsp = [System.IO.Path]::ChangeExtension($inputFileName, "rsp")

    Write-Verbose "MidlRsp: $midlRsp"

    # Write the params as an rsp so we can run later
    $sal = if ($using:SelectedPatches -contains "pre-midl/$($idl.Name).patch") { '/sal /sal_local' } else { '/sal' }
    Set-Content -Path $midlRsp "$inputFileName /out $($using:recompiledIdlHeadersScratchDir) /header $outputHeader /no_warn /DUNICODE /D_UNICODE /DWINVER=0x0A00 -D_APISET_MINWIN_VERSION=0x010F /DNTDDI_VERSION=0x0A00000C /DBUILD_UMS_ENABLED=0 /DBUILD_WOW64_ENABLED=0 /DBUILD_ARM64X_ENABLED=0 /DEXECUTABLE_WRITES_SUPPORT=0 -D_USE_DECLSPECS_FOR_SAL=1 -D_CONTROL_FLOW_GUARD_SVCTAB=1 -DMIDL_PASS=1 /D_AMD64_ /D_WIN64 /D_WCHAR_T_DEFINED /no_stamp /nologo /no_settings_comment /lcid 1033 $sal /amd64 /target NT100 /Zp8 /I$($using:recompiledIdlHeadersScratchDir) /I$($using:recompiledIdlHeadersDir)\um /I$($using:recompiledIdlHeadersDir)\shared /I$($using:recompiledIdlHeadersDir)\winrt /I""$($using:PSScriptRoot)\inc"""

    & $using:midl `@$midlRsp 3>&1 2>&1 > $outputLog

    # Grab the midl output because when midl compile fails, it doesn't return 0.
    $midlOutput = Get-Content $outputLog -Raw
    
    if (($LASTEXITCODE -ne 0) -or $midlOutput.Contains("midl : error")) {
        $midlErrors = $midlOutput -match "midl : error"
        Write-Error "Failed for $($idl.FullName)`n$midlErrors"
        Write-Error "Compile manually with '$($using:midl) @$midlRsp'"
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

if ($errorsEncountered.Count -gt 0)
{
    Write-Error "MIDL compile errors encountered. Scroll up to see which IDL files failed to compile."
    Exit 1
}

$ErrorActionPreference = "Stop"

# Restore headers which have been removed from the SDK but that we still include for compatibility.
$deprecatedHeaders = @(
    # Old ARM headers
    "shared\ksarm.h",
    "shared\kxarm.h",
    "shared\kxarmunw.h",
    # AllJoyn headers
    "um\MSAJTransport.h",
    "um\alljoyn_c\AboutData.h",
    "um\alljoyn_c\AboutDataListener.h",
    "um\alljoyn_c\AboutIcon.h",
    "um\alljoyn_c\AboutIconObj.h",
    "um\alljoyn_c\AboutIconProxy.h",
    "um\alljoyn_c\AboutListener.h",
    "um\alljoyn_c\AboutObj.h",
    "um\alljoyn_c\AboutObjectDescription.h",
    "um\alljoyn_c\AboutProxy.h",
    "um\alljoyn_c\AjAPI.h",
    "um\alljoyn_c\ApplicationStateListener.h",
    "um\alljoyn_c\AuthListener.h",
    "um\alljoyn_c\AutoPinger.h",
    "um\alljoyn_c\BusAttachment.h",
    "um\alljoyn_c\BusListener.h",
    "um\alljoyn_c\BusObject.h",
    "um\alljoyn_c\DBusStdDefines.h",
    "um\alljoyn_c\Init.h",
    "um\alljoyn_c\InterfaceDescription.h",
    "um\alljoyn_c\KeyStoreListener.h",
    "um\alljoyn_c\Message.h",
    "um\alljoyn_c\MessageReceiver.h",
    "um\alljoyn_c\MsgArg.h",
    "um\alljoyn_c\Observer.h",
    "um\alljoyn_c\PasswordManager.h",
    "um\alljoyn_c\PermissionConfigurationListener.h",
    "um\alljoyn_c\PermissionConfigurator.h",
    "um\alljoyn_c\ProxyBusObject.h",
    "um\alljoyn_c\SecurityApplicationProxy.h",
    "um\alljoyn_c\Session.h",
    "um\alljoyn_c\SessionListener.h",
    "um\alljoyn_c\SessionPortListener.h",
    "um\alljoyn_c\Status.h",
    "um\alljoyn_c\TransportMask.h",
    "um\alljoyn_c\version.h",
    "um\p2p.h",
    "um\qcc\platform.h",
    "um\qcc\windows\mapping.h",
    "um\qcc\windows\platform_types.h",
    "um\windows.devices.alljoyn.interop.h",
    "um\windows.devices.alljoyn.interop.idl",
    "winrt\windows.devices.alljoyn.h",
    "winrt\windows.devices.alljoyn.idl",
    "um\opmxbox.h"
)

Write-Host "Restoring headers that are no longer in the SDK..."
$headersToRestore = @()
foreach ($deprecatedHeader in $deprecatedHeaders) {
    $fullPath = Join-Path $recompiledIdlHeadersDir $deprecatedHeader
    if (!(Test-Path $fullPath)) {
        Write-Host "Restoring missing header: $deprecatedHeader"
        $directory = Split-Path $fullPath -Parent
        if (!(Test-Path $directory)) {
            New-Item -ItemType Directory -Path $directory -Force | Out-Null
        }

        $headersToRestore += $fullPath
    }
}

if ($headersToRestore.Count -gt 0) {
    git restore --source=origin/main --worktree -- $headersToRestore
    ThrowOnNativeProcessError
}

& "$PSScriptRoot\ApplySDKPatches.ps1" -Phase post-midl -HeaderRoot $recompiledIdlHeadersDir `
    -SdkVersion ([IO.Path]::GetFileName($cppPkgPath)) -SelectedPatches $SelectedPatches -MidlOutputs $midlOutputs
