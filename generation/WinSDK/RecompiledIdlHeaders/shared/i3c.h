// Copyright (c) Microsoft Corporation.  All rights reserved.

#pragma once

#ifdef __cplusplus
extern "C" {
#endif

#if (NTDDI_VERSION >= NTDDI_WIN11_GE)

#define I3C_DEVICE_CLASS_NAME L"I3C"

// String representation of GUID_DEVCLASS_I3C
// {13cfe1b1-6b17-424c-ac3f-16ace8733898}
#define I3C_DEVICE_CLASS_GUID (0x13cfe1b1, 0x6b17, 0x424c, 0xac, 0x3f, 0x16, 0xac, 0xe8, 0x73, 0x38, 0x98)

// DeviceNode property indicating the Target's ProvisionedId.
// DEVPROP Type: DEVPROP_TYPE_UINT64
// Property category: {13c53098-9f8e-4f6d-b2b5-ab853abf7cf9}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_Target_ProvisionedId, 0x13c53098, 0x9f8e, 0x4f6d, 0xb2, 0xb5, 0xab, 0x85, 0x3a, 0xbf, 0x7c, 0xf9, 0x02);

// DeviceNode property indicating the Target's VendorPartId.
// DEVPROP Type: DEVPROP_TYPE_UINT32
// Property category: {13c53098-9f8e-4f6d-b2b5-ab853abf7cf9}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_Target_VendorPartId, 0x13c53098, 0x9f8e, 0x4f6d, 0xb2, 0xb5, 0xab, 0x85, 0x3a, 0xbf, 0x7c, 0xf9, 0x03);

// DeviceNode property indicating the Target's VendorInstanceId.
// DEVPROP Type: DEVPROP_TYPE_UINT32
// Property category: {13c53098-9f8e-4f6d-b2b5-ab853abf7cf9}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_Target_VendorInstanceId, 0x13c53098, 0x9f8e, 0x4f6d, 0xb2, 0xb5, 0xab, 0x85, 0x3a, 0xbf, 0x7c, 0xf9, 0x04);

// DeviceNode property indicating the Target's VendorAdditional.
// DEVPROP Type: DEVPROP_TYPE_UINT32
// Property category: {13c53098-9f8e-4f6d-b2b5-ab853abf7cf9}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_Target_VendorAdditional, 0x13c53098, 0x9f8e, 0x4f6d, 0xb2, 0xb5, 0xab, 0x85, 0x3a, 0xbf, 0x7c, 0xf9, 0x05);

// DeviceNode property indicating the Target's RandomValue.
// DEVPROP Type: DEVPROP_TYPE_UINT32
// Property category: {13c53098-9f8e-4f6d-b2b5-ab853abf7cf9}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_Target_RandomValue, 0x13c53098, 0x9f8e, 0x4f6d, 0xb2, 0xb5, 0xab, 0x85, 0x3a, 0xbf, 0x7c, 0xf9, 0x06);

// DeviceNode property indicating the Target's ManufacturerId.
// DEVPROP Type: DEVPROP_TYPE_UINT32
// Property category: {13c53098-9f8e-4f6d-b2b5-ab853abf7cf9}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_Target_ManufacturerId, 0x13c53098, 0x9f8e, 0x4f6d, 0xb2, 0xb5, 0xab, 0x85, 0x3a, 0xbf, 0x7c, 0xf9, 0x07);

// DeviceNode property indicating the Target's Device Characteristic Register.
// DEVPROP Type: DEVPROP_TYPE_UINT32
// Property category: {13c53098-9f8e-4f6d-b2b5-ab853abf7cf9}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_Target_DCR, 0x13c53098, 0x9f8e, 0x4f6d, 0xb2, 0xb5, 0xab, 0x85, 0x3a, 0xbf, 0x7c, 0xf9, 0x08);

// DeviceNode property indicating the Target's Bus Characteristic Register.
// DEVPROP Type: DEVPROP_TYPE_UINT32
// Property category: {13c53098-9f8e-4f6d-b2b5-ab853abf7cf9}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_Target_BCR, 0x13c53098, 0x9f8e, 0x4f6d, 0xb2, 0xb5, 0xab, 0x85, 0x3a, 0xbf, 0x7c, 0xf9, 0x09);

// DeviceNode property indicating the HostController-Instance Index the Target is connected to.
// DEVPROP Type: DEVPROP_TYPE_INT32
// Property category: {13c53098-9f8e-4f6d-b2b5-ab853abf7cf9}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_Target_HostControllerInstance_Index, 0x13c53098, 0x9f8e, 0x4f6d, 0xb2, 0xb5, 0xab, 0x85, 0x3a, 0xbf, 0x7c, 0xf9, 0x0A);

// DeviceNode property indicating whether the Target and HostController-Instance combination can service HDR transfers.
// DEVPROP Type: DEVPROP_TYPE_BOOLEAN
// Property category: {13c53098-9f8e-4f6d-b2b5-ab853abf7cf9}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_Target_Is_HDR_Supported, 0x13c53098, 0x9f8e, 0x4f6d, 0xb2, 0xb5, 0xab, 0x85, 0x3a, 0xbf, 0x7c, 0xf9, 0x0B);

// DeviceNode property indicating the Target's current I3C DynamicAddress.
// Note: This address is NOT static and may change at any time (e.g. if the Target rejoins the bus).
// DEVPROP Type: DEVPROP_TYPE_BYTE
// Property category: {13c53098-9f8e-4f6d-b2b5-ab853abf7cf9}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_Target_DynamicAddress, 0x13c53098, 0x9f8e, 0x4f6d, 0xb2, 0xb5, 0xab, 0x85, 0x3a, 0xbf, 0x7c, 0xf9, 0x0C);

// DeviceNode property indicating the Target's I2C Address from DisCo static data (if present).
// DEVPROP Type: DEVPROP_TYPE_BYTE
// Property category: {13c53098-9f8e-4f6d-b2b5-ab853abf7cf9}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_Target_StaticAddress, 0x13c53098, 0x9f8e, 0x4f6d, 0xb2, 0xb5, 0xab, 0x85, 0x3a, 0xbf, 0x7c, 0xf9, 0x0D);

// DeviceNode property indicating whether the Target+HostController-Instance supports CCCs with Defining-Bytes.
// Note: Does NOT imply a Target supports any particular CCC Defining-Byte.
// DEVPROP Type: DEVPROP_TYPE_BOOLEAN
// Property category: {13c53098-9f8e-4f6d-b2b5-ab853abf7cf9}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_Target_Is_CCC_Defining_Byte_Supported, 0x13c53098, 0x9f8e, 0x4f6d, 0xb2, 0xb5, 0xab, 0x85, 0x3a, 0xbf, 0x7c, 0xf9, 0x0E);

// DeviceNode property indicating whether the Target has an ACPI reset method implemented.
// DEVPROP Type: DEVPROP_TYPE_BOOLEAN
// Property category: {13c53098-9f8e-4f6d-b2b5-ab853abf7cf9}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_Target_Is_ACPI_Reset_Supported, 0x13c53098, 0x9f8e, 0x4f6d, 0xb2, 0xb5, 0xab, 0x85, 0x3a, 0xbf, 0x7c, 0xf9, 0x0F);

// DeviceNode property indicating the HostController-Device's operation mode.
// All HostController-Instances on the HostController-Device must use the same operation mode.
// The value is an I3cOperationMode (see I3CSpec.h): Dma = 0, Pio = 1.
// DEVPROP Type: DEVPROP_TYPE_BYTE
// Property category: {13c80a48-a0fc-4c73-ba5c-f70dd11e86e7}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_HostControllerDevice_Operation_Mode, 0x13c80a48, 0xa0fc, 0x4c73, 0xba, 0x5c, 0xf7, 0x0d, 0xd1, 0x1e, 0x86, 0xe7, 0x02);

// DeviceNode property indicating the HostController-Device's MIPI I3C HCI Version.
// All HostController-Instances on the HostController-Device must have the same HCI Version.
// The value is the raw HCI version register (I3C_BASE_HCI_VERSION_OFFSET) value (e.g. 0x00000110 for version 1.1).
// DEVPROP Type: DEVPROP_TYPE_UINT32
// Property category: {13c80a48-a0fc-4c73-ba5c-f70dd11e86e7}
DEFINE_DEVPROPKEY(DEVPKEY_I3C_HostControllerDevice_MIPI_I3C_HCI_Version, 0x13c80a48, 0xa0fc, 0x4c73, 0xba, 0x5c, 0xf7, 0x0d, 0xd1, 0x1e, 0x86, 0xe7, 0x03);

#endif // NTDDI_VERSION >= NTDDI_WIN11_GE

#ifdef __cplusplus
}
#endif