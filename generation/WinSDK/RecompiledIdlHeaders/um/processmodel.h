/****************************************************************************
*                                                                           *
* processmodel.h -- API Set contract for processmodel.dll                   *
*                                                                           *
* Copyright (c) Microsoft Corporation. All rights reserved.                 *
*                                                                           *
****************************************************************************/

#pragma once

#include <apiset.h>
#include <apisetcconv.h>

#ifdef _CONTRACT_GEN
#include <nt.h>
#include <ntrtl.h>
#include <nturtl.h>
#include <windows.h>
#endif

#include <minwindef.h>
#include <minwinbase.h>

#ifdef __cplusplus
extern "C" {
#endif

DECLARE_HANDLE(HPROCESS_SECURITY_ENVIRONMENT);

typedef enum PROCESS_SECURITY_ENVIRONMENT_FLAGS {
    PROCESS_SECURITY_ENVIRONMENT_FLAG_NONE = 0x00000000,
    PROCESS_SECURITY_ENVIRONMENT_FLAG_TERMINATE_ON_CLOSE = 0x00000001,
} PROCESS_SECURITY_ENVIRONMENT_FLAGS;

typedef enum PROCESS_SECURITY_ENVIRONMENT_SUPPORT_FLAGS {
    PSE_SUPPORT_NONE = 0x00000000,
    PSE_SUPPORT_FS_DENY = 0x00000001,
    PSE_SUPPORT_NETWORK_PROXY = 0x00000002,
    PSE_SUPPORT_FS_ENUMERATE = 0x00000004,

    PSE_SUPPORT_NETWORK_INGRESS = 0x00000008,

} PROCESS_SECURITY_ENVIRONMENT_SUPPORT_FLAGS;

DEFINE_ENUM_FLAG_OPERATORS(PROCESS_SECURITY_ENVIRONMENT_FLAGS);

WINBASEAPI
HRESULT
WINAPI
CreateProcessSecurityEnvironment(
    _In_reads_bytes_(specificationSizeBytes) BYTE const* specification,
    _In_ DWORD specificationSizeBytes,
    _In_ PROCESS_SECURITY_ENVIRONMENT_FLAGS creationFlags,
    _Outptr_result_nullonfailure_ HPROCESS_SECURITY_ENVIRONMENT* securityEnvironment
    );

WINBASEAPI
HRESULT
WINAPI
IsProcessSecurityEnvironmentVersionSupported(
    _In_ DWORD major,
    _Out_ BOOLEAN* available,
    _Out_opt_ DWORD* minor
    );

WINBASEAPI
HRESULT
WINAPI
QueryProcessSecurityEnvironmentSupport(
    _Out_ PROCESS_SECURITY_ENVIRONMENT_SUPPORT_FLAGS* supportFlags
    );

WINBASEAPI
HRESULT
WINAPI
CancelProcessSecurityEnvironmentTerminateOnClose(
    _In_ HPROCESS_SECURITY_ENVIRONMENT securityEnvironment
    );

WINBASEAPI
VOID
WINAPI
CloseProcessSecurityEnvironment(
    _In_ HPROCESS_SECURITY_ENVIRONMENT securityEnvironment
    );

DECLARE_HANDLE(HLEARNINGMODE_TRACE);

WINBASEAPI
HRESULT
WINAPI
StartLearningModeTrace(
    _In_ HPROCESS_SECURITY_ENVIRONMENT securityEnvironment,
    _Outptr_result_nullonfailure_ HLEARNINGMODE_TRACE* learningModeTrace
    );

WINBASEAPI
HRESULT
WINAPI
StopLearningModeTrace(
    _In_ HLEARNINGMODE_TRACE learningModeTrace,
    _In_opt_ PCWSTR outputEtlPath
    );

WINBASEAPI
void
WINAPI
CloseLearningModeTrace(
    _In_ HLEARNINGMODE_TRACE learningModeTrace
    );

#ifdef __cplusplus
}
#endif

#ifndef api_win_appmodel_processmodel_query_routines
#define api_win_appmodel_processmodel_query_routines

//
//Private Extension API Query Routines
//

#ifdef __cplusplus
extern "C" {
#endif

BOOLEAN
__stdcall
IsCreateProcessSecurityEnvironmentPresent(
    VOID
    );

BOOLEAN
__stdcall
IsIsProcessSecurityEnvironmentVersionSupportedPresent(
    VOID
    );

BOOLEAN
__stdcall
IsQueryProcessSecurityEnvironmentSupportPresent(
    VOID
    );

BOOLEAN
__stdcall
IsCancelProcessSecurityEnvironmentTerminateOnClosePresent(
    VOID
    );

BOOLEAN
__stdcall
IsCloseProcessSecurityEnvironmentPresent(
    VOID
    );

BOOLEAN
__stdcall
IsStartLearningModeTracePresent(
    VOID
    );

BOOLEAN
__stdcall
IsStopLearningModeTracePresent(
    VOID
    );

BOOLEAN
__stdcall
IsCloseLearningModeTracePresent(
    VOID
    );

#ifdef __cplusplus
}
#endif

#endif // endof guard

