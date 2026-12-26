/*
Copyright (c) Microsoft Corporation.  All rights reserved.

Module Name:

    wini3c.h

Abstract:

    Public interface to wini3c.dll

Environment:

    User Mode Only
*/

#pragma once

#ifdef __cplusplus
extern "C" {
#endif

#if (NTDDI_VERSION >= NTDDI_WIN11_GE)

#define WINI3C_BINARY_NAME L"wini3c.dll"

/*
Description:
    Modes (i.e. speeds) supported by WinI3C-Targets.
    Note: Not every Mode will be supported by every WinI3C-Target (on every HostController-Instance).
*/
typedef enum WINI3C_TARGET_MODE
{
    WinI3CTargetModeSdr, // Standard-Data-Rate
    WinI3CTargetModeHdr, // High-Data-Rate
} WINI3C_TARGET_MODE;

/*
Description:
    WinI3C-Target status (i.e. GETSTATUS CCC), retrieved from either:
        WinI3CGetStatus()
        WinI3CGetStatusFromOperation()
*/
typedef struct WINI3C_TARGET_STATUS
{
    // Vendor-specific meaning.
    UINT8 VendorStatus;

    // Vendor-specific meaning.
    UINT8 VendorActivityMode;

    // Whether the WinI3C-Target has detected a protocol error.
    // Note: The WinI3C-Target is expected to reset this value after successfully responding to a GETSTATUS.
    BOOL IsProtocolError;

    // The Interrupt-Number of any pending interrupt.
    // 0 indicates no interrupts are pending.
    UINT8 PendingInterrupt;
} WINI3C_TARGET_STATUS;

/*
Description:
    An opaque handle to a connected WinI3C-Target.

    SHALL be destroyed by client with WinI3CRelease().

Remarks:
    Handle is only valid until the underlying WinI3C-Target is removed; it SHALL then be destroyed by the client with WinI3CRelease().
    If a WinI3C-Target is removed and then re-added, a new handle shall be created (i.e. the existing handle CANNOT be re-used).

    SHALL be created by WinI3CInitializeTarget().

    SHALL be destroyed by client with WinI3CRelease().
*/
DECLARE_HANDLE(WinI3CTarget);

/*
Description:
    An opaque handle representing the (internal) library resource associated with an asynchronous/overlapped operation.

    SHALL be destroyed by client with WinI3CRelease().
*/
DECLARE_HANDLE(WinI3CAsyncOperation);

/*
Description:
    Informs the library that resources associated with a WinI3C handle may be released.

Parameters:
    winI3CHandle:
        The WinI3C handle to be released.

        If NULL, is a no-op.

Return Value:
    None.

Remarks:
    Blocks until the release has completed.

    Referencing the WinI3C handle after invocation is undefined.

    CloseHandle() may NOT be called on a WinI3C handle.

    Thread-safe.
*/
void WINAPI WinI3CRelease(
    _In_opt_ void* winI3CHandle);

/*
Description:
    Callback function prototype used in conjunction with WinI3CRegisterForTargetAdded().

    Blocking this callback from returning, may block future/other callback invocations.

Parameters:
    addedCallbackContext:
        Optional context supplied to WinI3CRegisterForTargetAdded().

        SHALL be NULL when no context previously supplied.

        May be destroyed by client at any time.

    addedTargetDeviceInterfaceClass:
        The vendor-defined DeviceInterfaceClass of this WinI3C-Target.

        Will be destroyed when callback returns.
        Client shall NOT reference this GUID after the callback returns, instead, client shall make its own copy (if needed).

    addedTargetDeviceInterfacePath:
        DeviceInterfacePath of the enumerated WinI3C-Target, matching the vendor-defined DeviceInterfaceClass.

        Will be destroyed when callback returns.
        Client shall NOT reference this string after the callback returns, instead, client shall make its own copy (if needed).

Return Value:
    None.

Remarks:
    addedTargetDeviceInterfaceClass is automatically destroyed when the callback returns.
    Client shall NOT reference after the callback has returned.

    addedTargetDeviceInterfacePath is automatically destroyed when the callback returns.
    Client shall NOT reference after the callback has returned.

    Order of described WinI3C-Targets is NOT defined and may change.
    Client shall NOT depend on returned order!

    There is NO guarantee on which thread the callback is invoked.

    The callback may be invoked before WinI3CRegisterForTargetAdded() has returned.

    Client shall NOT invoke WinI3CUnregisterForTargetAdded() while within this callback; doing so may induce a deadlock.
    If the client determines from the callback whether enumeration shall be halted, consider scheduling a workitem (e.g. CreateThreadpoolWork())
    to invoke WinI3CUnregisterForTargetAdded() asynchronously.

    Client shall NOT throw exceptions from this callback.
    All exceptions are caught and ignored by library.
*/
typedef void (CALLBACK* WINI3CTARGETADDEDCALLBACK)(
    _In_opt_ void* addedCallbackContext,
    _In_ const GUID* addedTargetDeviceInterfaceClass,
    _In_z_ PCWSTR addedTargetDeviceInterfacePath);

/*
Description:
    Registers a callback to be invoked when a WinI3C-Target is added.

    Routine blocks until all existing (and matching) WinI3C-Targets are enumerated by addedCallback.

Parameters:
    targetDeviceInterfaceClass:
        The vendor-defined DeviceInterfaceClass to filter WinI3C-Targets by.

        Any vendor-defined DeviceInterfaceClass specified by a Vendor WinI3C Extension INF is valid.

        Validation that this DeviceInterfaceClass has been registered with wini3ctarget.sys is NOT performed.

        May be destroyed by client after routine returns.

    addedCallbackContext:
        Optional context passed back to client on WINI3CTARGETADDEDCALLBACK invocation.

        NULL shall be used to indicate no context is supplied.

        May be destroyed by client at any time.

    addedCallback:
        Callback to be invoked when a WinI3C-Target is added.

        There is NO guarantee on which thread the callback is invoked.

        The callback may be invoked before WinI3CRegisterForTargetAdded() has returned.

        Callback shall NOT invoke WinI3CUnregisterForTargetAdded(), doing so may induce a deadlock.

Return Value:
    S_OK:
        Successfully registered for WinI3C-Target addition.
        All existing (and matching) WinI3C-Targets have been enumerated by callback.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_ALREADY_REGISTERED):
        Cannot register a vendor-defined DeviceInterfaceClass for callback more than once.

Remarks:
    Provided as an (alternative) to the standard PNP APIs for DeviceInterfacePath enumeration (e.g. CM_Get_Device_Interface_List()).

    A specific vendor-defined DeviceInterfaceClass may only be registered once for callback enumeration.

    The specified vendor-defined DeviceInterfaceClass SHALL have been previously registered with wini3ctarget.sys using a Vendor WinI3C Extension INF.
    [https://learn.microsoft.com/en-us/windows-hardware/drivers/install/using-an-extension-inf-file].

    If a specific WinI3C-Target is removed and re-added, it will be enumerated by callback, regardless of whether it was previously enumerated, or an old handle is present.

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CRegisterForTargetAdded(
    _In_ const GUID* targetDeviceInterfaceClass,
    _In_opt_ void* addedCallbackContext,
    _In_ WINI3CTARGETADDEDCALLBACK addedCallback);

/*
Description:
    Unregisters the enumeration-callback associated with a vendor-defined DeviceInterfaceClass.

    Previously supplied callback (to WinI3CRegisterForTargetAdded()) will no longer be invoked after this routine returns.

Parameters:
    targetDeviceInterfaceClass:
        The vendor-defined DeviceInterfaceClass previously registered with WinI3CRegisterForTargetAdded().

        May be destroyed by client after routine returns.

Return Value:
    S_OK:
        Successfully unregistered for WinI3C-Target addition notification.
    E_INVALIDARG:
        One or more parameters are invalid.

Remarks:
    Provided as an (alternative) to the standard PNP APIs for DeviceInterfacePath enumeration (e.g. CM_Get_Device_Interface_List()).

    SHALL have been previously registered with WinI3CRegisterForTargetAdded() to succeed unregistering.

    If currently executing the associated callback, this routine is blocked until the callback returns.
    Client shall NOT invoke while within the callback; doing so may induce a deadlock.

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CUnregisterForTargetAdded(
    _In_ const GUID* targetDeviceInterfaceClass);

/*
Description:
    Callback function prototype used in conjunction with WinI3CInitializeTarget().

    Blocking this callback from returning, may block future/other callback invocations.

Parameters:
    initializedCallbackContext:
        Optional context supplied to WinI3CInitializeTarget().

        SHALL be NULL when no context previously supplied.

        May be destroyed by client at any time.

    initializedTarget:
        The initialized WinI3CTarget.

        This WinI3CTarget handle is now valid for operations.

        SHALL be destroyed by client with WinI3CRelease().

        WinI3CRelease() may be invoked upon initializedTarget from within this callback.
        WinI3CRelease() (when invoked from another thread) may be blocked until WinI3CInitializeTarget() returns.

Return Value:
    None.

Remarks:
    Callback is always invoked on the same thread that invoked WinI3CInitializeTarget().

    This callback is invoked before WinI3CInitializeTarget() returns S_OK.

    Client shall NOT throw exceptions from this callback.
    All exceptions are caught and ignored by library.
*/
typedef void (CALLBACK* WINI3CTARGETINITIALIZEDCALLBACK)(
    _In_opt_ void* initializedCallbackContext,
    _In_ WinI3CTarget initializedTarget);

/*
Description:
    Callback function prototype used in conjunction with WinI3CInitializeTarget().

    Blocking this callback from returning, may block future/other callback invocations.

Parameters:
    removedCallbackContext:
        Optional context supplied to WinI3CInitializeTarget().

        SHALL be NULL when no context previously supplied.

        May be destroyed by client at any time.

    removedTarget:
        The removed WinI3CTarget.

        This WinI3CTarget handle is now invalid for operations and shall be destroyed by client with WinI3CRelease().
        WinI3CRelease() may be invoked upon removedTarget from within this callback.

Return Value:
    None.

Remarks:
    Order of removed WinI3CTargets is NOT defined and may change.
    Client shall NOT depend on returned order!

    There is NO guarantee on which thread this callback is invoked.

    This callback may be invoked before WinI3CInitializeTarget() has returned.

    Client shall NOT throw exceptions from this callback.
    All exceptions are caught and ignored by library.

    All IO for the specified WinI3CTarget is cancelled before callback invoked.

    WinI3CRelease() is NOT blocked by this callback.
    If calling WinI3CRelease() from another thread, the WinI3CTarget may become invalid during the duration of this callback.
*/
typedef void (CALLBACK* WINI3CTARGETREMOVEDCALLBACK)(
    _In_opt_ void* removedCallbackContext,
    _In_ WinI3CTarget removedTarget);

/*
Description:
    Readies a particular WinI3C-Target to be used by the WinI3C library.

Parameters:
    targetDeviceInterfacePath:
        A DeviceInterfacePath describing a WinI3C-Target, created by a wini3ctarget.sys FDO.

        The vendor-defined DeviceInterfaceClass of targetDeviceInterfacePath, shall be one previously specified by a Vendor WinI3C Extension INF.

        DeviceInterfacePath may have been previously enumerated by WinI3CRegisterForTargetAdded() callback, but NOT required.
        Client may use any alternative (standard) mechanism to enumerate WinI3C-Target DeviceInterfacePaths (e.g. CM_Get_Device_Interface_List()).

    initializedCallbackContext:
        Optional context passed back to client on WINI3CTARGETINITIALIZEDCALLBACK invocation.

        NULL shall be used to indicate no context is supplied.

        May be destroyed by client at any time.

    initializedCallback:
        Callback to be invoked when the specified WinI3CTarget has successfully initialized.

        Always invoked on the same thread that invoked WinI3CInitializeTarget().

        Will be invoked before WinI3CInitializeTarget() has returned (if initialization successful).

        Will NOT be invoked if WinI3CInitializeTarget() fails.

        WinI3CRelease() may be invoked upon the passed WinI3CTarget from within this callback.

    removedCallbackContext:
        Optional context passed back to client on WINI3CTARGETREMOVEDCALLBACK invocation.

        NULL shall be used to indicate no context is supplied.

        May be destroyed by client at any time.

    removedCallback:
        Callback to be invoked when the specified WinI3CTarget is removed (e.g. Target has disconnected, HostController experienced a fatal error).
        Invoking WinI3CRelease() will NOT invoke this callback.

        All outstanding IO to the specified WinI3CTarget is cancelled before callback invoked.

        There is NO guarantee on which thread the callback is invoked.

        May be invoked before WinI3CInitializeTarget() has returned.

        Will NOT be invoked if WinI3CInitializeTarget() fails.

        WinI3CRelease() may be invoked upon the passed WinI3CTarget from within this callback.

Return Value:
    S_OK:
        Successfully initialized a WinI3CTarget.
        Shall be destroyed by client with WinI3CRelease() when no longer needed.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_ALREADY_INITIALIZED):
        Handle to a WinI3C-Target (with this DeviceInterfacePath) already exists.
    HRESULT_FROM_WIN32(ERROR_DEVICE_IN_USE):
        Library couldn't open handle to WinI3C-Target, another process has exclusive access to it.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NOT_CONNECTED):
        WinI3C-Target described by DeviceInterfacePath not connected.

Remarks:
    After initialization, the library is responsible for managing the file-handle to the underlying DeviceInterface.
    For more granular (and advanced) control of the file-handle and IO, do NOT use WinI3CInitializeTarget(), instead see WinI3C*WithFileHandle()
    where the client maintains control of the file-handle.

    Only a single WinI3CTarget handle may exist (at any time) for a specific WinI3C-Target.
    Client can repeatedly initialize (with WinI3CInitializeTarget()) and destroy (with WinI3CRelease()) a WinI3C-Target.

    Initialized WinI3CTarget SHALL be destroyed by client with WinI3CRelease().

    Once a WinI3C-Target has been removed (notified by removedCallback), the WinI3CTarget handle becomes invalid for operations and shall be destroyed with WinI3CRelease().
    WinI3CRelease() may be invoked from within removedCallback.

    A WinI3C-Target may have been removed between enumerating and initializing, so WinI3CInitializeTarget() is NOT guaranteed to succeed for any particular DeviceInterfacePath.

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CInitializeTarget(
    _In_z_ PCWSTR targetDeviceInterfacePath,
    _In_opt_ void* initializedCallbackContext,
    _In_ WINI3CTARGETINITIALIZEDCALLBACK initializedCallback,
    _In_opt_ void* removedCallbackContext,
    _In_ WINI3CTARGETREMOVEDCALLBACK removedCallback);

/*
Description:
    Performs a blocking-reset of the supplied WinI3C-Target (clearing its volatile state).

    Useful for initialization/recovery when the client detects the WinI3C-Target to be in an unknown/bad state.

    It is expected every WinI3C-Target supports at least one reset mechanism:
        - I3C Target-Reset-Pattern (requires I3C HostController support)
        - ACPI-reset (requires OEM configuration)
        - VendorCCC-reset.

    Available reset-mechanisms are evaluated (those supported by the HostController-Device, WinI3C-Target and based on provided parameters) with preference always given to I3C Target-Reset-Pattern.
    It is not communicated to the client which reset-mechanism was utilized for a Reset.

    Client shall have disabled IBIs before invoking; IBIs may then be re-enabled by client after return.

Parameters:
    target:
        WinI3CTarget being reset.

        Shall have been previously created by WinI3CInitializeTarget().

    vendorCommandCode:
        Optional application/device-specific CCC to trigger VendorCCC-reset.

        NULL shall be used to indicate no CCC is supplied.

        Only VendorCCCs (0xE0 - 0xFE (inclusive)) are permitted.

        When not NULL, VendorCCC-reset mechanism may be utilized (with preference always given to I3C Target-Reset-Pattern, if supported).
        When NULL, ACPI-reset (e.g. via ACPI reset method) may be utilized (with preference always given to I3C Target-Reset-Pattern, if supported).

    definingByte:
        Optional defining byte for the VendorCCC-reset (i.e. secondary code).

        NULL shall be used to indicate no defining byte is supplied.

        Shall be NULL when vendorCommandCode == NULL.

Return Value:
    S_OK:
        Successfully reset the WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid, or Reset is not supported by this WinI3C-Target.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_STATE):
        Cannot Reset WinI3C-Target at this time (e.g. IBIs are still enabled).
    HRESULT_FROM_WIN32(ERROR_DEVICE_NOT_CONNECTED):
        WinI3C-Target is not connected to the system, couldn't deliver.
        Subsequent Reset attempts are NOT expected to succeed.
        Client shall NOT attempt another Reset (or IO), and shall immediately destroy WinI3CTarget handle with WinI3CRelease().
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent Reset attempts are NOT expected to succeed.
        Client shall NOT attempt further Resets (or IO), and shall immediately destroy WinI3CTarget handle with WinI3CRelease().

Remarks:
    Resetting a WinI3C-Target shall clear its volatile state and trigger a bus-level re-enumeration (Note: No PNP re-enumeration takes place, the old devnode is maintained).
    A successful Reset is not visible to the client; the library shall not invoke the WinI3CInitializeTarget() removed callback nor the WinI3CRegisterForTargetAdded() callback.
    On success, the existing WinI3CTarget may continue to be used for IO.
    The client may need to perform vendor-specific WinI3C-Target initialization after a successful Reset.

    The VendorCCC-reset mechanism (using I3C Direct Set CCC command) sends a Vendor-defined CCC to the WinI3C-Target to initiate its own internal reset and
    trigger a bus-level re-enumeration (Note: No PNP re-enumeration takes place, the old devnode is maintained).
    If the WinI3C-Target does NOT support the sent VendorCCC, the device may be left in a bad-state.
    The client shall understand its WinI3C-Target sufficiently to know whether VendorCCC-reset is supported/required.

    Client shall have no outstanding IO before invoking.
    In-progress IO may be cancelled during reset.

    Only Vendor Common Command Codes (CCCs) (0xE0 - 0xFE (inclusive)) are supported.
    I3C Standard CCCs (i.e. are NOT VendorCCCs) are NOT supported.

    It is required (by I3C) that CCCs be sent at SDR, so client cannot specify preferred mode.

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CResetTarget(
    _In_ WinI3CTarget target,
    _In_reads_opt_(1) const UINT8* vendorCommandCode,
    _In_reads_opt_(1) const UINT8* definingByte);

/*
Description:
    Initiates an overlapped reset of the supplied WinI3C-Target (clearing its volatile state).

    Useful for initialization/recovery when the client detects the WinI3C-Target to be in an unknown/bad state.

    It is expected every WinI3C-Target supports at least one reset mechanism:
        - I3C Target-Reset-Pattern (requires I3C HostController support)
        - ACPI-reset (requires OEM configuration)
        - VendorCCC-reset.

    Available reset-mechanisms are evaluated (those supported by the HostController-Device, WinI3C-Target and based on provided parameters) with preference always given to I3C Target-Reset-Pattern.
    It is not communicated to the client which reset-mechanism was utilized for a Reset.

    Client shall have disabled IBIs before invoking; IBIs may then be re-enabled by client after return.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target being reset.

        FILE_FLAG_OVERLAPPED shall have been specified in the dwFlagsAndAttributes parameter of the CreateFile().

    vendorCommandCode:
        Optional application/device-specific CCC to trigger VendorCCC-reset.

        NULL shall be used to indicate no CCC is supplied.

        Only VendorCCCs (0xE0 - 0xFE (inclusive)) are permitted.

        When not NULL, VendorCCC-reset mechanism may be utilized (with preference always given to I3C Target-Reset-Pattern, if supported).
        When NULL, ACPI-reset (e.g. via ACPI reset method) may be utilized (with preference always given to I3C Target-Reset-Pattern, if supported).

    definingByte:
        Optional defining byte for the VendorCCC-reset (i.e. secondary code).

        NULL shall be used to indicate no defining byte is supplied.

        Shall be NULL when vendorCommandCode == NULL.

    resetOverlapped:
        Client-allocated OVERLAPPED to supply to the underlying overlapped Reset call.

    resetOperation:
        Library-created context for this specific overlapped Reset.

        Only valid when return value is S_OK.

        SHALL be destroyed by client with WinI3CRelease() when return value is S_OK (BEFORE destroying the associated OVERLAPPED).
        SHALL NOT be destroyed by client until the underlying overlapped IO has completed.

Return Value:
    S_OK:
        Successfully initiated resetting the WinI3C-Target.
        The WinI3C-Target may not have (yet) reset.
    E_INVALIDARG:
        One or more parameters are invalid, or Reset is not supported by this WinI3C-Target.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NOT_CONNECTED):
        WinI3C-Target is not connected to the system, couldn't deliver.
        Subsequent Reset attempts are NOT expected to succeed.
        Client shall NOT attempt another Reset (or IO), and shall immediately destroy targetFileHandle handle with CloseHandle().
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent Reset attempts are NOT expected to succeed.
        Client shall NOT attempt further Resets (or IO), and shall immediately destroy targetFileHandle handle with CloseHandle().

Remarks:
    Resetting a WinI3C-Target shall clear its volatile state and trigger a bus-level re-enumeration (Note: No PNP re-enumeration takes place, the old devnode is maintained).
    A successful Reset is not visible to the client; the library shall not invoke the WinI3CRegisterForTargetAdded() callback.
    On success, the existing WinI3CTarget may continue to be used for IO.
    The client may need to perform vendor-specific WinI3C-Target initialization after a successful Reset.

    The VendorCCC-reset mechanism (using I3C Direct Set CCC command) sends a Vendor-defined CCC to the WinI3C-Target to initiate its own internal reset and
    trigger a bus-level re-enumeration (Note: No PNP re-enumeration takes place, the old devnode is maintained).
    If the WinI3C-Target does NOT support the sent VendorCCC, the device may be left in a bad-state.
    The client shall understand its WinI3C-Target sufficiently to know whether VendorCCC-reset is supported/required.

    Client shall have no outstanding IO before invoking.
    In-progress IO may be cancelled during reset.

    Only Vendor Common Command Codes (CCCs) (0xE0 - 0xFE (inclusive)) are supported.
    I3C Standard CCCs (i.e. are NOT VendorCCCs) are NOT supported.

    It is required (by I3C) that CCCs be sent at SDR, so client cannot specify preferred mode.

    When the overlapped reset has completed, destroy the library-created resetOperation with WinI3CRelease() (before destroying the associated OVERLAPPED).

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CResetTargetWithFileHandle(
    _In_ HANDLE targetFileHandle,
    _In_reads_opt_(1) const UINT8* vendorCommandCode,
    _In_reads_opt_(1) const UINT8* definingByte,
    _In_ OVERLAPPED* resetOverlapped,
    _Out_ WinI3CAsyncOperation* resetOperation);

/*
Description:
    Performs a blocking write of the supplied payload to a WinI3C-Target.

    Corresponds to an I3C Private Write.

Parameters:
    target:
        WinI3CTarget being written to.

        Shall have been previously created by WinI3CInitializeTarget().

    writePreferredMode:
        The preferred mode to write the payload to the WinI3C-Target.

        This is best effort, the actual mode may be different to requested if a WinI3C-Target does not support the specified mode.

    writeHdrCommandCode:
        If writePreferredMode is WinI3CTargetModeHdr, specifies the I3C command code to be used for the transfer,
        if HDR is supported and the transfer is sent as HDR.
        Valid values are 0x00 - 0x7F (inclusive).
        Will be ignored if the transfer is sent as SDR.

        Shall be NULL if writePreferredMode is not WinI3CTargetModeHdr.

    writePayloadSize:
        The number of bytes to write.

        Shall be <= bufferSize(writePayload).
        Shall be <= 65535 (the maximum I3C transfer size).
        Shall be even (a multiple of 2), if writePreferredMode is WinI3CTargetModeHdr.
        Shall not be 0.

    writePayload:
        Client-allocated buffer containing the payload to write.
        Shall not be null.

        May be destroyed by client after routine returns.

Return Value:
    S_OK:
        Successfully wrote the payload to the WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed.
        This can be because the WinI3C-Target is busy, or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatus() to validate the WinI3C-Target is available.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NOT_CONNECTED):
        WinI3C-Target is not connected to the system, couldn't deliver.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().

Remarks:
    Maximum write-size (expected by WinI3C-Target) set by WinI3CSetMaxWriteLength().

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CWrite(
    _In_ WinI3CTarget target,
    _In_ WINI3C_TARGET_MODE writePreferredMode,
    _In_reads_opt_(1) const UINT8* writeHdrCommandCode,
    _In_ UINT32 writePayloadSize,
    _In_reads_bytes_(writePayloadSize) const void* writePayload);

/*
Description:
    Initiates an overlapped write of the supplied payload to a WinI3C-Target.

    Corresponds to an I3C Private Write.

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target being written to.

        FILE_FLAG_OVERLAPPED shall have been specified in the dwFlagsAndAttributes parameter of the CreateFile().

    writePreferredMode:
        The preferred mode to write the payload to the WinI3C-Target.

        This is best effort, the actual mode may be different to requested if a WinI3C-Target does not support the specified mode.

    writeHdrCommandCode:
        If writePreferredMode is WinI3CTargetModeHdr, specifies the I3C command code to be used for the transfer,
        if HDR is supported and the transfer is sent as HDR.
        Valid values are 0x00 - 0x7F (inclusive).
        Will be ignored if the transfer is sent as SDR.

        Shall be NULL if writePreferredMode is not WinI3CTargetModeHdr.

    writePayloadSize:
        The number of bytes to write.

        Shall be <= bufferSize(writePayload).
        Shall be <= 65535 (the maximum I3C transfer size).
        Shall be even (a multiple of 2), if writePreferredMode is WinI3CTargetModeHdr.
        Shall not be 0.

    writePayload:
        Client-allocated buffer containing the payload to write.
        Shall not be null.

        Shall NOT be destroyed by client after routine returns.
        Client SHALL wait until IO has completed and associated WinI3CAsyncOperation destroyed with WinI3CRelease().

    writeOverlapped:
        Client-allocated OVERLAPPED to supply to the underlying overlapped IO call.

    writeOperation:
        Library-created context for this specific overlapped IO.

        Only valid when return value is S_OK.

        SHALL be destroyed by client with WinI3CRelease() when return value is S_OK (BEFORE destroying the associated OVERLAPPED).
        SHALL NOT be destroyed by client until the underlying overlapped IO has completed.

Return Value:
    S_OK:
        Successfully initiated the write of payload to the WinI3C-Target.
        The WinI3C-Target may not have (yet) received the payload.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy targetFileHandle handle with CloseHandle().

Completion Value:
    As returned by Overlapped IO result APIs (e.g. GetOverlappedResult() with HRESULT_FROM_WIN32(GetLastError()))

    S_OK:
        Successfully wrote the payload to the WinI3C-Target.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed.
        This can be because the WinI3C-Target is busy, or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatusWithFileHandle() to validate the WinI3C-Target is available.

Remarks:
    Maximum write-size (expected by WinI3C-Target) set by WinI3CSetMaxWriteLengthWithFileHandle().

    When the overlapped IO has completed, destroy the library-created writeOperation with WinI3CRelease() (before destroying the associated OVERLAPPED).

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CWriteWithFileHandle(
    _In_ HANDLE targetFileHandle,
    _In_ WINI3C_TARGET_MODE writePreferredMode,
    _In_reads_opt_(1) const UINT8* writeHdrCommandCode,
    _In_ UINT32 writePayloadSize,
    _In_reads_bytes_(writePayloadSize) const void* writePayload,
    _In_ OVERLAPPED* writeOverlapped,
    _Out_ WinI3CAsyncOperation* writeOperation);

/*
Description:
    Performs a blocking read from a WinI3C-Target.

    Corresponds to an I3C Private Read.

Parameters:
    target:
        WinI3CTarget being read from.

        Shall have been previously created by WinI3CInitializeTarget().

    readPreferredMode:
        The preferred mode to read the payload from the WinI3C-Target.

        This is best effort, the actual mode may be different to requested if a WinI3C-Target does not support the specified mode.

    readHdrCommandCode:
        If readPreferredMode is WinI3CTargetModeHdr, specifies the I3C command code to be used for the transfer,
        if HDR is supported and the transfer is sent as HDR.
        Valid values are from 0x80 to 0xFF (inclusive).
        Will be ignored if the transfer is sent as SDR.

        Shall be NULL if readPreferredMode is not WinI3CTargetModeHdr.

    requestedReadPayloadSize:
        The number of bytes to read.

        Shall be <= bufferSize(readPayload).
        Shall be <= 65535 (the maximum I3C transfer size).
        Shall be even (a multiple of 2), if readPreferredMode is WinI3CTargetModeHdr.
        Shall not be 0.

    readPayload:
        Client-allocated buffer to contain the read payload.
        Shall not be null.

        May be destroyed by client after routine returns.

        Only valid when return value is S_OK.

    actualReadPayloadSize:
        Size of actual read (in bytes) of payload returned from the WinI3C-Target.
        Shall not be null.

        May differ from requestedReadPayloadSize, as a WinI3C-Target may respond with less payload than requested (i.e. a Short-read).

        Only valid when return value is S_OK.

Return Value:
    S_OK:
        Successfully read the payload from the WinI3C-Target.

        Note: Does NOT indicate that requestedReadPayloadSize bytes have been read.  See actualReadPayloadSize.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed.
        This can be because the WinI3C-Target is busy, or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatus() to validate the WinI3C-Target is available.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NOT_CONNECTED):
        WinI3C-Target is not connected to the system, couldn't deliver.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().

Remarks:
    Maximum read-size (expected by WinI3C-Target) set by WinI3CSetMaxReadAndIbiLength().

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CRead(
    _In_ WinI3CTarget target,
    _In_ WINI3C_TARGET_MODE readPreferredMode,
    _In_reads_opt_(1) const UINT8* readHdrCommandCode,
    _In_ UINT32 requestedReadPayloadSize,
    _Out_writes_bytes_to_(requestedReadPayloadSize, *actualReadPayloadSize) void* readPayload,
    _Deref_out_range_(0, requestedReadPayloadSize) UINT32* actualReadPayloadSize);

/*
Description:
    Initiates an overlapped read from a WinI3C-Target.

    Corresponds to an I3C Private Read.

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target being read from.

        FILE_FLAG_OVERLAPPED shall have been specified in the dwFlagsAndAttributes parameter of the CreateFile().

    readPreferredMode:
        The preferred mode to read the payload from the WinI3C-Target.

        This is best effort, the actual mode may be different to requested if a WinI3C-Target does not support the specified mode.

    readHdrCommandCode:
        If readPreferredMode is WinI3CTargetModeHdr, specifies the I3C command code to be used for the transfer,
        if HDR is supported and the transfer is sent as HDR.
        Valid values are from 0x80 to 0xFF (inclusive).
        Will be ignored if the transfer is sent as SDR.

        Shall be NULL if readPreferredMode is not WinI3CTargetModeHdr.

    requestedReadPayloadSize:
        The number of bytes to read.

        Shall be <= 65535 (the maximum I3C transfer size).
        Shall be even (a multiple of 2), if readPreferredMode is WinI3CTargetModeHdr.
        Shall not be 0.

    readOverlapped:
        Client-allocated OVERLAPPED to supply to the underlying overlapped IO call.

    readOperation:
        Library-created context for this specific overlapped IO.

        Only valid when return value is S_OK.

        SHALL be destroyed by client with WinI3CRelease() when return value is S_OK (BEFORE destroying the associated OVERLAPPED).
        SHALL NOT be destroyed by client until the underlying overlapped IO has completed.

Return Value:
    S_OK:
        Successfully initiated the read from the WinI3C-Target.
        The WinI3C-Target may not have (yet) received the request.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy targetFileHandle handle with CloseHandle().

Completion Value:
    As returned by Overlapped IO result APIs (e.g. GetOverlappedResult() with HRESULT_FROM_WIN32(GetLastError()))

    S_OK:
        Successfully read the payload from the WinI3C-Target.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed.
        This can be because the WinI3C-Target is busy, or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatusWithFileHandle() to validate the WinI3C-Target is available.

Remarks:
    Maximum read-size (expected by WinI3C-Target) set by WinI3CSetMaxReadAndIbiLengthWithFileHandle().

    When the overlapped IO has completed, invoke WinI3CGetReadPayloadFromOperation() to inspect the read payload, supplying the library-created readOperation.

    After payload has been read, destroy the library-created readOperation with WinI3CRelease() (before destroying the associated OVERLAPPED).

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CReadWithFileHandle(
    _In_ HANDLE targetFileHandle,
    _In_ WINI3C_TARGET_MODE readPreferredMode,
    _In_reads_opt_(1) const UINT8* readHdrCommandCode,
    _In_ UINT32 requestedReadPayloadSize,
    _In_ OVERLAPPED* readOverlapped,
    _Out_ WinI3CAsyncOperation* readOperation);

/*
Description:
    Returns the payload associated with a read (if any).

    Underlying overlapped IO SHALL have completed before invoking this routine.

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target being read from.

    readOverlapped:
        Client-allocated OVERLAPPED previously supplied to WinI3CReadWithFileHandle() or WinI3CWriteReadWithFileHandle() or WinI3CReadVendorCccWithFileHandle() or WinI3CPendIbiReadWithFileHandle().

    readOperation:
        Library-created context for a previously created overlapped IO.

        SHALL have been previously created by WinI3CReadWithFileHandle() or WinI3CWriteReadWithFileHandle() or WinI3CReadVendorCccWithFileHandle() or WinI3CPendIbiReadWithFileHandle().

    readPayload:
        Library-allocated buffer to contain the read payload from the WinI3C-Target.

        Buffer is always the size of readPayloadSize.

        Will be destroyed by library when readOperation is destroyed (by WinI3CRelease()).

        Only valid when return value is S_OK.

    readPayloadSize:
        Size of actual read (in bytes) of payload returned from the WinI3C-Target.

        May differ from size of requested payload, as a WinI3C-Target may respond with less payload than requested (i.e. a Short-read).

        Only valid when return value is S_OK.

Return Value:
    S_OK:
        Overlapped IO has successfully completed and read payload may be inspected.

        Note: Does NOT indicate that readPayloadSize is the same as was requested, as a WinI3C-Target may respond with less payload than requested (i.e. a Short-read).
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed.
        This can be because the WinI3C-Target is busy, or has experienced a fatal hardware-error.
        Client may retry later (by invoking another read); consider first invoking WinI3CGetStatusWithFileHandle() to validate the WinI3C-Target is available.
    HRESULT_FROM_WIN32(ERROR_IO_PENDING):
        Overlapped IO has NOT completed.
    HRESULT_FROM_WIN32(ERROR_INSUFFICIENT_BUFFER):
        Overlapped IO returned more data than was expected.

Remarks:
    Retrieved readPayload is destroyed when readOperation is destroyed (by WinI3CRelease()).

    For WinI3CWriteReadWithFileHandle(), the read is dependent on the write (first) succeeding.
    If the write fails, the read will NOT be issued and readPayloadSize shall be 0.
    If the write succeeds and the read fails, readPayloadSize shall be 0.
    It is NOT possible to distinguish between 'write failing and read not performed', and 'write succeeding and read failing'.
    If this is important to know, issue separate WinI3CWriteWithFileHandle() + WinI3CReadWithFileHandle() calls.

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CGetReadPayloadFromOperation(
    _In_ HANDLE targetFileHandle,
    _In_ OVERLAPPED* readOverlapped,
    _In_ WinI3CAsyncOperation readOperation,
    _Outptr_result_bytebuffer_(*readPayloadSize) void** readPayload,
    _Out_ UINT32* readPayloadSize);

/*
Description:
    Performs a blocking write of the supplied payload to a WinI3C-Target, immediately followed by a blocking read.

    Corresponds to an I3C Private Write, followed by an I3C Private Read (with a repeated-start in between).

    Useful for the common pattern of reading a register, where the register name/ID is first written to the WinI3C-Target, then the subsequent read contains the register value.

    This is more efficient (on the bus) than invoking WinI3CWrite() followed by WinI3CRead() (as repeated-start may be used).

Parameters:
    target:
        WinI3CTarget being written to.

        Shall have been previously created by WinI3CInitializeTarget().

    writePreferredMode:
        The preferred mode to write the payload to the WinI3C-Target.

        This is best effort, the actual mode may be different to requested if a WinI3C-Target does not support the specified mode.

    writeHdrCommandCode:
        If writePreferredMode is WinI3CTargetModeHdr, specifies the I3C command code to be used for the transfer,
        if HDR is supported and the transfer is sent as HDR.
        Valid values are 0x00 - 0x7F (inclusive).
        Will be ignored if the transfer is sent as SDR.

        Shall be NULL if writePreferredMode is not WinI3CTargetModeHdr.

    writePayloadSize:
        The number of bytes to write.

        Shall be <= bufferSize(writePayload).
        Shall be <= 65535 (the maximum I3C transfer size).
        Shall be even (a multiple of 2), if writePreferredMode is WinI3CTargetModeHdr.
        Shall not be 0.

    writePayload:
        Client-allocated buffer containing the payload to write.
        Shall not be null.

        In the common read-register pattern, this identifies the particular register.

        May be destroyed by client after routine returns.

    readPreferredMode:
        The preferred mode to read the payload from the WinI3C-Target.

        This is best effort, the actual mode may be different to requested if a WinI3C-Target does not support the specified mode.

    readHdrCommandCode:
        If readPreferredMode is WinI3CTargetModeHdr, specifies the I3C command code to be used for the transfer,
        if HDR is supported and the transfer is sent as HDR.
        Valid values are from 0x80 to 0xFF (inclusive).
        Will be ignored if the transfer is sent as SDR.

        Shall be NULL if readPreferredMode is not WinI3CTargetModeHdr.

    requestedReadPayloadSize:
        The number of bytes to read.

        Shall be <= bufferSize(readPayload).
        Shall be <= 65535 (the maximum I3C transfer size).
        Shall be even (a multiple of 2), if readPreferredMode is WinI3CTargetModeHdr.
        Shall not be 0.

    readPayload:
        Client-allocated buffer to contain the read payload.

        May be destroyed by client after routine returns.

        Only valid when return value is S_OK.

    actualReadPayloadSize:
        Size of actual read (in bytes) of payload returned from the WinI3C-Target.
        Shall not be null.

        May differ from requestedReadPayloadSize, as a WinI3C-Target may respond with less payload than requested (i.e. a Short-read).

        Only valid when return value is S_OK.

Return Value:
    S_OK:
        Successfully completed both the write to and read from the WinI3C-Target.

        Note: Does NOT indicate that requestedReadPayloadSize bytes have been read.  See actualReadPayloadSize.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed the write or read.
        This can be because the WinI3C-Target is busy, or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatus() to validate the WinI3C-Target is available.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NOT_CONNECTED):
        WinI3C-Target is not connected to the system, couldn't deliver.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Not known whether it was the underlying write or read that failed.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().

Remarks:
    Maximum write-size (expected by WinI3C-Target) set by WinI3CSetMaxWriteLength().

    Maximum read-size (expected by WinI3C-Target) set by WinI3CSetMaxReadAndIbiLength().

    The read is dependent on the write (first) succeeding.
    If the write fails, the read will NOT be issued and actualReadPayloadSize shall be 0.
    If the write succeeds and the read fails, actualReadPayloadSize shall be 0.

    It is NOT possible to distinguish between 'write failing and read not performed', and 'write succeeding and read failing'.
    If this is important to know, issue separate WinI3CWrite() + WinI3CRead() calls.

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CWriteRead(
    _In_ WinI3CTarget target,
    _In_ WINI3C_TARGET_MODE writePreferredMode,
    _In_reads_opt_(1) const UINT8* writeHdrCommandCode,
    _In_ UINT32 writePayloadSize,
    _In_reads_bytes_(writePayloadSize) const void* writePayload,
    _In_ WINI3C_TARGET_MODE readPreferredMode,
    _In_reads_opt_(1) const UINT8* readHdrCommandCode,
    _In_ UINT32 requestedReadPayloadSize,
    _Out_writes_bytes_to_(requestedReadPayloadSize, *actualReadPayloadSize) void* readPayload,
    _Deref_out_range_(0, requestedReadPayloadSize) UINT32* actualReadPayloadSize);

/*
Description:
    Initiates an overlapped IO consisting of a write of the supplied payload to a WinI3C-Target, immediately followed by a read.

    Corresponds to an I3C Private Write, followed by an I3C Private Read (with a repeated-start in between).

    Useful for the common pattern of reading a register, where the register name/ID is first written to the WinI3C-Target, then the subsequent read contains the register value.

    This is more efficient (on the bus) than invoking WinI3CWriteWithFileHandle() followed by WinI3CReadWithFileHandle() (as repeated-start may be used).

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target being written to and read from.

        FILE_FLAG_OVERLAPPED shall have been specified in the dwFlagsAndAttributes parameter of the CreateFile().

    writePreferredMode:
        The preferred mode to write the payload to the WinI3C-Target.

        This is best effort, the actual mode may be different to requested if a WinI3C-Target does not support the specified mode.

    writeHdrCommandCode:
        If writePreferredMode is WinI3CTargetModeHdr, specifies the I3C command code to be used for the transfer,
        if HDR is supported and the transfer is sent as HDR.
        Valid values are 0x00 - 0x7F (inclusive).
        Will be ignored if the transfer is sent as SDR.

        Shall be NULL if writePreferredMode is not WinI3CTargetModeHdr.

    writePayloadSize:
        The number of bytes to write.

        Shall be <= bufferSize(writePayload).
        Shall be <= 65535 (the maximum I3C transfer size).
        Shall be even (a multiple of 2), if writePreferredMode is WinI3CTargetModeHdr.
        Shall not be 0.

    writePayload:
        Client-allocated buffer containing the payload to write.

        In the common read-register pattern, this identifies the particular register.

        May be destroyed by client after routine returns.

    readPreferredMode:
        The preferred mode to read the payload from the WinI3C-Target.

        This is best effort, the actual mode may be different to requested if a WinI3C-Target does not support the specified mode.

    readHdrCommandCode:
        If readPreferredMode is WinI3CTargetModeHdr, specifies the I3C command code to be used for the transfer,
        if HDR is supported and the transfer is sent as HDR.
        Valid values are from 0x80 to 0xFF (inclusive).
        Will be ignored if the transfer is sent as SDR.

        Shall be 0 if readPreferredMode is not WinI3CTargetModeHdr.

    requestedReadPayloadSize:
        The number of bytes to read.

        Shall be <= 65535 (the maximum I3C transfer size).
        Shall be even (a multiple of 2), if readPreferredMode is WinI3CTargetModeHdr.
        Shall not be 0.

    writeReadOverlapped:
        Client-allocated OVERLAPPED to supply to the underlying overlapped IO call.

    writeReadOperation:
        Library-created context for this specific overlapped IO.

        Only valid when return value is S_OK.

        SHALL be destroyed by client with WinI3CRelease() when return value is S_OK (BEFORE destroying the associated OVERLAPPED).
        SHALL NOT be destroyed by client until the underlying overlapped IO has completed.

Return Value:
    S_OK:
        Successfully initiated the overlapped IO to the WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy targetFileHandle handle with CloseHandle().

Completion Value:
    As returned by Overlapped IO result APIs (e.g. GetOverlappedResult() with HRESULT_FROM_WIN32(GetLastError()))

    S_OK:
        Successfully completed both the write to and read from the WinI3C-Target.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed the write or read.
        This can be because the WinI3C-Target is busy, or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatusWithFileHandle() to validate the WinI3C-Target is available.

Remarks:
    When the overlapped IO has completed, invoke WinI3CGetReadPayloadFromOperation() to inspect the read payload, supplying the library-created writeReadOperation.

    After payload has been read, destroy the library-created writeReadOperation with WinI3CRelease() (before destroying the associated OVERLAPPED).

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CWriteReadWithFileHandle(
    _In_ HANDLE targetFileHandle,
    _In_ WINI3C_TARGET_MODE writePreferredMode,
    _In_reads_opt_(1) const UINT8* writeHdrCommandCode,
    _In_ UINT32 writePayloadSize,
    _In_reads_bytes_(writePayloadSize) const void* writePayload,
    _In_ WINI3C_TARGET_MODE readPreferredMode,
    _In_reads_opt_(1) const UINT8* readHdrCommandCode,
    _In_ UINT32 requestedReadPayloadSize,
    _In_ OVERLAPPED* writeReadOverlapped,
    _Out_ WinI3CAsyncOperation* writeReadOperation);

/*
Description:
    Performs a blocking-write of the supplied Vendor Common Command Code (CCC) (+payload) to a WinI3C-Target.

    Corresponds to an I3C Direct Set CCC command.

Parameters:
    target:
        WinI3CTarget being written to.

        Shall have been previously created by WinI3CInitializeTarget().

    commandCode:
        Code being written.

        Only VendorCCCs (0xE0 - 0xFE (inclusive)) are permitted.

    definingByte:
        Optional defining byte for the VendorCCC (i.e. secondary code).

        NULL shall be used to indicate no defining byte is supplied.

    writeVendorCccPayloadSize:
        The number of bytes to write.

        Shall be <= bufferSize(writeVendorCccPayload).
        Shall be <= 65535 (the maximum I3C transfer size).
        Shall be 0 when writeVendorCccPayload == NULL.

    writeVendorCccPayload:
        Optional client-allocated buffer containing the payload to write.

        Buffer is always the size of writeVendorCccPayloadSize.
        Shall be NULL when writeVendorCccPayloadSize == 0.

        May be destroyed by client after routine returns.

Return Value:
    S_OK:
        Successfully wrote the payload to the WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed.
        This can be because the WinI3C-Target is busy, doesn't support the CCC or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatus() to validate the WinI3C-Target is available.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NOT_CONNECTED):
        WinI3C-Target is not connected to the system, couldn't deliver.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().

Remarks:
    Maximum write-size (expected by WinI3C-Target) set by WinI3CSetMaxWriteLength().

    Only Vendor Common Command Codes (CCCs) (0xE0 - 0xFE (inclusive)) are supported.
    IO for I3C Standard CCCs (i.e. are NOT VendorCCCs) is NOT supported.

    It is required (by I3C) that CCCs be sent at SDR, so client cannot specify preferred mode.

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CWriteVendorCcc(
    _In_ WinI3CTarget target,
    _In_ UINT8 commandCode,
    _In_reads_opt_(1) const UINT8* definingByte,
    _When_(writeVendorCccPayload == NULL, _In_range_(0, 0)) UINT32 writeVendorCccPayloadSize,
    _In_reads_bytes_opt_(writeVendorCccPayloadSize) const void* writeVendorCccPayload);

/*
Description:
    Initiates an overlapped write of the supplied Vendor Common Command Code (CCC) (+payload) to a WinI3C-Target.

    Corresponds to an I3C Direct Set CCC command.

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target being written to.

        FILE_FLAG_OVERLAPPED shall have been specified in the dwFlagsAndAttributes parameter of the CreateFile().

    commandCode:
        Code being written.

        Only VendorCCCs (0xE0 - 0xFE (inclusive)) are permitted.

    definingByte:
        Optional defining byte for the VendorCCC (i.e. secondary code).

        NULL shall be used to indicate no defining byte is supplied.

    writeVendorCccPayloadSize:
        The number of bytes to write.

        Shall be <= bufferSize(writeVendorCccPayload).
        Shall be <= 65535 (the maximum I3C transfer size).
        Shall be 0 when writeVendorCccPayload == NULL.

    writeVendorCccPayload:
        Optional client-allocated buffer containing the payload to write.

        Buffer is always the size of writeVendorCccPayloadSize.
        Shall be NULL when writeVendorCccPayloadSize == 0.

        Shall NOT be destroyed by client after routine returns.
        Client SHALL wait until IO has completed and associated WinI3CAsyncOperation destroyed with WinI3CRelease().

    writeVendorCccOverlapped:
        Client-allocated OVERLAPPED to supply to the underlying overlapped IO call.

    writeVendorCccOperation:
        Library-created context for this specific overlapped IO.

        Only valid when return value is S_OK.

        SHALL be destroyed by client with WinI3CRelease() when return value is S_OK (BEFORE destroying the associated OVERLAPPED).
        SHALL NOT be destroyed by client until the underlying overlapped IO has completed.

Return Value:
    S_OK:
        Successfully initiated the write of payload to the WinI3C-Target.
        The WinI3C-Target may not have (yet) received the payload.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy targetFileHandle handle with CloseHandle().

Completion Value:
    As returned by Overlapped IO result APIs (e.g. GetOverlappedResult() with HRESULT_FROM_WIN32(GetLastError()))

    S_OK:
        Successfully wrote the payload to the WinI3C-Target.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed.
        This can be because the WinI3C-Target is busy, doesn't support the CCC or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatusWithFileHandle() to validate the WinI3C-Target is available.

Remarks:
    Only Vendor Common Command Codes (CCCs) (0xE0 - 0xFE (inclusive)) are supported.
    IO for I3C Standard CCCs (i.e. are NOT VendorCCCs) is NOT supported.

    It is required (by I3C) that CCCs be sent at SDR, so client cannot specify preferred mode.

    When the overlapped IO has completed, destroy the library-created writeVendorCccOperation with WinI3CRelease() (before destroying the associated OVERLAPPED).

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CWriteVendorCccWithFileHandle(
    _In_ HANDLE targetFileHandle,
    _In_ UINT8 commandCode,
    _In_reads_opt_(1) const UINT8* definingByte,
    _When_(writeVendorCccPayload == NULL, _In_range_(0, 0)) UINT32 writeVendorCccPayloadSize,
    _In_reads_bytes_opt_(writeVendorCccPayloadSize) const void* writeVendorCccPayload,
    _In_ OVERLAPPED* writeVendorCccOverlapped,
    _Out_ WinI3CAsyncOperation* writeVendorCccOperation);

/*
Description:
    Performs a blocking-read of the supplied Vendor Common Command Code (CCC) (+payload) from a WinI3C-Target.

    Corresponds to an I3C Direct Get CCC command.

Parameters:
    target:
        WinI3CTarget being read from.

        Shall have been previously created by WinI3CInitializeTarget().

    commandCode:
        Code being read.

        Only VendorCCCs (0xE0 - 0xFE (inclusive)) are permitted.

    definingByte:
        Optional defining byte for the VendorCCC (i.e. secondary code).

        NULL shall be used to indicate no defining byte is supplied.

    requestedReadVendorCccPayloadSize:
        The number of bytes to read.

        Shall be <= bufferSize(readVendorCccPayload).
        Shall be <= 65535 (the maximum I3C transfer size).
        Shall not be 0.

    readVendorCccPayload:
        Client-allocated buffer to contain the read payload.
        Shall not be null.

        May be destroyed by client after routine returns.

        Only valid when return value is S_OK.

    actualReadVendorCccPayloadSize:
        Size of actual read (in bytes) of payload returned from the WinI3C-Target.
        Shall not be null.

        May differ from requestedReadVendorCccPayloadSize, as a WinI3C-Target may respond with less payload than requested.

        Only valid when return value is S_OK.

Return Value:
    S_OK:
        Successfully read the payload from the WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed.
        This can be because the WinI3C-Target is busy, doesn't support the CCC or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatus() to validate the WinI3C-Target is available.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NOT_CONNECTED):
        WinI3C-Target is not connected to the system, couldn't deliver.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().

Remarks:
    Maximum read-size (expected by WinI3C-Target) set by WinI3CSetMaxReadAndIbiLength().

    Only Vendor Common Command Codes (CCCs) (0xE0 - 0xFE (inclusive)) are supported.
    IO for I3C Standard CCCs (i.e. are NOT VendorCCCs) is NOT supported.

    It is required (by I3C) that CCCs be sent at SDR, so client cannot specify preferred mode.

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CReadVendorCcc(
    _In_ WinI3CTarget target,
    _In_ UINT8 commandCode,
    _In_reads_opt_(1) const UINT8* definingByte,
    _In_ UINT32 requestedReadVendorCccPayloadSize,
    _Out_writes_bytes_to_(requestedReadVendorCccPayloadSize, *actualReadVendorCccPayloadSize) void* readVendorCccPayload,
    _Deref_out_range_(0, requestedReadVendorCccPayloadSize) UINT32* actualReadVendorCccPayloadSize);

/*
Description:
    Initiates an overlapped read of the supplied Vendor Common Command Code (CCC) (+payload) from a WinI3C-Target.

    Corresponds to an I3C Direct Get CCC command.

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target being read from.

        FILE_FLAG_OVERLAPPED shall have been specified in the dwFlagsAndAttributes parameter of the CreateFile().

    commandCode:
        Code being read.

        Only VendorCCCs (0xE0 - 0xFE (inclusive)) are permitted.

    definingByte:
        Optional defining byte for the VendorCCC (i.e. secondary code).

        NULL shall be used to indicate no defining byte is supplied.

    requestedReadVendorCccPayloadSize:
        The number of bytes to read.

        Shall be <= 65535 (the maximum I3C transfer size).
        Shall not be 0.

    readVendorCccOverlapped:
        Client-allocated OVERLAPPED to supply to the underlying overlapped IO call.

    readVendorCccOperation:
        Library-created context for this specific overlapped IO.

        Only valid when return value is S_OK.

        SHALL be destroyed by client with WinI3CRelease() when return value is S_OK (BEFORE destroying the associated OVERLAPPED).
        SHALL NOT be destroyed by client until the underlying overlapped IO has completed.

Return Value:
    S_OK:
        Successfully initiated the read from the WinI3C-Target.
        The WinI3C-Target may not have (yet) received the request.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy targetFileHandle handle with CloseHandle().

Completion Value:
    As returned by Overlapped IO result APIs (e.g. GetOverlappedResult() with HRESULT_FROM_WIN32(GetLastError()))

    S_OK:
        Successfully read the payload from the WinI3C-Target.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed.
        This can be because the WinI3C-Target is busy, doesn't support the CCC or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatusWithFileHandle() to validate the WinI3C-Target is available.

Remarks:
    When the overlapped IO has completed, invoke WinI3CGetReadPayloadFromOperation() to inspect the read payload, supplying the library-created readVendorCccOperation.

    After payload has been read, destroy the library-created readVendorCccOperation with WinI3CRelease() (before destroying the associated OVERLAPPED).

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CReadVendorCccWithFileHandle(
    _In_ HANDLE targetFileHandle,
    _In_ UINT8 commandCode,
    _In_reads_opt_(1) const UINT8* definingByte,
    _In_ UINT32 requestedReadVendorCccPayloadSize,
    _In_ OVERLAPPED* readVendorCccOverlapped,
    _Out_ WinI3CAsyncOperation* readVendorCccOperation);

/*
Description:
    Callback function prototype used in conjunction with WinI3CEnableIbis()/WinI3CEnableIbisWithAutoCommandRead().

    Blocking this callback from returning, may block future/other callback invocations.

Parameters:
    ibiReceivedCallbackContext:
        Optional context supplied to WinI3CEnableIbis()/WinI3CEnableIbisWithAutoCommandRead().

        SHALL be NULL when no context previously supplied.

        May be destroyed by client at any time.

    target:
        The WinI3CTarget the IBI was received from.

        SHALL have been previously registered for IBIs with WinI3CEnableIbis()/WinI3CEnableIbisWithAutoCommandRead().

    ibiPayloadSize:
        Size of IBI payload (in bytes) received from the WinI3C-Target.

        Shall be 0, when ibiPayload == NULL.

    ibiPayload:
        Library-allocated buffer, containing payload of the IBI from the WinI3C-Target.

        Buffer is always the size of ibiPayloadSize.
        Shall be NULL, when ibiPayloadSize == 0.

        Will be destroyed by library when callback returns.
        Client shall NOT reference this buffer after the callback returns, instead, client shall make its own copy (if needed).

Return Value:
    None.

Remarks:
    There is NO guarantee on which thread the callback is invoked.

    The callback may be invoked before WinI3CEnableIbis()/WinI3CEnableIbisWithAutoCommandRead() has returned.
*/
typedef void (CALLBACK* WINI3CIBIRECEIVEDCALLBACK)(
    _In_opt_ void* ibiReceivedCallbackContext,
    _In_ WinI3CTarget target,
    _When_(ibiPayload == NULL, _In_range_(0, 0)) UINT32 ibiPayloadSize,
    _In_reads_bytes_opt_(ibiPayloadSize) const void* ibiPayload);

/*
Description:
    Attempts to enable IBIs (In-Band-Interrupts) for a specific WinI3C-Target.

    WinI3C-Target SHALL support IBIs (In-Band-Interrupts) for enablement to succeed.

Parameters:
    target:
        WinI3CTarget to enable IBIs (In-Band-Interrupts) for.

        Shall have been previously created by WinI3CInitializeTarget().

    ibiReceivedCallbackContext:
        Optional context passed back to client on WINI3CIBIRECEIVEDCALLBACK invocation.

        NULL shall be used to indicate no context is supplied.

        May be destroyed by client at any time.

    ibiReceivedCallback:
        Callback to be invoked when IBI has been received.

        There is NO guarantee on which thread the callback is invoked.

        The callback may be invoked before this routine has returned.

Return Value:
    S_OK:
        Successfully enabled IBIs (In-Band-Interrupts) for the WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_CONFIG_VALUE):
        Maximum IBI (+secondary) length was not configured via WinI3CSetMaxReadAndIbiLength().
        See remarks.
    HRESULT_FROM_WIN32(ERROR_ALREADY_REGISTERED):
        Cannot register a WinI3CTarget for IBIs more than once.
    HRESULT_FROM_WIN32(ERROR_DEVICE_FEATURE_NOT_SUPPORTED):
        IBIs (In-Band-Interrupts) are NOT supported for this WinI3C-Target.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NOT_CONNECTED):
        WinI3C-Target is not connected to the system, couldn't enable IBIs.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().

Remarks:
    A specific WinI3CTarget may only be enabled once for IBIs (In-Band-Interrupts).
    Client shall invoke WinI3CDisableIbis(), before invoking WinI3CEnableIbis()/WinI3CEnableIbisWithAutoCommandRead() (again).

    If a WinI3CTarget is destroyed (with WinI3CRelease()), while still enabled, IBIs are immediately disabled.
    Client does NOT need to explicitly disable IBIs in this case.

    WinI3CSetMaxReadAndIbiLength() SHALL be previously called on the WinI3CTarget, to configure the library's buffer-size allocation for incoming IBIs (In-Band-Interrupts).

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CEnableIbis(
    _In_ WinI3CTarget target,
    _In_opt_ void* ibiReceivedCallbackContext,
    _In_ WINI3CIBIRECEIVEDCALLBACK ibiReceivedCallback);

/*
Description:
    Attempts to enable IBIs (In-Band-Interrupts) for a specific WinI3C-Target.

    WinI3C-Target SHALL support IBIs (In-Band-Interrupts) for enablement to succeed.

Parameters:
    target:
        WinI3CTarget to enable IBIs (In-Band-Interrupts) for.

        Shall have been previously created by WinI3CInitializeTarget().

    autoCommandReadMandatoryDataByteMask:
        Mask for the IBI Mandatory-Data-Byte (MDB) to trigger an Auto-Command-Read.
        Used in conjunction with autoCommandReadMandatoryDataByteCompareValue.

    autoCommandReadMandatoryDataByteCompareValue:
        Value of the IBI Mandatory-Data-Byte (MDB) to trigger an Auto-Command-Read.
        Used in conjunction with autoCommandReadMandatoryDataByteMask.

    autoCommandReadPreferredMode:
        The preferred mode to read the payload from the WinI3C-Target.

        This is best effort, the actual mode may be different to requested if a WinI3C-Target does not support the specified mode.

    autoCommandReadHdrCommandCode:
        If autoCommandReadPreferredMode is WinI3CTargetModeHdr, specifies the I3C command code to be used for the transfer,
        if HDR is supported and the transfer is sent as HDR.
        Valid values are from 0x80 to 0xFF (inclusive).
        Will be ignored if the transfer is sent as SDR.

        Shall be NULL if autoCommandReadPreferredMode is not WinI3CTargetModeHdr.

    ibiReceivedCallbackContext:
        Optional context passed back to client on WINI3CIBIRECEIVEDCALLBACK invocation.

        NULL shall be used to indicate no context is supplied.

        May be destroyed by client at any time.

    ibiReceivedCallback:
        Callback to be invoked when IBI has been received.

        There is NO guarantee on which thread the callback is invoked.

        The callback may be invoked before this routine has returned.

Return Value:
    S_OK:
        Successfully enabled IBIs (In-Band-Interrupts) for the WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_CONFIG_VALUE):
        Maximum IBI (+secondary) length was not configured via WinI3CSetMaxReadAndIbiLength().
        See remarks.
    HRESULT_FROM_WIN32(ERROR_ALREADY_REGISTERED):
        Cannot register a WinI3CTarget for IBIs more than once.
    HRESULT_FROM_WIN32(ERROR_DEVICE_FEATURE_NOT_SUPPORTED):
        IBIs (In-Band-Interrupts) are NOT supported for this WinI3C-Target.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NOT_CONNECTED):
        WinI3C-Target is not connected to the system, couldn't enable IBIs.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().

Remarks:
    If both autoCommandReadMandatoryDataByteMask AND autoCommandReadMandatoryDataByteCompareValue are 0, ANY Mandatory-Data-Byte (MDB) will match.

    A specific WinI3CTarget may only be enabled once for IBIs (In-Band-Interrupts).
    Client shall invoke WinI3CDisableIbis(), before invoking WinI3CEnableIbis()/WinI3CEnableIbisWithAutoCommandRead() (again).

    If a WinI3CTarget is destroyed (with WinI3CRelease()), while still enabled, IBIs are immediately disabled.
    Client does NOT need to explicitly disable IBIs in this case.

    WinI3CSetMaxReadAndIbiLength() SHALL be previously called on the WinI3CTarget, to configure the library's buffer-size allocation for incoming IBIs (In-Band-Interrupts).

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CEnableIbisWithAutoCommandRead(
    _In_ WinI3CTarget target,
    _In_ UINT8 autoCommandReadMandatoryDataByteMask,
    _In_ UINT8 autoCommandReadMandatoryDataByteCompareValue,
    _In_ WINI3C_TARGET_MODE autoCommandReadPreferredMode,
    _In_reads_opt_(1) const UINT8* autoCommandReadHdrCommandCode,
    _In_opt_ void* ibiReceivedCallbackContext,
    _In_ WINI3CIBIRECEIVEDCALLBACK ibiReceivedCallback);

/*
Description:
    Disables IBIs (In-Band-Interrupts) for a specific WinI3C-Target.

Parameters:
    target:
        WinI3CTarget to disable IBIs (In-Band-Interrupts) for.

        Shall have been previously created by WinI3CInitializeTarget().

Return Value:
    S_OK:
        Successfully disabled IBIs for WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NOT_CONNECTED):
        WinI3C-Target is not connected to the system, couldn't disable IBIs.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().

Remarks:
    Shall have been previously enabled with WinI3CEnableIbis()/WinI3CEnableIbisWithAutoCommandRead() to succeed disabling.

    If currently executing the (previously-registered) WINI3CIBIRECEIVEDCALLBACK callback, this invocation is blocked until the callback returns.

    Any IBIs (In-Band-Interrupts) sent by the WinI3C-Target but not yet dispatched to the client may be discarded.

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CDisableIbis(
    _In_ WinI3CTarget target);

/*
Description:
    Pends an overlapped read, to be later completed when an IBI (In-Band-Interrupt) has been sent by the WinI3C-Target.

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target to pend an IBI-read (In-Band-Interrupts) for.

        FILE_FLAG_OVERLAPPED shall have been specified in the dwFlagsAndAttributes parameter of the CreateFile().

    ibiPayloadSize:
        Maximum size of expected IBI (In-Band-Interrupt) payloads (if any).

        Specify 0 if this WinI3C-Target does not support payload.

    ibiPendOverlapped:
        Client-allocated OVERLAPPED to supply to the underlying overlapped IO call.

    ibiPendOperation:
        Library-created context for this specific overlapped IO.

        Only valid when return value is S_OK.

        SHALL be destroyed by client with WinI3CRelease() when return value is S_OK (BEFORE destroying the associated OVERLAPPED).
        SHALL NOT be destroyed by client until the underlying overlapped IO has completed.

Return Value:
    S_OK:
        Successfully pended an overlapped IBI (In-Band-Interrupt) read for the WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy targetFileHandle handle with CloseHandle().

Completion Value:
    As returned by Overlapped IO result APIs (e.g. GetOverlappedResult() with HRESULT_FROM_WIN32(GetLastError()))

    S_OK:
        Successfully read an IBI (In-Band-Interrupt) payload from the WinI3C-Target.
    HRESULT_FROM_WIN32(ERROR_NOT_SUPPORTED):
        IBIs (In-Band-Interrupts) are NOT supported for this WinI3C-Target.
    HRESULT_FROM_WIN32(ERROR_OPERATION_ABORTED):
        IBIs have been disabled with WinI3CDisableIbisWithFileHandle(), and pended-reads are being returned to client.

Remarks:
    At least 1 read shall be pended by the client before invoking WinI3CEnableIbisWithFileHandle()/WinI3CEnableIbisWithAutoCommandReadWithFileHandle().
    IBI Pended-Reads shall then be completed as IBIs (In-Band-Interrupts) begin to flow.

    When a read has completed, a new read shall be created and pended (again).
    In this way the 'Read-Pump' shall be kept full, until WinI3CDisableIbisWithFileHandle() is called.
    If the 'Read-Pump' is empty (i.e. an IBI is received when there are no pended reads) the IBI shall be silently dropped.
    It is recommended the client create (and pend) at least 2 IBI Pended-Reads.
    More may be needed per specific WinI3C-Target requirements.

    When the overlapped IO has completed, client shall invoke WinI3CGetReadPayloadFromOperation() to inspect the IBI payload, supplying the library-created ibiPendOperation.

    After payload has been read, client shall destroy the library-created ibiPendOperation with WinI3CRelease() (before destroying the associated OVERLAPPED).

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CPendIbiReadWithFileHandle(
    _In_ HANDLE targetFileHandle,
    _In_ UINT32 ibiPayloadSize,
    _In_ OVERLAPPED* ibiPendOverlapped,
    _Out_ WinI3CAsyncOperation* ibiPendOperation);

/*
Description:
    Attempts to enable IBIs (In-Band-Interrupts) for a specific WinI3C-Target.

    WinI3C-Target SHALL support IBIs (In-Band-Interrupts) for enablement to succeed.

    IBI Pended-Reads (at least 1) shall have been previously sent with WinI3CPendIbiReadWithFileHandle().

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target to enable IBIs (In-Band-Interrupts) for.

        FILE_FLAG_OVERLAPPED shall have been specified in the dwFlagsAndAttributes parameter of the CreateFile().

    ibiEnableOverlapped:
        Client-allocated OVERLAPPED to supply to the underlying overlapped IO call.

    ibiEnableOperation:
        Library-created context for this specific overlapped IO.

        Only valid when return value is S_OK.

        SHALL be destroyed by client with WinI3CRelease() when return value is S_OK (BEFORE destroying the associated OVERLAPPED).
        SHALL NOT be destroyed by client until the underlying overlapped IO has completed.

Return Value:
    S_OK:
        Successfully enabled IBIs (In-Band-Interrupts) for the WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy targetFileHandle handle with CloseHandle().

Completion Value:
    As returned by Overlapped IO result APIs (e.g. GetOverlappedResult() with HRESULT_FROM_WIN32(GetLastError()))

    S_OK:
        Successfully enabled IBIs (In-Band-Interrupts) for the WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid.
        WinI3CEnableIbisWithFileHandle() was invoked (again) before invoking WinI3CDisableIbisWithFileHandle().
    HRESULT_FROM_WIN32(ERROR_NOT_SUPPORTED):
        IBIs (In-Band-Interrupts) are NOT supported for this WinI3C-Target.
    HRESULT_FROM_WIN32(ERROR_NO_SYSTEM_RESOURCES):
        Insufficient IBI Pended-Reads were pended.
        Shall pend at least 1.

Remarks:
    IBIs (In-Band-Interrupts) are stopped/disabled by default.

    Client shall invoke WinI3CDisableIbisWithFileHandle(), before invoking WinI3CEnableIbisWithFileHandle() (again).

    When the overlapped IO has completed, destroy the library-created ibiEnableOperation with WinI3CRelease() (before destroying the associated OVERLAPPED).

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CEnableIbisWithFileHandle(
    _In_ HANDLE targetFileHandle,
    _In_ OVERLAPPED* ibiEnableOverlapped,
    _Out_ WinI3CAsyncOperation* ibiEnableOperation);

/*
Description:
    Attempts to enable IBIs (In-Band-Interrupts) for a specific WinI3C-Target.

    WinI3C-Target SHALL support IBIs (In-Band-Interrupts) for enablement to succeed.

    IBI Pended-Reads (at least 1) shall have been previously sent with WinI3CPendIbiReadWithFileHandle().

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target to enable IBIs (In-Band-Interrupts) for.

        FILE_FLAG_OVERLAPPED shall have been specified in the dwFlagsAndAttributes parameter of the CreateFile().

    autoCommandReadMandatoryDataByteMask:
        Mask for the IBI Mandatory-Data-Byte (MDB) to trigger an Auto-Command-Read.
        Used in conjunction with autoCommandReadMandatoryDataByteCompareValue.

    autoCommandReadMandatoryDataByteCompareValue:
        Value of the IBI Mandatory-Data-Byte (MDB) to trigger an Auto-Command-Read.
        Used in conjunction with autoCommandReadMandatoryDataByteMask.

    autoCommandReadPreferredMode:
        The preferred mode to read the payload from the WinI3C-Target.

        This is best effort, the actual mode may be different to requested if a WinI3C-Target does not support the specified mode.

    autoCommandReadHdrCommandCode:
        If autoCommandReadPreferredMode is WinI3CTargetModeHdr, specifies the I3C command code to be used for the transfer,
        if HDR is supported and the transfer is sent as HDR.
        Valid values are from 0x80 to 0xFF (inclusive).
        Will be ignored if the transfer is sent as SDR.

        Shall be NULL if autoCommandReadPreferredMode is not WinI3CTargetModeHdr.

    ibiEnableOverlapped:
        Client-allocated OVERLAPPED to supply to the underlying overlapped IO call.

    ibiEnableOperation:
        Library-created context for this specific overlapped IO.

        Only valid when return value is S_OK.

        SHALL be destroyed by client with WinI3CRelease() when return value is S_OK (BEFORE destroying the associated OVERLAPPED).
        SHALL NOT be destroyed by client until the underlying overlapped IO has completed.

Return Value:
    S_OK:
        Successfully enabled IBIs (In-Band-Interrupts) for the WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy targetFileHandle handle with CloseHandle().

Completion Value:
    As returned by Overlapped IO result APIs (e.g. GetOverlappedResult() with HRESULT_FROM_WIN32(GetLastError()))

    S_OK:
        Successfully enabled IBIs (In-Band-Interrupts) for the WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid.
        WinI3CEnableIbisWithAutoCommandReadWithFileHandle() was invoked (again) before invoking WinI3CDisableIbisWithFileHandle().
    HRESULT_FROM_WIN32(ERROR_NOT_SUPPORTED):
        IBIs (In-Band-Interrupts) are NOT supported for this WinI3C-Target.
    HRESULT_FROM_WIN32(ERROR_NO_SYSTEM_RESOURCES):
        Insufficient IBI Pended-Reads were pended.
        Shall pend at least 1.

Remarks:
    IBIs (In-Band-Interrupts) are stopped/disabled by default.

    Client shall invoke WinI3CDisableIbisWithFileHandle(), before invoking WinI3CEnableIbisWithAutoCommandReadWithFileHandle() (again).

    When the overlapped IO has completed, destroy the library-created ibiEnableOperation with WinI3CRelease() (before destroying the associated OVERLAPPED).

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CEnableIbisWithAutoCommandReadWithFileHandle(
    _In_ HANDLE targetFileHandle,
    _In_ UINT8 autoCommandReadMandatoryDataByteMask,
    _In_ UINT8 autoCommandReadMandatoryDataByteCompareValue,
    _In_ WINI3C_TARGET_MODE autoCommandReadPreferredMode,
    _In_reads_opt_(1) const UINT8* autoCommandReadHdrCommandCode,
    _In_ OVERLAPPED* ibiEnableOverlapped,
    _Out_ WinI3CAsyncOperation* ibiEnableOperation);

/*
Description:
    Attempts to disable IBIs (In-Band-Interrupts) for a specific WinI3C-Target.

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target to disable IBIs (In-Band-Interrupts) for.

        FILE_FLAG_OVERLAPPED shall have been specified in the dwFlagsAndAttributes parameter of the CreateFile().

    ibiDisableOverlapped:
        Client-allocated OVERLAPPED to supply to the underlying overlapped IO call.

    ibiDisableOperation:
        Library-created context for this specific overlapped IO.

        Only valid when return value is S_OK.

        SHALL be destroyed by client with WinI3CRelease() when return value is S_OK (BEFORE destroying the associated OVERLAPPED).
        SHALL NOT be destroyed by client until the underlying overlapped IO has completed.

Return Value:
    S_OK:
        Successfully disabled IBIs (In-Band-Interrupts) for the WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy targetFileHandle handle with CloseHandle().

Completion Value:
    As returned by Overlapped IO result APIs (e.g. GetOverlappedResult() with HRESULT_FROM_WIN32(GetLastError()))

    S_OK:
        Successfully disabled IBIs (In-Band-Interrupts) for the WinI3C-Target.
    E_INVALIDARG:
        One or more parameters are invalid.
        WinI3CDisableIbisWithFileHandle() was invoked (again) before invoking WinI3CEnableIbisWithFileHandle()/WinI3CEnableIbisWithAutoCommandReadWithFileHandle().
    HRESULT_FROM_WIN32(ERROR_NOT_SUPPORTED):
        IBIs (In-Band-Interrupts) are NOT supported for this WinI3C-Target.

Remarks:
    If IBI Pended-Reads are pended at the time of this call, each will be completed with HRESULT_FROM_WIN32(ERROR_OPERATION_ABORTED) before this invocation returns.

    When the overlapped IO has completed, destroy the library-created ibiDisableOperation with WinI3CRelease() (before destroying the associated OVERLAPPED).

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CDisableIbisWithFileHandle(
    _In_ HANDLE targetFileHandle,
    _In_ OVERLAPPED* ibiDisableOverlapped,
    _Out_ WinI3CAsyncOperation* ibiDisableOperation);

/*
Description:
    Indicates to a WinI3C-Target the expected maximum size of an I3C Private Read, IBI payload, and IBI AutoCommand Read.

    Corresponds to the I3C SETMRL/GETMRL Direct CCCs.

    While a WinI3C-Target is expected to respect this value, the underlying I3C spec does not provide an enforcement mechanism, so it is not guaranteed.

Parameters:
    target:
        WinI3CTarget to set the max-read-length (MRL).

        Shall have been previously created by WinI3CInitializeTarget().

    requestedMaxReadAndAutoCommandReadLength:
        The requested value of max read and IBI-AutoCommandRead payload size.

        Shall be >= 16 bytes.

    actualMaxReadAndAutoCommandReadLength:
        The actual value of max read and IBI-AutoCommandRead payload size, as indicated by the WinI3C-Target.

        This can be different from the size requested (as determined by the WinI3C-Target).

        0 is reserved (by I3C) to indicate a value of < 16 bytes.

        Only valid when return value is S_OK.

    requestedMaxIbiLength:
        The requested value of max IBI payload size.

        If IBIs unsupported by WinI3C-Target, this value is ignored.

        0 is reserved (by I3C) to indicate 'unlimited' payload.

    actualMaxIbiLength:
        The actual value of max IBI payload size, as indicated by the WinI3C-Target.

        This can be different from the size requested (as determined by the WinI3C-Target).

        If IBIs unsupported by WinI3C-Target, this is always set to 0, and shall be ignored.

        0 is reserved (by I3C) to indicate 'unlimited' payload.

        Only valid when return value is S_OK.

Return Value:
    S_OK:
        Successfully set the max read, IBI payload and IBI AutoCommand Read (MRL).

        Note: Does NOT indicate that requestedMaxReadAndAutoCommandReadLength/requestedMaxIbiLength have been set as requested.  See actualMaxReadAndAutoCommandReadLength/actualMaxIbiLength.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_ALREADY_RUNNING_LKG):
        IBIs (In-Band-Interrupts) are enabled for the WinI3C-Target, preventing the maximum read length (MRL) from changing.
        IBIs shall be disabled with WinI3CDisableIbis(), before trying again.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed either the SETMRL or the GETMRL CCC.
        This can be because the WinI3C-Target is busy, doesn't support the CCC or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatus() to validate the WinI3C-Target is available.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NOT_CONNECTED):
        WinI3C-Target is not connected to the system, couldn't deliver.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().

Remarks:
    Shall be invoked before invoking WinI3CEnableIbis()/WinI3CEnableIbisWithAutoCommandRead().

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CSetMaxReadAndIbiLength(
    _In_ WinI3CTarget target,
    _In_ UINT16 requestedMaxReadAndAutoCommandReadLength,
    _Out_ UINT16* actualMaxReadAndAutoCommandReadLength,
    _In_ UINT8 requestedMaxIbiLength,
    _Out_ UINT8* actualMaxIbiLength);

/*
Description:
    Indicates to a WinI3C-Target the expected maximum size of an I3C Private Read, IBI payload, and IBI AutoCommand Read.

    Corresponds to the I3C SETMRL/GETMRL Direct CCCs.

    While a WinI3C-Target is expected to respect this value, the underlying I3C spec does not provide an enforcement mechanism, so it is not guaranteed.

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target to set the max-read-length (MRL).

        FILE_FLAG_OVERLAPPED shall have been specified in the dwFlagsAndAttributes parameter of the CreateFile().

    requestedMaxReadAndAutoCommandReadLength:
        The requested value of max read and IBI-AutoCommandRead payload size.

        SHALL be >= 16 bytes.

    requestedMaxIbiLength:
        The requested value of max IBI (In-Band-Interrupt) payload size.

        If IBIs unsupported by WinI3C-Target, this value is ignored.

        0 is reserved (by I3C) to indicate 'unlimited' payload.

    setMrlOverlapped:
        Client-allocated OVERLAPPED to supply to the underlying overlapped IO call.

    setMrlOperation:
        Library-created context for this specific overlapped IO.

        Only valid when return value is S_OK.

        SHALL be destroyed by client with WinI3CRelease() when return value is S_OK (BEFORE destroying the associated OVERLAPPED).
        SHALL NOT be destroyed by client until the underlying overlapped IO has completed.

Return Value:
    S_OK:
        Successfully initiated sending the SETMRL/GETMRL CCCs.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy targetFileHandle handle with CloseHandle().

Completion Value:
    As returned by Overlapped IO result APIs (e.g. GetOverlappedResult() with HRESULT_FROM_WIN32(GetLastError()))

    S_OK:
        Successfully sent SETMRL and received GETMRL CCCs.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed either the SETMRL or the GETMRL CCC.
        This can be because the WinI3C-Target is busy, doesn't support the CCC or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatusWithFileHandle() to validate the WinI3C-Target is available.

Remarks:
    When the overlapped IO has completed, invoke WinI3CGetMaxReadAndIbiLengthFromOperation() to inspect the retrieved values, supplying the library-created setMrlOperation.

    Afterwards, destroy the library-created setMrlOperation with WinI3CRelease() (before destroying the associated OVERLAPPED).

    Note: Invoking while IBIs (In-Band-Interrupts) are enabled and IBI Pended-Reads outstanding, may cause IBIs to be dropped (if the pended read is too small).
    It is recommended to send new IBI Pended-Reads (with the appropriate/updated buffer size) before invoking this.

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CSetMaxReadAndIbiLengthWithFileHandle(
    _In_ HANDLE targetFileHandle,
    _In_ UINT16 requestedMaxReadAndAutoCommandReadLength,
    _In_ UINT8 requestedMaxIbiLength,
    _In_ OVERLAPPED* setMrlOverlapped,
    _Out_ WinI3CAsyncOperation* setMrlOperation);

/*
Description:
    Returns the max-read-length (MRL) as determined by the WinI3C-Target.

    Underlying overlapped IO SHALL have completed before invoking this routine.

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target.

    setMrlOverlapped:
        Client-allocated OVERLAPPED previously supplied to WinI3CSetMaxReadAndIbiLengthWithFileHandle().

    setMrlOperation:
        Library-created context for a previously created overlapped IO.

        SHALL have been previously created by WinI3CSetMaxReadAndIbiLengthWithFileHandle().

    actualMaxReadAndAutoCommandReadLength:
        The actual value of max read and IBI-AutoCommandRead payload size, as indicated by the WinI3C-Target.

        This can be different from the size requested (as determined by the WinI3C-Target).

        0 is reserved (by I3C) to indicate a value of < 16 bytes.

        Only valid when return value is S_OK.

    actualMaxIbiLength:
        The actual value of max IBI payload size, as indicated by the WinI3C-Target.

        This can be different from the size requested (as determined by the WinI3C-Target).

        0 is reserved (by I3C) to indicate 'unlimited' payload.

        Only valid when return value is S_OK.

Return Value:
    S_OK:
        Overlapped IO has successfully completed and values can be inspected.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_IO_PENDING):
        Overlapped IO has NOT completed.
    HRESULT_FROM_WIN32(ERROR_INSUFFICIENT_BUFFER):
        Overlapped IO returned more data than was expected.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed either the SETMRL or the GETMRL CCC.
        This can be because the WinI3C-Target is busy, doesn't support the CCC or has experienced a fatal hardware-error.
        Client may retry later (by invoking another read); consider first invoking WinI3CGetStatusWithFileHandle() to validate the WinI3C-Target is available.

Remarks:
    The library-created setMrlOperation SHALL be destroyed by WinI3CRelease().

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CGetMaxReadAndIbiLengthFromOperation(
    _In_ HANDLE targetFileHandle,
    _In_ OVERLAPPED* setMrlOverlapped,
    _In_ WinI3CAsyncOperation setMrlOperation,
    _Out_ UINT16* actualMaxReadAndAutoCommandReadLength,
    _Out_ UINT8* actualMaxIbiLength);

/*
Description:
    Indicates to a WinI3C-Target the expected maximum size of an I3C Private Write.

    Corresponds to the I3C SETMWL/GETMWL Direct CCCs.

    While a WinI3C-Target is expected to respect this value, the underlying I3C spec does not provide an enforcement mechanism, so it is not guaranteed.

Parameters:
    target:
        WinI3CTarget to set the max-write-length (MWL).

        Shall have been previously created by WinI3CInitializeTarget().

    requestedMaxWriteLength:
        The requested value of max write size.

        SHALL be >= 16 bytes.

    actualMaxWriteLength:
        The actual value of max write size, as indicated by the WinI3C-Target.

        This can be different from the size requested (as determined by the WinI3C-Target).

        0 is reserved (by I3C) to indicate a value of < 16 bytes.

        Only valid when return value is S_OK.

Return Value:
    S_OK:
        Successfully set max write length (MWL).
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed either the SETMWL or the GETMWL CCC.
        This can be because the WinI3C-Target is busy, doesn't support the CCC or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatus() to validate the WinI3C-Target is available.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NOT_CONNECTED):
        WinI3C-Target is not connected to the system, couldn't deliver.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().

Remarks:
    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CSetMaxWriteLength(
    _In_ WinI3CTarget target,
    _In_ UINT16 requestedMaxWriteLength,
    _Out_ UINT16* actualMaxWriteLength);

/*
Description:
    Indicates to a WinI3C-Target the expected maximum size of an I3C Private Write.

    Corresponds to the I3C SETMWL/GETMWL Direct CCCs.

    While a WinI3C-Target is expected to respect this value, the underlying I3C spec does not provide an enforcement mechanism, so it is not guaranteed.

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target to set the max-write-length (MWL).

        FILE_FLAG_OVERLAPPED shall have been specified in the dwFlagsAndAttributes parameter of the CreateFile().

    requestedMaxWriteLength:
        The requested value of max write size.

        SHALL be >= 16 bytes.

    setMwlOverlapped:
        Client-allocated OVERLAPPED to supply to the underlying overlapped IO call.

    setMwlOperation:
        Library-created context for this specific overlapped IO.

        Only valid when return value is S_OK.

        SHALL be destroyed by client with WinI3CRelease() when return value is S_OK (BEFORE destroying the associated OVERLAPPED).
        SHALL NOT be destroyed by client until the underlying overlapped IO has completed.

Return Value:
    S_OK:
        Successfully initiated sending the SETMWL/GETMWL CCCs.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy targetFileHandle handle with CloseHandle().

Completion Value:
    As returned by Overlapped IO result APIs (e.g. GetOverlappedResult() with HRESULT_FROM_WIN32(GetLastError()))

    S_OK:
        Successfully sent SETMWL and received GETMWL CCCs.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed either the SETMWL or the GETMWL CCC.
        This can be because the WinI3C-Target is busy, doesn't support the CCC or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatusWithFileHandle() to validate the WinI3C-Target is available.

Remarks:
    When the overlapped IO has completed, invoke WinI3CGetMaxWriteLengthFromOperation() to inspect the retrieved values, supplying the library-created setMwlOperation.

    Afterwards, destroy the library-created setMwlOperation with WinI3CRelease() (before destroying the associated OVERLAPPED).

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CSetMaxWriteLengthWithFileHandle(
    _In_ HANDLE targetFileHandle,
    _In_ UINT16 requestedMaxWriteLength,
    _In_ OVERLAPPED* setMwlOverlapped,
    _Out_ WinI3CAsyncOperation* setMwlOperation);

/*
Description:
    Returns the max-write-length (MWL) as determined by the WinI3C-Target.

    Underlying overlapped IO SHALL have completed before invoking this routine.

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target.

    setMwlOverlapped:
        Client-allocated OVERLAPPED previously supplied to WinI3CSetMaxWriteLengthWithFileHandle().

    setMwlOperation:
        Library-created context for a previously created overlapped IO.

        SHALL have been previously created by WinI3CSetMaxWriteLengthWithFileHandle().

    actualMaxWriteLength:
        The actual value of max write size, as indicated by the WinI3C-Target.

        This can be different from the size requested (as determined by the WinI3C-Target).

        0 is reserved (by I3C) to indicate a value of < 16 bytes.

        Only valid when return value is S_OK.

Return Value:
    S_OK:
        Overlapped IO has successfully completed and values can be inspected.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_IO_PENDING):
        Overlapped IO has NOT completed.
    HRESULT_FROM_WIN32(ERROR_INSUFFICIENT_BUFFER):
        Overlapped IO returned more data than was expected.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed either the SETMWL or the GETMWL CCC.
        This can be because the WinI3C-Target is busy, doesn't support the CCC or has experienced a fatal hardware-error.
        Client may retry later (by invoking another read); consider first invoking WinI3CGetStatusWithFileHandle() to validate the WinI3C-Target is available.

Remarks:
    The library-created setMwlOperation SHALL be destroyed by WinI3CRelease().

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CGetMaxWriteLengthFromOperation(
    _In_ HANDLE targetFileHandle,
    _In_ OVERLAPPED* setMwlOverlapped,
    _In_ WinI3CAsyncOperation setMwlOperation,
    _Out_ UINT16* actualMaxWriteLength);

/*
Description:
    Returns the current status of a WinI3CTarget.

    Corresponds to the I3C GETSTATUS Direct CCC.

Parameters:
    target:
        WinI3CTarget of GETSTATUS being retrieved.

        Shall have been previously created by WinI3CInitializeTarget().

    targetStatus:
        Last status of the WinI3C-Target.

        Only valid when return value is S_OK.

Return Value:
    S_OK:
        Successfully retrieved the GETSTATUS.
    E_INVALIDARG:
        One or more parameters are invalid.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed.
        This can be because the WinI3C-Target is busy, doesn't support the CCC or has experienced a fatal hardware-error.
        Client may retry later.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NOT_CONNECTED):
        WinI3C-Target is not connected to the system, couldn't deliver.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy WinI3CTarget handle with WinI3CRelease().

Remarks:
    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CGetStatus(
    _In_ WinI3CTarget target,
    _Out_ WINI3C_TARGET_STATUS* targetStatus);

/*
Description:
    Initiates retrieving the current status of a WinI3CTarget.

    Corresponds to the I3C GETSTATUS Direct CCC.

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target.

        FILE_FLAG_OVERLAPPED shall have been specified in the dwFlagsAndAttributes parameter of the CreateFile().

    getStatusOverlapped:
        Client-allocated OVERLAPPED to supply to the underlying overlapped IO call.

    getStatusOperation:
        Library-created context for this specific overlapped IO.

        Only valid when return value is S_OK.

        SHALL be destroyed by client with WinI3CRelease() when return value is S_OK (BEFORE destroying the associated OVERLAPPED).
        SHALL NOT be destroyed by client until the underlying overlapped IO has completed.

Return Value:
    S_OK:
        Successfully initiated the GETSTATUS CCC.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_DEVICE_HARDWARE_ERROR):
        Experienced a fatal hardware-error.
        Subsequent IO attempts are NOT expected to succeed.
        Client shall NOT attempt further IO, and shall immediately destroy targetFileHandle handle with CloseHandle().

Completion Value:
    As returned by Overlapped IO result APIs (e.g. GetOverlappedResult() with HRESULT_FROM_WIN32(GetLastError()))

    S_OK:
        Successfully sent GETSTATUS CCC.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed.
        This can be because the WinI3C-Target is busy, doesn't support the CCC or has experienced a fatal hardware-error.
        Client may retry later; consider first invoking WinI3CGetStatusWithFileHandle() to validate the WinI3C-Target is available.

Remarks:
    When the overlapped IO has completed, invoke WinI3CGetStatusFromOperation() to inspect the retrieved values, supplying the library-created getStatusOperation.

    Afterwards, destroy the library-created getStatusOperation with WinI3CRelease() (before destroying the associated OVERLAPPED).

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CGetStatusWithFileHandle(
    _In_ HANDLE targetFileHandle,
    _In_ OVERLAPPED* getStatusOverlapped,
    _Out_ WinI3CAsyncOperation* getStatusOperation);

/*
Description:
    Returns the GETSTATUS as determined by the WinI3C-Target.

    Underlying overlapped IO SHALL have completed before invoking this routine.

    Client shall use standard IO APIs (e.g. GetOverlappedResult(), CancelIo(), I/O Completion Ports)
    to manage the overlapped operation.

Parameters:
    targetFileHandle:
        File-handle associated with the WinI3C-Target.

    getStatusOverlapped:
        Client-allocated OVERLAPPED previously supplied to WinI3CGetStatusWithFileHandle().

    getStatusOperation:
        Library-created context for a previously created overlapped IO.

        SHALL have been previously created by WinI3CGetStatusWithFileHandle().

    targetStatus:
        Last status of the WinI3C-Target.

        Only valid when return value is S_OK.

Return Value:
    S_OK:
        Overlapped IO has successfully completed and values can be inspected.
    E_INVALIDARG:
        One or more parameters are invalid.
    E_OUTOFMEMORY:
        Available memory insufficient to execute this routine.
    HRESULT_FROM_WIN32(ERROR_INVALID_HANDLE):
        Supplied targetFileHandle is invalid.
        Always returned if handle was not opened with required FILE_FLAG_OVERLAPPED flag.
    HRESULT_FROM_WIN32(ERROR_IO_PENDING):
        Overlapped IO has NOT completed.
    HRESULT_FROM_WIN32(ERROR_INSUFFICIENT_BUFFER):
        Overlapped IO returned more data than was expected.
    HRESULT_FROM_WIN32(ERROR_DEVICE_NACKED):
        WinI3C-Target (passively) NACKed the GETSTATUS CCC.
        This can be because the WinI3C-Target is busy, doesn't support the CCC or has experienced a fatal hardware-error.
        Client may retry later (by invoking another read); consider first invoking WinI3CGetStatusWithFileHandle() to validate the WinI3C-Target is available.

Remarks:
    The library-created getStatusOperation SHALL be destroyed by WinI3CRelease().

    Thread-safe.
*/
_Must_inspect_result_
HRESULT WINAPI WinI3CGetStatusFromOperation(
    _In_ HANDLE targetFileHandle,
    _In_ OVERLAPPED* getStatusOverlapped,
    _In_ WinI3CAsyncOperation getStatusOperation,
    _Out_ WINI3C_TARGET_STATUS* targetStatus);

#endif // NTDDI_VERSION >= NTDDI_WIN11_GE

#ifdef __cplusplus
}
#endif