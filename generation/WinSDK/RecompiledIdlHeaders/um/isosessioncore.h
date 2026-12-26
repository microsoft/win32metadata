// Copyright (c) Microsoft Corporation. All rights reserved.
//
// isosessioncore.h -- Agent Win32 APIs (IsoSessionCore.dll).
//
// Flat C / Win32 surface for IsolationSession agents: identity queries plus provisioning and
// session-start primitives.

#ifdef _MSC_VER
#pragma once
#endif

#if NTDDI_VERSION >= NTDDI_WIN11_GE

#include <windows.h>
#include <objbase.h>  // STDAPI / STDAPI_ / STDAPICALLTYPE (frozen calling convention)

#ifdef __cplusplus
extern "C" {
#endif

// Sentinel selecting the caller's current session (mirrors WTS_CURRENT_SESSION).
#define ISOSESSION_CURRENT_SESSION ((ULONG)-1)

typedef struct IsoSessionAgentUserInfo
{
    const SID* AgentUserSid;
    PCWSTR AgentAccountName;
    PCWSTR AgentDisplayName;
    PCWSTR OwningAppId;
    const SID* OwningUserSid;
} IsoSessionAgentUserInfo;

// Describes the owning user of an AgentUser.
typedef struct IsoSessionAgentOwnerInfo
{
    const SID* UserSid;
    PCWSTR AccountName;
    PCWSTR DisplayName;
} IsoSessionAgentOwnerInfo;

// Device-wide IsolationSession capabilities queried via IsoSessionGetDeviceCapability.
typedef enum IsoSessionCapability
{
    IsoSessionCapability_None = 0,
    IsoSessionCapability_AgentSession = 1,
    IsoSessionCapability_LocalAgentUser = 2,
    IsoSessionCapability_EnterpriseAgentUser = 3
} IsoSessionCapability;

// Identifies the kind of a session.
typedef enum IsoSessionKind
{
    IsoSessionKind_None = 0,
    IsoSessionKind_Composable = 1,
    Experimental_IsoSessionKind_Shell = 2,
} IsoSessionKind;

// Queries a device-wide IsolationSession capability value.
STDAPI
IsoSessionGetDeviceCapability(
    _In_  IsoSessionCapability capability,
    _Out_ INT32* value);

// Reports the kind of a live agent session, or None for a non-agent session.
STDAPI
IsoSessionGetSessionKind(
    _In_  ULONG sessionId,
    _Out_ IsoSessionKind* sessionKind);

// Reports the owning session of an agent session.
STDAPI
IsoSessionGetAgentSessionOwner(
    _In_  ULONG sessionId,
    _Out_ ULONG* owningSessionId);

// Reports the kind of agent session a user is provisioned for.
STDAPI
IsoSessionGetAgentUserKind(
    _In_opt_ PSID userSid,
    _Out_    IsoSessionKind* userKind);

// Reports whether a user is an agent user.
STDAPI
IsoSessionIsAgentUser(
    _In_opt_ PSID userSid,
    _Out_    BOOL* isAgentUser);

// Gets the owning user of an AgentUser.
STDAPI
IsoSessionGetAgentOwnerInfo(
    _In_opt_ PSID userSid,
    _Out_ IsoSessionAgentOwnerInfo* ownerInfo);

// Releases resources owned by an IsoSessionAgentOwnerInfo and resets its members. The structure
// itself is caller-allocated and is not released. Passing NULL is a no-op.
STDAPI_(void)
IsoSessionFreeAgentOwnerInfo(
    _In_opt_ IsoSessionAgentOwnerInfo* ownerInfo);

// Enumerate agent users owned by a user.
STDAPI
IsoSessionEnumAgentUsers(
    _In_opt_ PSID owningUserSid,
    _In_opt_ PCWSTR appId,
    _Outptr_result_buffer_maybenull_(*usersCount) IsoSessionAgentUserInfo** users,
    _Out_    ULONG* usersCount);

// Releases an IsoSessionAgentUserInfo array and the resources owned by each entry. Passing NULL is
// a no-op.
STDAPI_(void)
IsoSessionFreeAgentUserList(
    _In_reads_opt_(usersCount) IsoSessionAgentUserInfo* users,
    _In_ ULONG usersCount);

// Gets info for a single agent user.
STDAPI
IsoSessionGetAgentUserInfo(
    _In_opt_ PSID agentUserSid,
    _Out_ IsoSessionAgentUserInfo* info);

// Releases resources owned by an IsoSessionAgentUserInfo and resets its members. The structure
// itself is caller-allocated and is not released. Passing NULL is a no-op.
STDAPI_(void)
IsoSessionFreeAgentUserInfo(
    _In_opt_ IsoSessionAgentUserInfo* info);

// Bundles the WAM token inputs used to resolve an Entra (enterprise/cloud) agent identity.
typedef struct IsoSessionEnterpriseAgentToken
{
    PVOID  AccessToken;
    ULONG  AccessTokenSize;
    PCWSTR EnterpriseUserOid;  // required whenever AccessToken is supplied
} IsoSessionEnterpriseAgentToken;

// Describes an Entra (enterprise/cloud) agent user.
typedef struct IsoSessionEnterpriseAgentUserInfo
{
    PCWSTR AgentUserId;   // Entra directory object id of the agent identity
    PCWSTR AgentUserSid;
    PCWSTR AgentUserUpn;
} IsoSessionEnterpriseAgentUserInfo;

// Resolves the calling agent's own enterprise (Entra) agent identity.
STDAPI
IsoSessionResolveEnterpriseAgentUsers(
    _In_opt_ const IsoSessionEnterpriseAgentToken* token,
    _In_     PCWSTR appId,
    _Outptr_result_buffer_maybenull_(*usersCount) IsoSessionEnterpriseAgentUserInfo** users,
    _Out_    ULONG* usersCount);

// Resolves the enterprise (Entra) agent identity owned by an explicit user and profile.
STDAPI
IsoSessionResolveEnterpriseAgentUsersForOwner(
    _In_opt_ const IsoSessionEnterpriseAgentToken* token,
    _In_     PSID   owningUserSid,
    _In_     PCWSTR appId,
    _In_     PCWSTR profileId,
    _Outptr_result_buffer_maybenull_(*usersCount) IsoSessionEnterpriseAgentUserInfo** users,
    _Out_    ULONG* usersCount);

// Releases an IsoSessionEnterpriseAgentUserInfo array and the resources owned by each entry.
// Passing NULL is a no-op.
STDAPI_(void)
IsoSessionFreeEnterpriseAgentUserList(
    _In_reads_opt_(usersCount) IsoSessionEnterpriseAgentUserInfo* users,
    _In_ ULONG usersCount);

// Creates an agent account for an owning user and app.
STDAPI
IsoSessionCreateLocalAgentAccount(
    _In_ PSID owningUserSid,
    _In_ PCWSTR owningAppId,
    _In_ PCWSTR agentName);

// Deletes an agent account previously created for an owning user and app.
STDAPI
IsoSessionDeleteLocalAgentAccount(
    _In_ PSID owningUserSid,
    _In_ PCWSTR owningAppId,
    _In_ PCWSTR agentName);

// Retrieves a one-time logon credential for a local agent account.
STDAPI
IsoSessionGetLocalAgentLogonCredential(
    _In_ PSID owningUserSid,
    _In_ PCWSTR owningAppId,
    _In_ PCWSTR agentName,
    _Outptr_ PVOID* credential);

// Retrieves a one-time logon credential for an enterprise (cloud) agent account.
STDAPI
IsoSessionGetEnterpriseAgentLogonCredential(
    _In_ PSID owningUserSid,
    _In_ PCWSTR owningAppId,
    _In_ PCWSTR agentUpn,
    _In_reads_bytes_(wamTokenSize) const BYTE* wamToken,
    _In_ ULONG wamTokenSize,
    _Outptr_ PVOID* credential);

// Frees a logon credential returned by this DLL. Safe to call on NULL.
STDAPI_(void)
IsoSessionFreeLogonCredential(
    _In_opt_ PVOID credential);

// Makes a user SID resolvable by the specified domain and user name for the current session.
STDAPI
IsoSessionAddUserMapping(
    _In_     PCWSTR domainName,
    _In_opt_ PCWSTR userName,
    _In_     PSID   userSid);

// Hides an agent user account from the logon UI.
STDAPI
IsoSessionHideAgentUserFromLogonUI(
    _In_ PCWSTR agentUserName);

// Creates a pseudoconsole hosted as the given user.
STDAPI
IsoSessionCreatePseudoConsoleAsUser(
    _In_  HANDLE userToken,
    _In_  COORD size,
    _In_  HANDLE inputHandle,
    _In_  HANDLE outputHandle,
    _In_  DWORD pseudoConsoleFlags,
    _Out_ HPCON* pseudoConsole);

#ifdef __cplusplus
} // extern "C"
#endif

#endif // NTDDI_VERSION >= NTDDI_WIN11_GE
