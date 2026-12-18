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

$midlOutputs = @(& "$PSScriptRoot\Invoke-SDKMidl.ps1" -HeaderRoot $recompiledIdlHeadersDir `
    -ScratchDir $recompiledIdlHeadersScratchDir -Midl $midl `
    -SdkVersion ([IO.Path]::GetFileName($cppPkgPath)) -SelectedPatches $SelectedPatches)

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
