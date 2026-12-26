
#pragma warning( disable: 4049 )  /* more than 64k source lines */

/* verify that the <rpcndr.h> version is high enough to compile this file*/
#ifndef __REQUIRED_RPCNDR_H_VERSION__
#define __REQUIRED_RPCNDR_H_VERSION__ 500
#endif

/* verify that the <rpcsal.h> version is high enough to compile this file*/
#ifndef __REQUIRED_RPCSAL_H_VERSION__
#define __REQUIRED_RPCSAL_H_VERSION__ 100
#endif

#include <rpc.h>
#include <rpcndr.h>

#ifndef __RPCNDR_H_VERSION__
#error this stub requires an updated version of <rpcndr.h>
#endif /* __RPCNDR_H_VERSION__ */

#ifndef COM_NO_WINDOWS_H
#include <windows.h>
#include <ole2.h>
#endif /*COM_NO_WINDOWS_H*/
#ifndef __windows2Eai2Eisolationsession2Epreview_h__
#define __windows2Eai2Eisolationsession2Epreview_h__
#ifndef __windows2Eai2Eisolationsession2Epreview_p_h__
#define __windows2Eai2Eisolationsession2Epreview_p_h__


#pragma once

//
// Deprecated attribute support
//

#pragma push_macro("DEPRECATED")
#undef DEPRECATED

#if !defined(DISABLE_WINRT_DEPRECATION)
#if defined(__cplusplus)
#if __cplusplus >= 201402
#define DEPRECATED(x) [[deprecated(x)]]
#define DEPRECATEDENUMERATOR(x) [[deprecated(x)]]
#elif defined(_MSC_VER)
#if _MSC_VER >= 1900
#define DEPRECATED(x) [[deprecated(x)]]
#define DEPRECATEDENUMERATOR(x) [[deprecated(x)]]
#else
#define DEPRECATED(x) __declspec(deprecated(x))
#define DEPRECATEDENUMERATOR(x)
#endif // _MSC_VER >= 1900
#else // Not Standard C++ or MSVC, ignore the construct.
#define DEPRECATED(x)
#define DEPRECATEDENUMERATOR(x)
#endif  // C++ deprecation
#else // C - disable deprecation
#define DEPRECATED(x)
#define DEPRECATEDENUMERATOR(x)
#endif
#else // Deprecation is disabled
#define DEPRECATED(x)
#define DEPRECATEDENUMERATOR(x)
#endif  /* DEPRECATED */

// Disable Deprecation for this header, MIDL verifies that cross-type access is acceptable
#ifdef __clang__
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Wdeprecated-declarations"
#else
#pragma warning(push)
#pragma warning(disable: 4996)
#endif

// Ensure that the setting of the /ns_prefix command line switch is consistent for all headers.
// If you get an error from the compiler indicating "warning C4005: 'CHECK_NS_PREFIX_STATE': macro redefinition", this
// indicates that you have included two different headers with different settings for the /ns_prefix MIDL command line switch
#if !defined(DISABLE_NS_PREFIX_CHECKS)
#define CHECK_NS_PREFIX_STATE "always"
#endif // !defined(DISABLE_NS_PREFIX_CHECKS)


#pragma push_macro("MIDL_CONST_ID")
#undef MIDL_CONST_ID
#define MIDL_CONST_ID const __declspec(selectany)


//  API Contract Inclusion Definitions
#if !defined(SPECIFIC_API_CONTRACT_DEFINITIONS)
#if !defined(WINDOWS_FOUNDATION_FOUNDATIONCONTRACT_VERSION)
#define WINDOWS_FOUNDATION_FOUNDATIONCONTRACT_VERSION 0x40000
#endif // defined(WINDOWS_FOUNDATION_FOUNDATIONCONTRACT_VERSION)

#if !defined(WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION)
#define WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION 0x140000
#endif // defined(WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION)

#endif // defined(SPECIFIC_API_CONTRACT_DEFINITIONS)


// Header files for imported files
#include "inspectable.h"
#include "AsyncInfo.h"
#include "EventToken.h"
#include "windowscontracts.h"
#include "Windows.Foundation.h"
#include "Windows.UI.h"
// Importing Collections header
#include <windows.foundation.collections.h>

#if defined(__cplusplus) && !defined(CINTERFACE)
/* Forward Declarations */
#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_FWD_DEFINED__
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    interface IIsoSessionError;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */
#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError ABI::Windows::AI::IsolationSession::Preview::IIsoSessionError

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_FWD_DEFINED__
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    interface IIsoSessionErrorPreview2;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */
#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2 ABI::Windows::AI::IsolationSession::Preview::IIsoSessionErrorPreview2

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_FWD_DEFINED__
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    interface IIsoSessionErrorPreview3;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */
#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3 ABI::Windows::AI::IsolationSession::Preview::IIsoSessionErrorPreview3

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_FWD_DEFINED__
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    interface IIsoSessionOps;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */
#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps ABI::Windows::AI::IsolationSession::Preview::IIsoSessionOps

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_FWD_DEFINED__
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    interface IIsoSessionOpsPreview2;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */
#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2 ABI::Windows::AI::IsolationSession::Preview::IIsoSessionOpsPreview2

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_FWD_DEFINED__
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    interface IIsoSessionOpsPreview3;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */
#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3 ABI::Windows::AI::IsolationSession::Preview::IIsoSessionOpsPreview3

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_FWD_DEFINED__
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    interface IIsoSessionOpsPreview4;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */
#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4 ABI::Windows::AI::IsolationSession::Preview::IIsoSessionOpsPreview4

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_FWD_DEFINED__
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    interface IIsoSessionProcess;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */
#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess ABI::Windows::AI::IsolationSession::Preview::IIsoSessionProcess

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_FWD_DEFINED__
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    interface IIsoSessionProcessOptions;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */
#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions ABI::Windows::AI::IsolationSession::Preview::IIsoSessionProcessOptions

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_FWD_DEFINED__
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    interface IIsoSessionProcessPreview2;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */
#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2 ABI::Windows::AI::IsolationSession::Preview::IIsoSessionProcessPreview2

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_FWD_DEFINED__
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    interface IIsoSessionProcessResult;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */
#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult ABI::Windows::AI::IsolationSession::Preview::IIsoSessionProcessResult

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_FWD_DEFINED__
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    interface IIsoSessionResult;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */
#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult ABI::Windows::AI::IsolationSession::Preview::IIsoSessionResult

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_FWD_DEFINED__
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    interface IIsoSessionUserResult;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */
#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult ABI::Windows::AI::IsolationSession::Preview::IIsoSessionUserResult

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_FWD_DEFINED__

// Parameterized interface forward declarations (C++)

// Collection interface definitions
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    class IsoSessionProcessResult;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000

#ifndef DEF___FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_USE
#define DEF___FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_USE
#if !defined(RO_NO_TEMPLATE_NAME)
namespace ABI { namespace Windows { namespace Foundation {
template <>
struct __declspec(uuid("f59868e6-703a-5d85-a4d6-9f6937174f45"))
IAsyncOperation<ABI::Windows::AI::IsolationSession::Preview::IsoSessionProcessResult*> : IAsyncOperation_impl<ABI::Windows::Foundation::Internal::AggregateType<ABI::Windows::AI::IsolationSession::Preview::IsoSessionProcessResult*, ABI::Windows::AI::IsolationSession::Preview::IIsoSessionProcessResult*>>
{
    static const wchar_t* z_get_rc_name_impl()
    {
        return L"Windows.Foundation.IAsyncOperation`1<Windows.AI.IsolationSession.Preview.IsoSessionProcessResult>";
    }
};
// Define a typedef for the parameterized interface specialization's mangled name.
// This allows code which uses the mangled name for the parameterized interface to access the
// correct parameterized interface specialization.
typedef IAsyncOperation<ABI::Windows::AI::IsolationSession::Preview::IsoSessionProcessResult*> __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_t;
#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult ABI::Windows::Foundation::__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_t
/* Foundation */ } /* Windows */ } /* ABI */ }

#endif // !defined(RO_NO_TEMPLATE_NAME)
#endif /* DEF___FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_USE */

#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000

#ifndef DEF___FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_USE
#define DEF___FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_USE
#if !defined(RO_NO_TEMPLATE_NAME)
namespace ABI { namespace Windows { namespace Foundation {
template <>
struct __declspec(uuid("14f12275-1917-5c09-93eb-842f3d5b63ef"))
IAsyncOperationCompletedHandler<ABI::Windows::AI::IsolationSession::Preview::IsoSessionProcessResult*> : IAsyncOperationCompletedHandler_impl<ABI::Windows::Foundation::Internal::AggregateType<ABI::Windows::AI::IsolationSession::Preview::IsoSessionProcessResult*, ABI::Windows::AI::IsolationSession::Preview::IIsoSessionProcessResult*>>
{
    static const wchar_t* z_get_rc_name_impl()
    {
        return L"Windows.Foundation.AsyncOperationCompletedHandler`1<Windows.AI.IsolationSession.Preview.IsoSessionProcessResult>";
    }
};
// Define a typedef for the parameterized interface specialization's mangled name.
// This allows code which uses the mangled name for the parameterized interface to access the
// correct parameterized interface specialization.
typedef IAsyncOperationCompletedHandler<ABI::Windows::AI::IsolationSession::Preview::IsoSessionProcessResult*> __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_t;
#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult ABI::Windows::Foundation::__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_t
/* Foundation */ } /* Windows */ } /* ABI */ }

#endif // !defined(RO_NO_TEMPLATE_NAME)
#endif /* DEF___FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_USE */

#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    class IsoSessionResult;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000

#ifndef DEF___FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_USE
#define DEF___FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_USE
#if !defined(RO_NO_TEMPLATE_NAME)
namespace ABI { namespace Windows { namespace Foundation {
template <>
struct __declspec(uuid("a25eed24-0987-56ff-b76a-3a47af27d512"))
IAsyncOperation<ABI::Windows::AI::IsolationSession::Preview::IsoSessionResult*> : IAsyncOperation_impl<ABI::Windows::Foundation::Internal::AggregateType<ABI::Windows::AI::IsolationSession::Preview::IsoSessionResult*, ABI::Windows::AI::IsolationSession::Preview::IIsoSessionResult*>>
{
    static const wchar_t* z_get_rc_name_impl()
    {
        return L"Windows.Foundation.IAsyncOperation`1<Windows.AI.IsolationSession.Preview.IsoSessionResult>";
    }
};
// Define a typedef for the parameterized interface specialization's mangled name.
// This allows code which uses the mangled name for the parameterized interface to access the
// correct parameterized interface specialization.
typedef IAsyncOperation<ABI::Windows::AI::IsolationSession::Preview::IsoSessionResult*> __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_t;
#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult ABI::Windows::Foundation::__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_t
/* Foundation */ } /* Windows */ } /* ABI */ }

#endif // !defined(RO_NO_TEMPLATE_NAME)
#endif /* DEF___FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_USE */

#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000

#ifndef DEF___FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_USE
#define DEF___FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_USE
#if !defined(RO_NO_TEMPLATE_NAME)
namespace ABI { namespace Windows { namespace Foundation {
template <>
struct __declspec(uuid("25012ab4-d901-5c67-8616-12137d6876c8"))
IAsyncOperationCompletedHandler<ABI::Windows::AI::IsolationSession::Preview::IsoSessionResult*> : IAsyncOperationCompletedHandler_impl<ABI::Windows::Foundation::Internal::AggregateType<ABI::Windows::AI::IsolationSession::Preview::IsoSessionResult*, ABI::Windows::AI::IsolationSession::Preview::IIsoSessionResult*>>
{
    static const wchar_t* z_get_rc_name_impl()
    {
        return L"Windows.Foundation.AsyncOperationCompletedHandler`1<Windows.AI.IsolationSession.Preview.IsoSessionResult>";
    }
};
// Define a typedef for the parameterized interface specialization's mangled name.
// This allows code which uses the mangled name for the parameterized interface to access the
// correct parameterized interface specialization.
typedef IAsyncOperationCompletedHandler<ABI::Windows::AI::IsolationSession::Preview::IsoSessionResult*> __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_t;
#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult ABI::Windows::Foundation::__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_t
/* Foundation */ } /* Windows */ } /* ABI */ }

#endif // !defined(RO_NO_TEMPLATE_NAME)
#endif /* DEF___FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_USE */

#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    class IsoSessionUserResult;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000

#ifndef DEF___FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_USE
#define DEF___FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_USE
#if !defined(RO_NO_TEMPLATE_NAME)
namespace ABI { namespace Windows { namespace Foundation {
template <>
struct __declspec(uuid("95f7defc-d090-5d0e-a821-7b114b6b5e91"))
IAsyncOperation<ABI::Windows::AI::IsolationSession::Preview::IsoSessionUserResult*> : IAsyncOperation_impl<ABI::Windows::Foundation::Internal::AggregateType<ABI::Windows::AI::IsolationSession::Preview::IsoSessionUserResult*, ABI::Windows::AI::IsolationSession::Preview::IIsoSessionUserResult*>>
{
    static const wchar_t* z_get_rc_name_impl()
    {
        return L"Windows.Foundation.IAsyncOperation`1<Windows.AI.IsolationSession.Preview.IsoSessionUserResult>";
    }
};
// Define a typedef for the parameterized interface specialization's mangled name.
// This allows code which uses the mangled name for the parameterized interface to access the
// correct parameterized interface specialization.
typedef IAsyncOperation<ABI::Windows::AI::IsolationSession::Preview::IsoSessionUserResult*> __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_t;
#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult ABI::Windows::Foundation::__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_t
/* Foundation */ } /* Windows */ } /* ABI */ }

#endif // !defined(RO_NO_TEMPLATE_NAME)
#endif /* DEF___FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_USE */

#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000

#ifndef DEF___FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_USE
#define DEF___FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_USE
#if !defined(RO_NO_TEMPLATE_NAME)
namespace ABI { namespace Windows { namespace Foundation {
template <>
struct __declspec(uuid("44c7daa5-c1ea-566c-9ab0-10ea619aa696"))
IAsyncOperationCompletedHandler<ABI::Windows::AI::IsolationSession::Preview::IsoSessionUserResult*> : IAsyncOperationCompletedHandler_impl<ABI::Windows::Foundation::Internal::AggregateType<ABI::Windows::AI::IsolationSession::Preview::IsoSessionUserResult*, ABI::Windows::AI::IsolationSession::Preview::IIsoSessionUserResult*>>
{
    static const wchar_t* z_get_rc_name_impl()
    {
        return L"Windows.Foundation.AsyncOperationCompletedHandler`1<Windows.AI.IsolationSession.Preview.IsoSessionUserResult>";
    }
};
// Define a typedef for the parameterized interface specialization's mangled name.
// This allows code which uses the mangled name for the parameterized interface to access the
// correct parameterized interface specialization.
typedef IAsyncOperationCompletedHandler<ABI::Windows::AI::IsolationSession::Preview::IsoSessionUserResult*> __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_t;
#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult ABI::Windows::Foundation::__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_t
/* Foundation */ } /* Windows */ } /* ABI */ }

#endif // !defined(RO_NO_TEMPLATE_NAME)
#endif /* DEF___FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_USE */

#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)


#ifndef DEF___FIKeyValuePair_2_HSTRING_HSTRING_USE
#define DEF___FIKeyValuePair_2_HSTRING_HSTRING_USE
#if !defined(RO_NO_TEMPLATE_NAME)
namespace ABI { namespace Windows { namespace Foundation { namespace Collections {
template <>
struct __declspec(uuid("60310303-49c5-52e6-abc6-a9b36eccc716"))
IKeyValuePair<HSTRING, HSTRING> : IKeyValuePair_impl<HSTRING, HSTRING>
{
    static const wchar_t* z_get_rc_name_impl()
    {
        return L"Windows.Foundation.Collections.IKeyValuePair`2<String, String>";
    }
};
// Define a typedef for the parameterized interface specialization's mangled name.
// This allows code which uses the mangled name for the parameterized interface to access the
// correct parameterized interface specialization.
typedef IKeyValuePair<HSTRING, HSTRING> __FIKeyValuePair_2_HSTRING_HSTRING_t;
#define __FIKeyValuePair_2_HSTRING_HSTRING ABI::Windows::Foundation::Collections::__FIKeyValuePair_2_HSTRING_HSTRING_t
/* Collections */ } /* Foundation */ } /* Windows */ } /* ABI */ }

#endif // !defined(RO_NO_TEMPLATE_NAME)
#endif /* DEF___FIKeyValuePair_2_HSTRING_HSTRING_USE */



#ifndef DEF___FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_USE
#define DEF___FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_USE
#if !defined(RO_NO_TEMPLATE_NAME)
namespace ABI { namespace Windows { namespace Foundation { namespace Collections {
template <>
struct __declspec(uuid("05eb86f1-7140-5517-b88d-cbaebe57e6b1"))
IIterator<__FIKeyValuePair_2_HSTRING_HSTRING*> : IIterator_impl<__FIKeyValuePair_2_HSTRING_HSTRING*>
{
    static const wchar_t* z_get_rc_name_impl()
    {
        return L"Windows.Foundation.Collections.IIterator`1<Windows.Foundation.Collections.IKeyValuePair`2<String, String>>";
    }
};
// Define a typedef for the parameterized interface specialization's mangled name.
// This allows code which uses the mangled name for the parameterized interface to access the
// correct parameterized interface specialization.
typedef IIterator<__FIKeyValuePair_2_HSTRING_HSTRING*> __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_t;
#define __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING ABI::Windows::Foundation::Collections::__FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_t
/* Collections */ } /* Foundation */ } /* Windows */ } /* ABI */ }

#endif // !defined(RO_NO_TEMPLATE_NAME)
#endif /* DEF___FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_USE */



#ifndef DEF___FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_USE
#define DEF___FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_USE
#if !defined(RO_NO_TEMPLATE_NAME)
namespace ABI { namespace Windows { namespace Foundation { namespace Collections {
template <>
struct __declspec(uuid("e9bdaaf0-cbf6-5c72-be90-29cbf3a1319b"))
IIterable<__FIKeyValuePair_2_HSTRING_HSTRING*> : IIterable_impl<__FIKeyValuePair_2_HSTRING_HSTRING*>
{
    static const wchar_t* z_get_rc_name_impl()
    {
        return L"Windows.Foundation.Collections.IIterable`1<Windows.Foundation.Collections.IKeyValuePair`2<String, String>>";
    }
};
// Define a typedef for the parameterized interface specialization's mangled name.
// This allows code which uses the mangled name for the parameterized interface to access the
// correct parameterized interface specialization.
typedef IIterable<__FIKeyValuePair_2_HSTRING_HSTRING*> __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_t;
#define __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING ABI::Windows::Foundation::Collections::__FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_t
/* Collections */ } /* Foundation */ } /* Windows */ } /* ABI */ }

#endif // !defined(RO_NO_TEMPLATE_NAME)
#endif /* DEF___FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_USE */



#ifndef DEF___FIMapView_2_HSTRING_HSTRING_USE
#define DEF___FIMapView_2_HSTRING_HSTRING_USE
#if !defined(RO_NO_TEMPLATE_NAME)
namespace ABI { namespace Windows { namespace Foundation { namespace Collections {
template <>
struct __declspec(uuid("ac7f26f2-feb7-5b2a-8ac4-345bc62caede"))
IMapView<HSTRING, HSTRING> : IMapView_impl<HSTRING, HSTRING>
{
    static const wchar_t* z_get_rc_name_impl()
    {
        return L"Windows.Foundation.Collections.IMapView`2<String, String>";
    }
};
// Define a typedef for the parameterized interface specialization's mangled name.
// This allows code which uses the mangled name for the parameterized interface to access the
// correct parameterized interface specialization.
typedef IMapView<HSTRING, HSTRING> __FIMapView_2_HSTRING_HSTRING_t;
#define __FIMapView_2_HSTRING_HSTRING ABI::Windows::Foundation::Collections::__FIMapView_2_HSTRING_HSTRING_t
/* Collections */ } /* Foundation */ } /* Windows */ } /* ABI */ }

#endif // !defined(RO_NO_TEMPLATE_NAME)
#endif /* DEF___FIMapView_2_HSTRING_HSTRING_USE */



#ifndef DEF___FIMap_2_HSTRING_HSTRING_USE
#define DEF___FIMap_2_HSTRING_HSTRING_USE
#if !defined(RO_NO_TEMPLATE_NAME)
namespace ABI { namespace Windows { namespace Foundation { namespace Collections {
template <>
struct __declspec(uuid("f6d1f700-49c2-52ae-8154-826f9908773c"))
IMap<HSTRING, HSTRING> : IMap_impl<HSTRING, HSTRING>
{
    static const wchar_t* z_get_rc_name_impl()
    {
        return L"Windows.Foundation.Collections.IMap`2<String, String>";
    }
};
// Define a typedef for the parameterized interface specialization's mangled name.
// This allows code which uses the mangled name for the parameterized interface to access the
// correct parameterized interface specialization.
typedef IMap<HSTRING, HSTRING> __FIMap_2_HSTRING_HSTRING_t;
#define __FIMap_2_HSTRING_HSTRING ABI::Windows::Foundation::Collections::__FIMap_2_HSTRING_HSTRING_t
/* Collections */ } /* Foundation */ } /* Windows */ } /* ABI */ }

#endif // !defined(RO_NO_TEMPLATE_NAME)
#endif /* DEF___FIMap_2_HSTRING_HSTRING_USE */


namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    class IsoSessionProcess;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000

#ifndef DEF___FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable_USE
#define DEF___FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable_USE
#if !defined(RO_NO_TEMPLATE_NAME)
namespace ABI { namespace Windows { namespace Foundation {
template <>
struct __declspec(uuid("caf65f95-7ff6-537d-8813-fba28e050a76"))
ITypedEventHandler<ABI::Windows::AI::IsolationSession::Preview::IsoSessionProcess*, IInspectable*> : ITypedEventHandler_impl<ABI::Windows::Foundation::Internal::AggregateType<ABI::Windows::AI::IsolationSession::Preview::IsoSessionProcess*, ABI::Windows::AI::IsolationSession::Preview::IIsoSessionProcess*>, IInspectable*>
{
    static const wchar_t* z_get_rc_name_impl()
    {
        return L"Windows.Foundation.TypedEventHandler`2<Windows.AI.IsolationSession.Preview.IsoSessionProcess, Object>";
    }
};
// Define a typedef for the parameterized interface specialization's mangled name.
// This allows code which uses the mangled name for the parameterized interface to access the
// correct parameterized interface specialization.
typedef ITypedEventHandler<ABI::Windows::AI::IsolationSession::Preview::IsoSessionProcess*, IInspectable*> __FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable_t;
#define __FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable ABI::Windows::Foundation::__FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable_t
/* Foundation */ } /* Windows */ } /* ABI */ }

#endif // !defined(RO_NO_TEMPLATE_NAME)
#endif /* DEF___FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable_USE */

#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

#ifndef ____x_ABI_CWindows_CFoundation_CIClosable_FWD_DEFINED__
#define ____x_ABI_CWindows_CFoundation_CIClosable_FWD_DEFINED__
namespace ABI {
    namespace Windows {
        namespace Foundation {
            interface IClosable;
        } /* Foundation */
    } /* Windows */
} /* ABI */
#define __x_ABI_CWindows_CFoundation_CIClosable ABI::Windows::Foundation::IClosable

#endif // ____x_ABI_CWindows_CFoundation_CIClosable_FWD_DEFINED__

namespace ABI {
    namespace Windows {
        namespace UI {
            typedef struct WindowId WindowId;
        } /* UI */
    } /* Windows */
} /* ABI */

namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    typedef enum IsoSessionFeature : int IsoSessionFeature;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    class IsoSessionError;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    class IsoSessionProcessOptions;
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

/*
 *
 * Struct Windows.AI.IsolationSession.Preview.IsoSessionFeature
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    enum IsoSessionFeature : int
                    {
                        IsoSessionFeature_Unknown = 0,
                        IsoSessionFeature_LocalAgentUser = 1,
                        IsoSessionFeature_EnterpriseAgentUser = 2,
                        IsoSessionFeature_AppScopedRegistration = 3,
                        IsoSessionFeature_DeducedEnterpriseAgentUser = 4,
                    };
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionError
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionError
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionError[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionError";
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    MIDL_INTERFACE("39e104da-6f4b-5fe8-a63f-f28fd8c3d606")
                    IIsoSessionError : public IInspectable
                    {
                    public:
                        virtual HRESULT STDMETHODCALLTYPE get_Code(
                            HRESULT* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_IsError(
                            boolean* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_Message(
                            HSTRING* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_Remediation(
                            HSTRING* value
                            ) = 0;
                    };

                    MIDL_CONST_ID IID& IID_IIsoSessionError = __uuidof(IIsoSessionError);
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionErrorPreview2
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionError
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionErrorPreview2[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionErrorPreview2";
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    MIDL_INTERFACE("d01fc5cc-fdfc-513a-9045-235932a03212")
                    IIsoSessionErrorPreview2 : public IInspectable
                    {
                    public:
                        virtual HRESULT STDMETHODCALLTYPE get_Diagnostics(
                            HSTRING* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_FailingStage(
                            HSTRING* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_UnderlyingError(
                            HRESULT* value
                            ) = 0;
                    };

                    MIDL_CONST_ID IID& IID_IIsoSessionErrorPreview2 = __uuidof(IIsoSessionErrorPreview2);
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionErrorPreview3
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionError
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionErrorPreview3[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionErrorPreview3";
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    MIDL_INTERFACE("a81bc040-b534-5786-986e-9530bd12e588")
                    IIsoSessionErrorPreview3 : public IInspectable
                    {
                    public:
                        virtual HRESULT STDMETHODCALLTYPE Format(
                            HSTRING* result
                            ) = 0;
                    };

                    MIDL_CONST_ID IID& IID_IIsoSessionErrorPreview3 = __uuidof(IIsoSessionErrorPreview3);
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionOps
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionOps
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionOps[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionOps";
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    MIDL_INTERFACE("abe3e450-1dd6-5c8f-88d1-f5522b785b96")
                    IIsoSessionOps : public IInspectable
                    {
                    public:
                        virtual HRESULT STDMETHODCALLTYPE get_BehaviorVersion(
                            INT32* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE AddUserAsync(
                            HSTRING optEnterpriseAccountName,
                            HSTRING optWamToken,
                            __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult** operation
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE GetFeatureLevel(
                            ABI::Windows::AI::IsolationSession::Preview::IsoSessionFeature feature,
                            INT32* result
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE RemoveUserAsync(
                            HSTRING agentUserName,
                            __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult** operation
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE RunProcessWithOptionsAsync(
                            HSTRING agentUserName,
                            HSTRING processPath,
                            HSTRING arguments,
                            ABI::Windows::AI::IsolationSession::Preview::IIsoSessionProcessOptions* options,
                            __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult** operation
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE StartSessionAsync(
                            HSTRING agentUserName,
                            HSTRING optWamToken,
                            __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult** operation
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE StopSessionAsync(
                            HSTRING agentUserName,
                            __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult** operation
                            ) = 0;
                    };

                    MIDL_CONST_ID IID& IID_IIsoSessionOps = __uuidof(IIsoSessionOps);
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview2
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionOps
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionOpsPreview2[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview2";
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    MIDL_INTERFACE("2e26214d-02c1-5dc5-9ce7-f9a41cddd5b1")
                    IIsoSessionOpsPreview2 : public IInspectable
                    {
                    public:
                        virtual HRESULT STDMETHODCALLTYPE AddUserAsync2(
                            HSTRING optAppId,
                            HSTRING optEnterpriseAccountName,
                            HSTRING optWamToken,
                            __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult** operation
                            ) = 0;
                    };

                    MIDL_CONST_ID IID& IID_IIsoSessionOpsPreview2 = __uuidof(IIsoSessionOpsPreview2);
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview3
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionOps
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionOpsPreview3[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview3";
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    MIDL_INTERFACE("142b6655-e129-570d-902f-c20483662239")
                    IIsoSessionOpsPreview3 : public IInspectable
                    {
                    public:
                        virtual HRESULT STDMETHODCALLTYPE get_IsLocalAgentUserSupported(
                            boolean* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_IsEnterpriseAgentUserSupported(
                            boolean* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_IsAppScopedRegistrationSupported(
                            boolean* value
                            ) = 0;
                    };

                    MIDL_CONST_ID IID& IID_IIsoSessionOpsPreview3 = __uuidof(IIsoSessionOpsPreview3);
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview4
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionOps
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionOpsPreview4[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview4";
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    MIDL_INTERFACE("4d27018c-d1b8-5cdb-9e41-97635fbb59fd")
                    IIsoSessionOpsPreview4 : public IInspectable
                    {
                    public:
                        virtual HRESULT STDMETHODCALLTYPE get_IsDeducedEnterpriseAgentUserSupported(
                            boolean* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE AddUserAsync3(
                            HSTRING optAppId,
                            ABI::Windows::UI::WindowId parentWindowId,
                            __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult** operation
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE StartSessionAsync2(
                            HSTRING agentUserName,
                            ABI::Windows::UI::WindowId parentWindowId,
                            __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult** operation
                            ) = 0;
                    };

                    MIDL_CONST_ID IID& IID_IIsoSessionOpsPreview4 = __uuidof(IIsoSessionOpsPreview4);
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionProcess
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionProcess
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionProcess[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionProcess";
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    MIDL_INTERFACE("1cccc074-ce04-527c-8b2f-d367930af570")
                    IIsoSessionProcess : public IInspectable
                    {
                    public:
                        virtual HRESULT STDMETHODCALLTYPE get_ErrorHandle(
                            UINT64* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_ExitCode(
                            INT32* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_InputHandle(
                            UINT64* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_OutputHandle(
                            UINT64* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE CloseStandardInput(void) = 0;
                        virtual HRESULT STDMETHODCALLTYPE ResizeConsole(
                            UINT16 columns,
                            UINT16 rows
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE SendCtrlClose(void) = 0;
                        virtual HRESULT STDMETHODCALLTYPE Terminate(void) = 0;
                        virtual HRESULT STDMETHODCALLTYPE WaitForExit(
                            UINT32 timeoutMs,
                            INT32* result
                            ) = 0;
                    };

                    MIDL_CONST_ID IID& IID_IIsoSessionProcess = __uuidof(IIsoSessionProcess);
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionProcessOptions
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionProcessOptions
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionProcessOptions[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionProcessOptions";
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    MIDL_INTERFACE("20e0f2f6-3b48-5f60-b97c-e856754ded74")
                    IIsoSessionProcessOptions : public IInspectable
                    {
                    public:
                        virtual HRESULT STDMETHODCALLTYPE get_Environment(
                            __FIMap_2_HSTRING_HSTRING** value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_InteractiveConsole(
                            boolean* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE put_InteractiveConsole(
                            boolean value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_RedirectStandardError(
                            boolean* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE put_RedirectStandardError(
                            boolean value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_RedirectStandardInput(
                            boolean* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE put_RedirectStandardInput(
                            boolean value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_RedirectStandardOutput(
                            boolean* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE put_RedirectStandardOutput(
                            boolean value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_TimeoutMilliseconds(
                            UINT32* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE put_TimeoutMilliseconds(
                            UINT32 value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_WorkingDirectory(
                            HSTRING* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE put_WorkingDirectory(
                            HSTRING value
                            ) = 0;
                    };

                    MIDL_CONST_ID IID& IID_IIsoSessionProcessOptions = __uuidof(IIsoSessionProcessOptions);
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionProcessPreview2
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionProcess
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionProcessPreview2[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionProcessPreview2";
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    MIDL_INTERFACE("eb6a3efa-736d-5301-a241-6d36eda0905a")
                    IIsoSessionProcessPreview2 : public IInspectable
                    {
                    public:
                        virtual HRESULT STDMETHODCALLTYPE get_IsRunning(
                            boolean* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE add_Exited(
                            __FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable* handler,
                            EventRegistrationToken* token
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE remove_Exited(
                            EventRegistrationToken token
                            ) = 0;
                    };

                    MIDL_CONST_ID IID& IID_IIsoSessionProcessPreview2 = __uuidof(IIsoSessionProcessPreview2);
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionProcessResult
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionProcessResult
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionProcessResult[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionProcessResult";
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    MIDL_INTERFACE("30c5f8a5-efb8-5872-b8f9-be625090b9ba")
                    IIsoSessionProcessResult : public IInspectable
                    {
                    public:
                        virtual HRESULT STDMETHODCALLTYPE get_Error(
                            ABI::Windows::AI::IsolationSession::Preview::IIsoSessionError** value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_Process(
                            ABI::Windows::AI::IsolationSession::Preview::IIsoSessionProcess** value
                            ) = 0;
                    };

                    MIDL_CONST_ID IID& IID_IIsoSessionProcessResult = __uuidof(IIsoSessionProcessResult);
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionResult
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionResult
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionResult[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionResult";
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    MIDL_INTERFACE("c0f5de66-c487-571c-87a0-13a0854a7db0")
                    IIsoSessionResult : public IInspectable
                    {
                    public:
                        virtual HRESULT STDMETHODCALLTYPE get_Error(
                            ABI::Windows::AI::IsolationSession::Preview::IIsoSessionError** value
                            ) = 0;
                    };

                    MIDL_CONST_ID IID& IID_IIsoSessionResult = __uuidof(IIsoSessionResult);
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionUserResult
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionUserResult
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionUserResult[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionUserResult";
namespace ABI {
    namespace Windows {
        namespace AI {
            namespace IsolationSession {
                namespace Preview {
                    MIDL_INTERFACE("8733fb07-cce2-5483-95a7-0a68cbd7641a")
                    IIsoSessionUserResult : public IInspectable
                    {
                    public:
                        virtual HRESULT STDMETHODCALLTYPE get_AgentUserName(
                            HSTRING* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_AgentUserSid(
                            HSTRING* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_EphemeralWorkspacePath(
                            HSTRING* value
                            ) = 0;
                        virtual HRESULT STDMETHODCALLTYPE get_Error(
                            ABI::Windows::AI::IsolationSession::Preview::IIsoSessionError** value
                            ) = 0;
                    };

                    MIDL_CONST_ID IID& IID_IIsoSessionUserResult = __uuidof(IIsoSessionUserResult);
                } /* Preview */
            } /* IsolationSession */
        } /* AI */
    } /* Windows */
} /* ABI */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Class Windows.AI.IsolationSession.Preview.IsoSessionError
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * RuntimeClass can be activated.
 *   Type can be activated via RoActivateInstance starting with version 19.0 of the Windows.Foundation.UniversalApiContract API contract
 *
 * Class implements the following interfaces:
 *    Windows.AI.IsolationSession.Preview.IIsoSessionError ** Default Interface **
 *    Windows.AI.IsolationSession.Preview.IIsoSessionErrorPreview2
 *    Windows.AI.IsolationSession.Preview.IIsoSessionErrorPreview3
 *
 * Class Threading Model:  Both Single and Multi Threaded Apartment
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#ifndef RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionError_DEFINED
#define RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionError_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_Windows_AI_IsolationSession_Preview_IsoSessionError[] = L"Windows.AI.IsolationSession.Preview.IsoSessionError";
#endif
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Class Windows.AI.IsolationSession.Preview.IsoSessionOps
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * RuntimeClass can be activated.
 *   Type can be activated via RoActivateInstance starting with version 19.0 of the Windows.Foundation.UniversalApiContract API contract
 *
 * Class implements the following interfaces:
 *    Windows.AI.IsolationSession.Preview.IIsoSessionOps ** Default Interface **
 *    Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview2
 *    Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview3
 *    Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview4
 *
 * Class Threading Model:  Both Single and Multi Threaded Apartment
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#ifndef RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionOps_DEFINED
#define RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionOps_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_Windows_AI_IsolationSession_Preview_IsoSessionOps[] = L"Windows.AI.IsolationSession.Preview.IsoSessionOps";
#endif
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Class Windows.AI.IsolationSession.Preview.IsoSessionProcess
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Class implements the following interfaces:
 *    Windows.AI.IsolationSession.Preview.IIsoSessionProcess ** Default Interface **
 *    Windows.AI.IsolationSession.Preview.IIsoSessionProcessPreview2
 *    Windows.Foundation.IClosable
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#ifndef RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionProcess_DEFINED
#define RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionProcess_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_Windows_AI_IsolationSession_Preview_IsoSessionProcess[] = L"Windows.AI.IsolationSession.Preview.IsoSessionProcess";
#endif
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Class Windows.AI.IsolationSession.Preview.IsoSessionProcessOptions
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * RuntimeClass can be activated.
 *   Type can be activated via RoActivateInstance starting with version 19.0 of the Windows.Foundation.UniversalApiContract API contract
 *
 * Class implements the following interfaces:
 *    Windows.AI.IsolationSession.Preview.IIsoSessionProcessOptions ** Default Interface **
 *
 * Class Threading Model:  Both Single and Multi Threaded Apartment
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#ifndef RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionProcessOptions_DEFINED
#define RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionProcessOptions_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_Windows_AI_IsolationSession_Preview_IsoSessionProcessOptions[] = L"Windows.AI.IsolationSession.Preview.IsoSessionProcessOptions";
#endif
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Class Windows.AI.IsolationSession.Preview.IsoSessionProcessResult
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Class implements the following interfaces:
 *    Windows.AI.IsolationSession.Preview.IIsoSessionProcessResult ** Default Interface **
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#ifndef RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionProcessResult_DEFINED
#define RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionProcessResult_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_Windows_AI_IsolationSession_Preview_IsoSessionProcessResult[] = L"Windows.AI.IsolationSession.Preview.IsoSessionProcessResult";
#endif
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Class Windows.AI.IsolationSession.Preview.IsoSessionResult
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Class implements the following interfaces:
 *    Windows.AI.IsolationSession.Preview.IIsoSessionResult ** Default Interface **
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#ifndef RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionResult_DEFINED
#define RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionResult_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_Windows_AI_IsolationSession_Preview_IsoSessionResult[] = L"Windows.AI.IsolationSession.Preview.IsoSessionResult";
#endif
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Class Windows.AI.IsolationSession.Preview.IsoSessionUserResult
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Class implements the following interfaces:
 *    Windows.AI.IsolationSession.Preview.IIsoSessionUserResult ** Default Interface **
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#ifndef RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionUserResult_DEFINED
#define RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionUserResult_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_Windows_AI_IsolationSession_Preview_IsoSessionUserResult[] = L"Windows.AI.IsolationSession.Preview.IsoSessionUserResult";
#endif
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

#else // !defined(__cplusplus)
/* Forward Declarations */
#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_FWD_DEFINED__
typedef interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError;

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_FWD_DEFINED__
typedef interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2 __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2;

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_FWD_DEFINED__
typedef interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3 __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3;

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_FWD_DEFINED__
typedef interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps;

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_FWD_DEFINED__
typedef interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2 __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2;

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_FWD_DEFINED__
typedef interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3 __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3;

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_FWD_DEFINED__
typedef interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4 __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4;

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_FWD_DEFINED__
typedef interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess;

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_FWD_DEFINED__
typedef interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions;

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_FWD_DEFINED__
typedef interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2 __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2;

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_FWD_DEFINED__
typedef interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult;

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_FWD_DEFINED__
typedef interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult;

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_FWD_DEFINED__

#ifndef ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_FWD_DEFINED__
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_FWD_DEFINED__
typedef interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult;

#endif // ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_FWD_DEFINED__

// Parameterized interface forward declarations (C)

// Collection interface definitions

typedef interface __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult;

#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_INTERFACE_DEFINED__)
#define ____FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_INTERFACE_DEFINED__

typedef interface __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult;

//  Declare the parameterized interface IID.
EXTERN_C const IID IID___FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult;

typedef struct __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResultVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* This);
    ULONG (STDMETHODCALLTYPE* Release)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* put_Completed)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* This,
        __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* handler);
    HRESULT (STDMETHODCALLTYPE* get_Completed)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* This,
        __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult** result);
    HRESULT (STDMETHODCALLTYPE* GetResults)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* This,
        __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult** result);

    END_INTERFACE
} __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResultVtbl;

interface __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult
{
    CONST_VTBL struct __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResultVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_put_Completed(This, handler) \
    ((This)->lpVtbl->put_Completed(This, handler))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_get_Completed(This, result) \
    ((This)->lpVtbl->get_Completed(This, result))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_GetResults(This, result) \
    ((This)->lpVtbl->GetResults(This, result))

#endif /* COBJMACROS */

#endif // ____FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_INTERFACE_DEFINED__
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_INTERFACE_DEFINED__)
#define ____FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_INTERFACE_DEFINED__

typedef interface __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult;

//  Declare the parameterized interface IID.
EXTERN_C const IID IID___FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult;

typedef struct __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResultVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* This);
    ULONG (STDMETHODCALLTYPE* Release)(__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* This);
    HRESULT (STDMETHODCALLTYPE* Invoke)(__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* This,
        __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult* asyncInfo,
        AsyncStatus asyncStatus);

    END_INTERFACE
} __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResultVtbl;

interface __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult
{
    CONST_VTBL struct __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResultVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_Invoke(This, asyncInfo, asyncStatus) \
    ((This)->lpVtbl->Invoke(This, asyncInfo, asyncStatus))

#endif /* COBJMACROS */

#endif // ____FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult_INTERFACE_DEFINED__
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

typedef interface __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult;

#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_INTERFACE_DEFINED__)
#define ____FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_INTERFACE_DEFINED__

typedef interface __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult;

//  Declare the parameterized interface IID.
EXTERN_C const IID IID___FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult;

typedef struct __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResultVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* This);
    ULONG (STDMETHODCALLTYPE* Release)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* put_Completed)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* This,
        __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* handler);
    HRESULT (STDMETHODCALLTYPE* get_Completed)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* This,
        __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult** result);
    HRESULT (STDMETHODCALLTYPE* GetResults)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* This,
        __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult** result);

    END_INTERFACE
} __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResultVtbl;

interface __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult
{
    CONST_VTBL struct __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResultVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_put_Completed(This, handler) \
    ((This)->lpVtbl->put_Completed(This, handler))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_get_Completed(This, result) \
    ((This)->lpVtbl->get_Completed(This, result))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_GetResults(This, result) \
    ((This)->lpVtbl->GetResults(This, result))

#endif /* COBJMACROS */

#endif // ____FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_INTERFACE_DEFINED__
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_INTERFACE_DEFINED__)
#define ____FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_INTERFACE_DEFINED__

typedef interface __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult;

//  Declare the parameterized interface IID.
EXTERN_C const IID IID___FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult;

typedef struct __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResultVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* This);
    ULONG (STDMETHODCALLTYPE* Release)(__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* This);
    HRESULT (STDMETHODCALLTYPE* Invoke)(__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* This,
        __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult* asyncInfo,
        AsyncStatus asyncStatus);

    END_INTERFACE
} __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResultVtbl;

interface __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult
{
    CONST_VTBL struct __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResultVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_Invoke(This, asyncInfo, asyncStatus) \
    ((This)->lpVtbl->Invoke(This, asyncInfo, asyncStatus))

#endif /* COBJMACROS */

#endif // ____FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult_INTERFACE_DEFINED__
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

typedef interface __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult;

#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_INTERFACE_DEFINED__)
#define ____FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_INTERFACE_DEFINED__

typedef interface __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult;

//  Declare the parameterized interface IID.
EXTERN_C const IID IID___FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult;

typedef struct __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResultVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* This);
    ULONG (STDMETHODCALLTYPE* Release)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* put_Completed)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* This,
        __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* handler);
    HRESULT (STDMETHODCALLTYPE* get_Completed)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* This,
        __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult** result);
    HRESULT (STDMETHODCALLTYPE* GetResults)(__FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* This,
        __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult** result);

    END_INTERFACE
} __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResultVtbl;

interface __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult
{
    CONST_VTBL struct __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResultVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_put_Completed(This, handler) \
    ((This)->lpVtbl->put_Completed(This, handler))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_get_Completed(This, result) \
    ((This)->lpVtbl->get_Completed(This, result))

#define __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_GetResults(This, result) \
    ((This)->lpVtbl->GetResults(This, result))

#endif /* COBJMACROS */

#endif // ____FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_INTERFACE_DEFINED__
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_INTERFACE_DEFINED__)
#define ____FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_INTERFACE_DEFINED__

typedef interface __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult;

//  Declare the parameterized interface IID.
EXTERN_C const IID IID___FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult;

typedef struct __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResultVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* This);
    ULONG (STDMETHODCALLTYPE* Release)(__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* This);
    HRESULT (STDMETHODCALLTYPE* Invoke)(__FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* This,
        __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult* asyncInfo,
        AsyncStatus asyncStatus);

    END_INTERFACE
} __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResultVtbl;

interface __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult
{
    CONST_VTBL struct __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResultVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_Invoke(This, asyncInfo, asyncStatus) \
    ((This)->lpVtbl->Invoke(This, asyncInfo, asyncStatus))

#endif /* COBJMACROS */

#endif // ____FIAsyncOperationCompletedHandler_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult_INTERFACE_DEFINED__
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

#if !defined(____FIKeyValuePair_2_HSTRING_HSTRING_INTERFACE_DEFINED__)
#define ____FIKeyValuePair_2_HSTRING_HSTRING_INTERFACE_DEFINED__

typedef interface __FIKeyValuePair_2_HSTRING_HSTRING __FIKeyValuePair_2_HSTRING_HSTRING;

//  Declare the parameterized interface IID.
EXTERN_C const IID IID___FIKeyValuePair_2_HSTRING_HSTRING;

typedef struct __FIKeyValuePair_2_HSTRING_HSTRINGVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__FIKeyValuePair_2_HSTRING_HSTRING* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__FIKeyValuePair_2_HSTRING_HSTRING* This);
    ULONG (STDMETHODCALLTYPE* Release)(__FIKeyValuePair_2_HSTRING_HSTRING* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__FIKeyValuePair_2_HSTRING_HSTRING* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__FIKeyValuePair_2_HSTRING_HSTRING* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__FIKeyValuePair_2_HSTRING_HSTRING* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* get_Key)(__FIKeyValuePair_2_HSTRING_HSTRING* This,
        HSTRING* result);
    HRESULT (STDMETHODCALLTYPE* get_Value)(__FIKeyValuePair_2_HSTRING_HSTRING* This,
        HSTRING* result);

    END_INTERFACE
} __FIKeyValuePair_2_HSTRING_HSTRINGVtbl;

interface __FIKeyValuePair_2_HSTRING_HSTRING
{
    CONST_VTBL struct __FIKeyValuePair_2_HSTRING_HSTRINGVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __FIKeyValuePair_2_HSTRING_HSTRING_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __FIKeyValuePair_2_HSTRING_HSTRING_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __FIKeyValuePair_2_HSTRING_HSTRING_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __FIKeyValuePair_2_HSTRING_HSTRING_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __FIKeyValuePair_2_HSTRING_HSTRING_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __FIKeyValuePair_2_HSTRING_HSTRING_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __FIKeyValuePair_2_HSTRING_HSTRING_get_Key(This, result) \
    ((This)->lpVtbl->get_Key(This, result))

#define __FIKeyValuePair_2_HSTRING_HSTRING_get_Value(This, result) \
    ((This)->lpVtbl->get_Value(This, result))

#endif /* COBJMACROS */

#endif // ____FIKeyValuePair_2_HSTRING_HSTRING_INTERFACE_DEFINED__

#if !defined(____FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_INTERFACE_DEFINED__)
#define ____FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_INTERFACE_DEFINED__

typedef interface __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING;

//  Declare the parameterized interface IID.
EXTERN_C const IID IID___FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING;

typedef struct __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRINGVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING* This);
    ULONG (STDMETHODCALLTYPE* Release)(__FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* get_Current)(__FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING* This,
        __FIKeyValuePair_2_HSTRING_HSTRING** result);
    HRESULT (STDMETHODCALLTYPE* get_HasCurrent)(__FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING* This,
        boolean* result);
    HRESULT (STDMETHODCALLTYPE* MoveNext)(__FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING* This,
        boolean* result);
    HRESULT (STDMETHODCALLTYPE* GetMany)(__FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING* This,
        UINT32 itemsLength,
        __FIKeyValuePair_2_HSTRING_HSTRING** items,
        UINT32* result);

    END_INTERFACE
} __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRINGVtbl;

interface __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING
{
    CONST_VTBL struct __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRINGVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_get_Current(This, result) \
    ((This)->lpVtbl->get_Current(This, result))

#define __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_get_HasCurrent(This, result) \
    ((This)->lpVtbl->get_HasCurrent(This, result))

#define __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_MoveNext(This, result) \
    ((This)->lpVtbl->MoveNext(This, result))

#define __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_GetMany(This, itemsLength, items, result) \
    ((This)->lpVtbl->GetMany(This, itemsLength, items, result))

#endif /* COBJMACROS */

#endif // ____FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING_INTERFACE_DEFINED__

#if !defined(____FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_INTERFACE_DEFINED__)
#define ____FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_INTERFACE_DEFINED__

typedef interface __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING;

//  Declare the parameterized interface IID.
EXTERN_C const IID IID___FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING;

typedef struct __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRINGVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING* This);
    ULONG (STDMETHODCALLTYPE* Release)(__FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* First)(__FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING* This,
        __FIIterator_1___FIKeyValuePair_2_HSTRING_HSTRING** result);

    END_INTERFACE
} __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRINGVtbl;

interface __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING
{
    CONST_VTBL struct __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRINGVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_First(This, result) \
    ((This)->lpVtbl->First(This, result))

#endif /* COBJMACROS */

#endif // ____FIIterable_1___FIKeyValuePair_2_HSTRING_HSTRING_INTERFACE_DEFINED__

typedef interface __FIMapView_2_HSTRING_HSTRING __FIMapView_2_HSTRING_HSTRING;

#if !defined(____FIMapView_2_HSTRING_HSTRING_INTERFACE_DEFINED__)
#define ____FIMapView_2_HSTRING_HSTRING_INTERFACE_DEFINED__

typedef interface __FIMapView_2_HSTRING_HSTRING __FIMapView_2_HSTRING_HSTRING;

//  Declare the parameterized interface IID.
EXTERN_C const IID IID___FIMapView_2_HSTRING_HSTRING;

typedef struct __FIMapView_2_HSTRING_HSTRINGVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__FIMapView_2_HSTRING_HSTRING* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__FIMapView_2_HSTRING_HSTRING* This);
    ULONG (STDMETHODCALLTYPE* Release)(__FIMapView_2_HSTRING_HSTRING* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__FIMapView_2_HSTRING_HSTRING* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__FIMapView_2_HSTRING_HSTRING* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__FIMapView_2_HSTRING_HSTRING* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* Lookup)(__FIMapView_2_HSTRING_HSTRING* This,
        HSTRING key,
        HSTRING* result);
    HRESULT (STDMETHODCALLTYPE* get_Size)(__FIMapView_2_HSTRING_HSTRING* This,
        UINT32* result);
    HRESULT (STDMETHODCALLTYPE* HasKey)(__FIMapView_2_HSTRING_HSTRING* This,
        HSTRING key,
        boolean* result);
    HRESULT (STDMETHODCALLTYPE* Split)(__FIMapView_2_HSTRING_HSTRING* This,
        __FIMapView_2_HSTRING_HSTRING** first,
        __FIMapView_2_HSTRING_HSTRING** second);

    END_INTERFACE
} __FIMapView_2_HSTRING_HSTRINGVtbl;

interface __FIMapView_2_HSTRING_HSTRING
{
    CONST_VTBL struct __FIMapView_2_HSTRING_HSTRINGVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __FIMapView_2_HSTRING_HSTRING_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __FIMapView_2_HSTRING_HSTRING_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __FIMapView_2_HSTRING_HSTRING_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __FIMapView_2_HSTRING_HSTRING_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __FIMapView_2_HSTRING_HSTRING_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __FIMapView_2_HSTRING_HSTRING_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __FIMapView_2_HSTRING_HSTRING_Lookup(This, key, result) \
    ((This)->lpVtbl->Lookup(This, key, result))

#define __FIMapView_2_HSTRING_HSTRING_get_Size(This, result) \
    ((This)->lpVtbl->get_Size(This, result))

#define __FIMapView_2_HSTRING_HSTRING_HasKey(This, key, result) \
    ((This)->lpVtbl->HasKey(This, key, result))

#define __FIMapView_2_HSTRING_HSTRING_Split(This, first, second) \
    ((This)->lpVtbl->Split(This, first, second))

#endif /* COBJMACROS */

#endif // ____FIMapView_2_HSTRING_HSTRING_INTERFACE_DEFINED__

#if !defined(____FIMap_2_HSTRING_HSTRING_INTERFACE_DEFINED__)
#define ____FIMap_2_HSTRING_HSTRING_INTERFACE_DEFINED__

typedef interface __FIMap_2_HSTRING_HSTRING __FIMap_2_HSTRING_HSTRING;

//  Declare the parameterized interface IID.
EXTERN_C const IID IID___FIMap_2_HSTRING_HSTRING;

typedef struct __FIMap_2_HSTRING_HSTRINGVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__FIMap_2_HSTRING_HSTRING* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__FIMap_2_HSTRING_HSTRING* This);
    ULONG (STDMETHODCALLTYPE* Release)(__FIMap_2_HSTRING_HSTRING* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__FIMap_2_HSTRING_HSTRING* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__FIMap_2_HSTRING_HSTRING* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__FIMap_2_HSTRING_HSTRING* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* Lookup)(__FIMap_2_HSTRING_HSTRING* This,
        HSTRING key,
        HSTRING* result);
    HRESULT (STDMETHODCALLTYPE* get_Size)(__FIMap_2_HSTRING_HSTRING* This,
        UINT32* result);
    HRESULT (STDMETHODCALLTYPE* HasKey)(__FIMap_2_HSTRING_HSTRING* This,
        HSTRING key,
        boolean* result);
    HRESULT (STDMETHODCALLTYPE* GetView)(__FIMap_2_HSTRING_HSTRING* This,
        __FIMapView_2_HSTRING_HSTRING** result);
    HRESULT (STDMETHODCALLTYPE* Insert)(__FIMap_2_HSTRING_HSTRING* This,
        HSTRING key,
        HSTRING value,
        boolean* result);
    HRESULT (STDMETHODCALLTYPE* Remove)(__FIMap_2_HSTRING_HSTRING* This,
        HSTRING key);
    HRESULT (STDMETHODCALLTYPE* Clear)(__FIMap_2_HSTRING_HSTRING* This);

    END_INTERFACE
} __FIMap_2_HSTRING_HSTRINGVtbl;

interface __FIMap_2_HSTRING_HSTRING
{
    CONST_VTBL struct __FIMap_2_HSTRING_HSTRINGVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __FIMap_2_HSTRING_HSTRING_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __FIMap_2_HSTRING_HSTRING_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __FIMap_2_HSTRING_HSTRING_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __FIMap_2_HSTRING_HSTRING_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __FIMap_2_HSTRING_HSTRING_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __FIMap_2_HSTRING_HSTRING_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __FIMap_2_HSTRING_HSTRING_Lookup(This, key, result) \
    ((This)->lpVtbl->Lookup(This, key, result))

#define __FIMap_2_HSTRING_HSTRING_get_Size(This, result) \
    ((This)->lpVtbl->get_Size(This, result))

#define __FIMap_2_HSTRING_HSTRING_HasKey(This, key, result) \
    ((This)->lpVtbl->HasKey(This, key, result))

#define __FIMap_2_HSTRING_HSTRING_GetView(This, result) \
    ((This)->lpVtbl->GetView(This, result))

#define __FIMap_2_HSTRING_HSTRING_Insert(This, key, value, result) \
    ((This)->lpVtbl->Insert(This, key, value, result))

#define __FIMap_2_HSTRING_HSTRING_Remove(This, key) \
    ((This)->lpVtbl->Remove(This, key))

#define __FIMap_2_HSTRING_HSTRING_Clear(This) \
    ((This)->lpVtbl->Clear(This))

#endif /* COBJMACROS */

#endif // ____FIMap_2_HSTRING_HSTRING_INTERFACE_DEFINED__

#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable_INTERFACE_DEFINED__)
#define ____FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable_INTERFACE_DEFINED__

typedef interface __FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable __FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable;

//  Declare the parameterized interface IID.
EXTERN_C const IID IID___FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable;

typedef struct __FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectableVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable* This);
    ULONG (STDMETHODCALLTYPE* Release)(__FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable* This);
    HRESULT (STDMETHODCALLTYPE* Invoke)(__FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable* This,
        __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* sender,
        IInspectable* args);

    END_INTERFACE
} __FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectableVtbl;

interface __FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable
{
    CONST_VTBL struct __FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectableVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable_Invoke(This, sender, args) \
    ((This)->lpVtbl->Invoke(This, sender, args))

#endif /* COBJMACROS */

#endif // ____FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable_INTERFACE_DEFINED__
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

#ifndef ____x_ABI_CWindows_CFoundation_CIClosable_FWD_DEFINED__
#define ____x_ABI_CWindows_CFoundation_CIClosable_FWD_DEFINED__
typedef interface __x_ABI_CWindows_CFoundation_CIClosable __x_ABI_CWindows_CFoundation_CIClosable;

#endif // ____x_ABI_CWindows_CFoundation_CIClosable_FWD_DEFINED__

typedef struct __x_ABI_CWindows_CUI_CWindowId __x_ABI_CWindows_CUI_CWindowId;

typedef enum __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIsoSessionFeature __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIsoSessionFeature;

/*
 *
 * Struct Windows.AI.IsolationSession.Preview.IsoSessionFeature
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
enum __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIsoSessionFeature
{
    IsoSessionFeature_Unknown = 0,
    IsoSessionFeature_LocalAgentUser = 1,
    IsoSessionFeature_EnterpriseAgentUser = 2,
    IsoSessionFeature_AppScopedRegistration = 3,
    IsoSessionFeature_DeducedEnterpriseAgentUser = 4,
};
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionError
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionError
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionError[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionError";
typedef struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError* This);
    ULONG (STDMETHODCALLTYPE* Release)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* get_Code)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError* This,
        HRESULT* value);
    HRESULT (STDMETHODCALLTYPE* get_IsError)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError* This,
        boolean* value);
    HRESULT (STDMETHODCALLTYPE* get_Message)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError* This,
        HSTRING* value);
    HRESULT (STDMETHODCALLTYPE* get_Remediation)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError* This,
        HSTRING* value);

    END_INTERFACE
} __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorVtbl;

interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError
{
    CONST_VTBL struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_get_Code(This, value) \
    ((This)->lpVtbl->get_Code(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_get_IsError(This, value) \
    ((This)->lpVtbl->get_IsError(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_get_Message(This, value) \
    ((This)->lpVtbl->get_Message(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_get_Remediation(This, value) \
    ((This)->lpVtbl->get_Remediation(This, value))

#endif /* COBJMACROS */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionErrorPreview2
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionError
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionErrorPreview2[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionErrorPreview2";
typedef struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2Vtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2* This);
    ULONG (STDMETHODCALLTYPE* Release)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* get_Diagnostics)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2* This,
        HSTRING* value);
    HRESULT (STDMETHODCALLTYPE* get_FailingStage)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2* This,
        HSTRING* value);
    HRESULT (STDMETHODCALLTYPE* get_UnderlyingError)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2* This,
        HRESULT* value);

    END_INTERFACE
} __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2Vtbl;

interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2
{
    CONST_VTBL struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2Vtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_get_Diagnostics(This, value) \
    ((This)->lpVtbl->get_Diagnostics(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_get_FailingStage(This, value) \
    ((This)->lpVtbl->get_FailingStage(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_get_UnderlyingError(This, value) \
    ((This)->lpVtbl->get_UnderlyingError(This, value))

#endif /* COBJMACROS */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview2_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionErrorPreview3
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionError
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionErrorPreview3[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionErrorPreview3";
typedef struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3Vtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3* This);
    ULONG (STDMETHODCALLTYPE* Release)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* Format)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3* This,
        HSTRING* result);

    END_INTERFACE
} __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3Vtbl;

interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3
{
    CONST_VTBL struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3Vtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_Format(This, result) \
    ((This)->lpVtbl->Format(This, result))

#endif /* COBJMACROS */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionErrorPreview3_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionOps
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionOps
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionOps[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionOps";
typedef struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps* This);
    ULONG (STDMETHODCALLTYPE* Release)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* get_BehaviorVersion)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps* This,
        INT32* value);
    HRESULT (STDMETHODCALLTYPE* AddUserAsync)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps* This,
        HSTRING optEnterpriseAccountName,
        HSTRING optWamToken,
        __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult** operation);
    HRESULT (STDMETHODCALLTYPE* GetFeatureLevel)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps* This,
        enum __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIsoSessionFeature feature,
        INT32* result);
    HRESULT (STDMETHODCALLTYPE* RemoveUserAsync)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps* This,
        HSTRING agentUserName,
        __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult** operation);
    HRESULT (STDMETHODCALLTYPE* RunProcessWithOptionsAsync)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps* This,
        HSTRING agentUserName,
        HSTRING processPath,
        HSTRING arguments,
        __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* options,
        __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcessResult** operation);
    HRESULT (STDMETHODCALLTYPE* StartSessionAsync)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps* This,
        HSTRING agentUserName,
        HSTRING optWamToken,
        __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult** operation);
    HRESULT (STDMETHODCALLTYPE* StopSessionAsync)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps* This,
        HSTRING agentUserName,
        __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult** operation);

    END_INTERFACE
} __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsVtbl;

interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps
{
    CONST_VTBL struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_get_BehaviorVersion(This, value) \
    ((This)->lpVtbl->get_BehaviorVersion(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_AddUserAsync(This, optEnterpriseAccountName, optWamToken, operation) \
    ((This)->lpVtbl->AddUserAsync(This, optEnterpriseAccountName, optWamToken, operation))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_GetFeatureLevel(This, feature, result) \
    ((This)->lpVtbl->GetFeatureLevel(This, feature, result))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_RemoveUserAsync(This, agentUserName, operation) \
    ((This)->lpVtbl->RemoveUserAsync(This, agentUserName, operation))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_RunProcessWithOptionsAsync(This, agentUserName, processPath, arguments, options, operation) \
    ((This)->lpVtbl->RunProcessWithOptionsAsync(This, agentUserName, processPath, arguments, options, operation))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_StartSessionAsync(This, agentUserName, optWamToken, operation) \
    ((This)->lpVtbl->StartSessionAsync(This, agentUserName, optWamToken, operation))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_StopSessionAsync(This, agentUserName, operation) \
    ((This)->lpVtbl->StopSessionAsync(This, agentUserName, operation))

#endif /* COBJMACROS */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOps_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview2
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionOps
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionOpsPreview2[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview2";
typedef struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2Vtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2* This);
    ULONG (STDMETHODCALLTYPE* Release)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* AddUserAsync2)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2* This,
        HSTRING optAppId,
        HSTRING optEnterpriseAccountName,
        HSTRING optWamToken,
        __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult** operation);

    END_INTERFACE
} __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2Vtbl;

interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2
{
    CONST_VTBL struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2Vtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_AddUserAsync2(This, optAppId, optEnterpriseAccountName, optWamToken, operation) \
    ((This)->lpVtbl->AddUserAsync2(This, optAppId, optEnterpriseAccountName, optWamToken, operation))

#endif /* COBJMACROS */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview2_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview3
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionOps
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionOpsPreview3[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview3";
typedef struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3Vtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3* This);
    ULONG (STDMETHODCALLTYPE* Release)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* get_IsLocalAgentUserSupported)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3* This,
        boolean* value);
    HRESULT (STDMETHODCALLTYPE* get_IsEnterpriseAgentUserSupported)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3* This,
        boolean* value);
    HRESULT (STDMETHODCALLTYPE* get_IsAppScopedRegistrationSupported)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3* This,
        boolean* value);

    END_INTERFACE
} __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3Vtbl;

interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3
{
    CONST_VTBL struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3Vtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_get_IsLocalAgentUserSupported(This, value) \
    ((This)->lpVtbl->get_IsLocalAgentUserSupported(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_get_IsEnterpriseAgentUserSupported(This, value) \
    ((This)->lpVtbl->get_IsEnterpriseAgentUserSupported(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_get_IsAppScopedRegistrationSupported(This, value) \
    ((This)->lpVtbl->get_IsAppScopedRegistrationSupported(This, value))

#endif /* COBJMACROS */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview3_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview4
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionOps
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionOpsPreview4[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview4";
typedef struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4Vtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4* This);
    ULONG (STDMETHODCALLTYPE* Release)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* get_IsDeducedEnterpriseAgentUserSupported)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4* This,
        boolean* value);
    HRESULT (STDMETHODCALLTYPE* AddUserAsync3)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4* This,
        HSTRING optAppId,
        struct __x_ABI_CWindows_CUI_CWindowId parentWindowId,
        __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionUserResult** operation);
    HRESULT (STDMETHODCALLTYPE* StartSessionAsync2)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4* This,
        HSTRING agentUserName,
        struct __x_ABI_CWindows_CUI_CWindowId parentWindowId,
        __FIAsyncOperation_1_Windows__CAI__CIsolationSession__CPreview__CIsoSessionResult** operation);

    END_INTERFACE
} __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4Vtbl;

interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4
{
    CONST_VTBL struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4Vtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_get_IsDeducedEnterpriseAgentUserSupported(This, value) \
    ((This)->lpVtbl->get_IsDeducedEnterpriseAgentUserSupported(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_AddUserAsync3(This, optAppId, parentWindowId, operation) \
    ((This)->lpVtbl->AddUserAsync3(This, optAppId, parentWindowId, operation))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_StartSessionAsync2(This, agentUserName, parentWindowId, operation) \
    ((This)->lpVtbl->StartSessionAsync2(This, agentUserName, parentWindowId, operation))

#endif /* COBJMACROS */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionOpsPreview4_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionProcess
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionProcess
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionProcess[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionProcess";
typedef struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This);
    ULONG (STDMETHODCALLTYPE* Release)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* get_ErrorHandle)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This,
        UINT64* value);
    HRESULT (STDMETHODCALLTYPE* get_ExitCode)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This,
        INT32* value);
    HRESULT (STDMETHODCALLTYPE* get_InputHandle)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This,
        UINT64* value);
    HRESULT (STDMETHODCALLTYPE* get_OutputHandle)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This,
        UINT64* value);
    HRESULT (STDMETHODCALLTYPE* CloseStandardInput)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This);
    HRESULT (STDMETHODCALLTYPE* ResizeConsole)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This,
        UINT16 columns,
        UINT16 rows);
    HRESULT (STDMETHODCALLTYPE* SendCtrlClose)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This);
    HRESULT (STDMETHODCALLTYPE* Terminate)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This);
    HRESULT (STDMETHODCALLTYPE* WaitForExit)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess* This,
        UINT32 timeoutMs,
        INT32* result);

    END_INTERFACE
} __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessVtbl;

interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess
{
    CONST_VTBL struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_get_ErrorHandle(This, value) \
    ((This)->lpVtbl->get_ErrorHandle(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_get_ExitCode(This, value) \
    ((This)->lpVtbl->get_ExitCode(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_get_InputHandle(This, value) \
    ((This)->lpVtbl->get_InputHandle(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_get_OutputHandle(This, value) \
    ((This)->lpVtbl->get_OutputHandle(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_CloseStandardInput(This) \
    ((This)->lpVtbl->CloseStandardInput(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_ResizeConsole(This, columns, rows) \
    ((This)->lpVtbl->ResizeConsole(This, columns, rows))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_SendCtrlClose(This) \
    ((This)->lpVtbl->SendCtrlClose(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_Terminate(This) \
    ((This)->lpVtbl->Terminate(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_WaitForExit(This, timeoutMs, result) \
    ((This)->lpVtbl->WaitForExit(This, timeoutMs, result))

#endif /* COBJMACROS */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionProcessOptions
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionProcessOptions
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionProcessOptions[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionProcessOptions";
typedef struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptionsVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This);
    ULONG (STDMETHODCALLTYPE* Release)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* get_Environment)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        __FIMap_2_HSTRING_HSTRING** value);
    HRESULT (STDMETHODCALLTYPE* get_InteractiveConsole)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        boolean* value);
    HRESULT (STDMETHODCALLTYPE* put_InteractiveConsole)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        boolean value);
    HRESULT (STDMETHODCALLTYPE* get_RedirectStandardError)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        boolean* value);
    HRESULT (STDMETHODCALLTYPE* put_RedirectStandardError)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        boolean value);
    HRESULT (STDMETHODCALLTYPE* get_RedirectStandardInput)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        boolean* value);
    HRESULT (STDMETHODCALLTYPE* put_RedirectStandardInput)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        boolean value);
    HRESULT (STDMETHODCALLTYPE* get_RedirectStandardOutput)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        boolean* value);
    HRESULT (STDMETHODCALLTYPE* put_RedirectStandardOutput)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        boolean value);
    HRESULT (STDMETHODCALLTYPE* get_TimeoutMilliseconds)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        UINT32* value);
    HRESULT (STDMETHODCALLTYPE* put_TimeoutMilliseconds)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        UINT32 value);
    HRESULT (STDMETHODCALLTYPE* get_WorkingDirectory)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        HSTRING* value);
    HRESULT (STDMETHODCALLTYPE* put_WorkingDirectory)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions* This,
        HSTRING value);

    END_INTERFACE
} __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptionsVtbl;

interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions
{
    CONST_VTBL struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptionsVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_get_Environment(This, value) \
    ((This)->lpVtbl->get_Environment(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_get_InteractiveConsole(This, value) \
    ((This)->lpVtbl->get_InteractiveConsole(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_put_InteractiveConsole(This, value) \
    ((This)->lpVtbl->put_InteractiveConsole(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_get_RedirectStandardError(This, value) \
    ((This)->lpVtbl->get_RedirectStandardError(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_put_RedirectStandardError(This, value) \
    ((This)->lpVtbl->put_RedirectStandardError(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_get_RedirectStandardInput(This, value) \
    ((This)->lpVtbl->get_RedirectStandardInput(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_put_RedirectStandardInput(This, value) \
    ((This)->lpVtbl->put_RedirectStandardInput(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_get_RedirectStandardOutput(This, value) \
    ((This)->lpVtbl->get_RedirectStandardOutput(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_put_RedirectStandardOutput(This, value) \
    ((This)->lpVtbl->put_RedirectStandardOutput(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_get_TimeoutMilliseconds(This, value) \
    ((This)->lpVtbl->get_TimeoutMilliseconds(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_put_TimeoutMilliseconds(This, value) \
    ((This)->lpVtbl->put_TimeoutMilliseconds(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_get_WorkingDirectory(This, value) \
    ((This)->lpVtbl->get_WorkingDirectory(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_put_WorkingDirectory(This, value) \
    ((This)->lpVtbl->put_WorkingDirectory(This, value))

#endif /* COBJMACROS */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessOptions_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionProcessPreview2
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionProcess
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionProcessPreview2[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionProcessPreview2";
typedef struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2Vtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2* This);
    ULONG (STDMETHODCALLTYPE* Release)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* get_IsRunning)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2* This,
        boolean* value);
    HRESULT (STDMETHODCALLTYPE* add_Exited)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2* This,
        __FITypedEventHandler_2_Windows__CAI__CIsolationSession__CPreview__CIsoSessionProcess_IInspectable* handler,
        EventRegistrationToken* token);
    HRESULT (STDMETHODCALLTYPE* remove_Exited)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2* This,
        EventRegistrationToken token);

    END_INTERFACE
} __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2Vtbl;

interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2
{
    CONST_VTBL struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2Vtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_get_IsRunning(This, value) \
    ((This)->lpVtbl->get_IsRunning(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_add_Exited(This, handler, token) \
    ((This)->lpVtbl->add_Exited(This, handler, token))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_remove_Exited(This, token) \
    ((This)->lpVtbl->remove_Exited(This, token))

#endif /* COBJMACROS */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessPreview2_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionProcessResult
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionProcessResult
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionProcessResult[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionProcessResult";
typedef struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResultVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult* This);
    ULONG (STDMETHODCALLTYPE* Release)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* get_Error)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult* This,
        __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError** value);
    HRESULT (STDMETHODCALLTYPE* get_Process)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult* This,
        __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcess** value);

    END_INTERFACE
} __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResultVtbl;

interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult
{
    CONST_VTBL struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResultVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_get_Error(This, value) \
    ((This)->lpVtbl->get_Error(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_get_Process(This, value) \
    ((This)->lpVtbl->get_Process(This, value))

#endif /* COBJMACROS */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionProcessResult_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionResult
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionResult
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionResult[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionResult";
typedef struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResultVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult* This);
    ULONG (STDMETHODCALLTYPE* Release)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* get_Error)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult* This,
        __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError** value);

    END_INTERFACE
} __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResultVtbl;

interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult
{
    CONST_VTBL struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResultVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_get_Error(This, value) \
    ((This)->lpVtbl->get_Error(This, value))

#endif /* COBJMACROS */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionResult_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Interface Windows.AI.IsolationSession.Preview.IIsoSessionUserResult
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Interface is a part of the implementation of type Windows.AI.IsolationSession.Preview.IsoSessionUserResult
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#if !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_INTERFACE_DEFINED__)
#define ____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_INTERFACE_DEFINED__
extern const __declspec(selectany) _Null_terminated_ WCHAR InterfaceName_Windows_AI_IsolationSession_Preview_IIsoSessionUserResult[] = L"Windows.AI.IsolationSession.Preview.IIsoSessionUserResult";
typedef struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResultVtbl
{
    BEGIN_INTERFACE

    HRESULT (STDMETHODCALLTYPE* QueryInterface)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult* This,
        REFIID riid,
        void** ppvObject);
    ULONG (STDMETHODCALLTYPE* AddRef)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult* This);
    ULONG (STDMETHODCALLTYPE* Release)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult* This);
    HRESULT (STDMETHODCALLTYPE* GetIids)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult* This,
        ULONG* iidCount,
        IID** iids);
    HRESULT (STDMETHODCALLTYPE* GetRuntimeClassName)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult* This,
        HSTRING* className);
    HRESULT (STDMETHODCALLTYPE* GetTrustLevel)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult* This,
        TrustLevel* trustLevel);
    HRESULT (STDMETHODCALLTYPE* get_AgentUserName)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult* This,
        HSTRING* value);
    HRESULT (STDMETHODCALLTYPE* get_AgentUserSid)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult* This,
        HSTRING* value);
    HRESULT (STDMETHODCALLTYPE* get_EphemeralWorkspacePath)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult* This,
        HSTRING* value);
    HRESULT (STDMETHODCALLTYPE* get_Error)(__x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult* This,
        __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionError** value);

    END_INTERFACE
} __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResultVtbl;

interface __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult
{
    CONST_VTBL struct __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResultVtbl* lpVtbl;
};

#ifdef COBJMACROS

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_QueryInterface(This, riid, ppvObject) \
    ((This)->lpVtbl->QueryInterface(This, riid, ppvObject))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_AddRef(This) \
    ((This)->lpVtbl->AddRef(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_Release(This) \
    ((This)->lpVtbl->Release(This))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_GetIids(This, iidCount, iids) \
    ((This)->lpVtbl->GetIids(This, iidCount, iids))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_GetRuntimeClassName(This, className) \
    ((This)->lpVtbl->GetRuntimeClassName(This, className))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_GetTrustLevel(This, trustLevel) \
    ((This)->lpVtbl->GetTrustLevel(This, trustLevel))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_get_AgentUserName(This, value) \
    ((This)->lpVtbl->get_AgentUserName(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_get_AgentUserSid(This, value) \
    ((This)->lpVtbl->get_AgentUserSid(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_get_EphemeralWorkspacePath(This, value) \
    ((This)->lpVtbl->get_EphemeralWorkspacePath(This, value))

#define __x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_get_Error(This, value) \
    ((This)->lpVtbl->get_Error(This, value))

#endif /* COBJMACROS */

EXTERN_C const IID IID___x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult;
#endif /* !defined(____x_ABI_CWindows_CAI_CIsolationSession_CPreview_CIIsoSessionUserResult_INTERFACE_DEFINED__) */
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Class Windows.AI.IsolationSession.Preview.IsoSessionError
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * RuntimeClass can be activated.
 *   Type can be activated via RoActivateInstance starting with version 19.0 of the Windows.Foundation.UniversalApiContract API contract
 *
 * Class implements the following interfaces:
 *    Windows.AI.IsolationSession.Preview.IIsoSessionError ** Default Interface **
 *    Windows.AI.IsolationSession.Preview.IIsoSessionErrorPreview2
 *    Windows.AI.IsolationSession.Preview.IIsoSessionErrorPreview3
 *
 * Class Threading Model:  Both Single and Multi Threaded Apartment
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#ifndef RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionError_DEFINED
#define RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionError_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_Windows_AI_IsolationSession_Preview_IsoSessionError[] = L"Windows.AI.IsolationSession.Preview.IsoSessionError";
#endif
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Class Windows.AI.IsolationSession.Preview.IsoSessionOps
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * RuntimeClass can be activated.
 *   Type can be activated via RoActivateInstance starting with version 19.0 of the Windows.Foundation.UniversalApiContract API contract
 *
 * Class implements the following interfaces:
 *    Windows.AI.IsolationSession.Preview.IIsoSessionOps ** Default Interface **
 *    Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview2
 *    Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview3
 *    Windows.AI.IsolationSession.Preview.IIsoSessionOpsPreview4
 *
 * Class Threading Model:  Both Single and Multi Threaded Apartment
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#ifndef RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionOps_DEFINED
#define RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionOps_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_Windows_AI_IsolationSession_Preview_IsoSessionOps[] = L"Windows.AI.IsolationSession.Preview.IsoSessionOps";
#endif
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Class Windows.AI.IsolationSession.Preview.IsoSessionProcess
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Class implements the following interfaces:
 *    Windows.AI.IsolationSession.Preview.IIsoSessionProcess ** Default Interface **
 *    Windows.AI.IsolationSession.Preview.IIsoSessionProcessPreview2
 *    Windows.Foundation.IClosable
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#ifndef RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionProcess_DEFINED
#define RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionProcess_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_Windows_AI_IsolationSession_Preview_IsoSessionProcess[] = L"Windows.AI.IsolationSession.Preview.IsoSessionProcess";
#endif
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Class Windows.AI.IsolationSession.Preview.IsoSessionProcessOptions
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * RuntimeClass can be activated.
 *   Type can be activated via RoActivateInstance starting with version 19.0 of the Windows.Foundation.UniversalApiContract API contract
 *
 * Class implements the following interfaces:
 *    Windows.AI.IsolationSession.Preview.IIsoSessionProcessOptions ** Default Interface **
 *
 * Class Threading Model:  Both Single and Multi Threaded Apartment
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#ifndef RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionProcessOptions_DEFINED
#define RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionProcessOptions_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_Windows_AI_IsolationSession_Preview_IsoSessionProcessOptions[] = L"Windows.AI.IsolationSession.Preview.IsoSessionProcessOptions";
#endif
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Class Windows.AI.IsolationSession.Preview.IsoSessionProcessResult
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Class implements the following interfaces:
 *    Windows.AI.IsolationSession.Preview.IIsoSessionProcessResult ** Default Interface **
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#ifndef RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionProcessResult_DEFINED
#define RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionProcessResult_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_Windows_AI_IsolationSession_Preview_IsoSessionProcessResult[] = L"Windows.AI.IsolationSession.Preview.IsoSessionProcessResult";
#endif
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Class Windows.AI.IsolationSession.Preview.IsoSessionResult
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Class implements the following interfaces:
 *    Windows.AI.IsolationSession.Preview.IIsoSessionResult ** Default Interface **
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#ifndef RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionResult_DEFINED
#define RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionResult_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_Windows_AI_IsolationSession_Preview_IsoSessionResult[] = L"Windows.AI.IsolationSession.Preview.IsoSessionResult";
#endif
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

/*
 *
 * Class Windows.AI.IsolationSession.Preview.IsoSessionUserResult
 *
 * Introduced to Windows.Foundation.UniversalApiContract in version 19.0
 *
 * Type is for evaluation purposes and is subject to change or removal in future updates.
 *
 * Class implements the following interfaces:
 *    Windows.AI.IsolationSession.Preview.IIsoSessionUserResult ** Default Interface **
 *
 * Class Marshaling Behavior:  Agile - Class is agile
 *
 */
#if defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)
#if WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#ifndef RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionUserResult_DEFINED
#define RUNTIMECLASS_Windows_AI_IsolationSession_Preview_IsoSessionUserResult_DEFINED
extern const __declspec(selectany) _Null_terminated_ WCHAR RuntimeClass_Windows_AI_IsolationSession_Preview_IsoSessionUserResult[] = L"Windows.AI.IsolationSession.Preview.IsoSessionUserResult";
#endif
#endif // WINDOWS_FOUNDATION_UNIVERSALAPICONTRACT_VERSION >= 0x130000
#endif // defined(ENABLE_WINRT_EXPERIMENTAL_TYPES)

#endif // defined(__cplusplus)
#pragma pop_macro("MIDL_CONST_ID")
// Restore the original value of the 'DEPRECATED' macro
#pragma pop_macro("DEPRECATED")

#ifdef __clang__
#pragma clang diagnostic pop // deprecated-declarations
#else
#pragma warning(pop)
#endif
#endif // __windows2Eai2Eisolationsession2Epreview_p_h__

#endif // __windows2Eai2Eisolationsession2Epreview_h__
