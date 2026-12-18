/* Applecadabra KMDF lower-filter driver skeleton (shared by the mouse,
   trackpad and keyboard packages; family selected by APPLECADABRA_FAMILY).
   Clean-room original code.

   Role: sit below the inbox HID function driver (hidbth/hidusb), observe
   raw HID reports, expose touch frames + battery + settings to the tray
   app through a raw PDO device interface, and let standard HID input
   flow upward unchanged until user mode synthesises replacements.

   UNKNOWN / TODO(hardware): Apple multi-touch HID report formats differ
   per model generation and were not observable from the reference spec.
   ParseReport() below is the seam where formats derived from hardware
   captures or public documentation must be implemented. Do not ship
   guessed report layouts. */
#include <ntddk.h>
#include <wdf.h>
#include <hidport.h>
#include <hidclass.h>
#ifndef IOCTL_INTERNAL_HID_READ_REPORT
#define IOCTL_INTERNAL_HID_READ_REPORT CTL_CODE(FILE_DEVICE_KEYBOARD, 0x0001, METHOD_NEITHER, FILE_ANY_ACCESS)
#endif
#include "ApplecadabraIoctl.h"

#ifndef APPLECADABRA_FAMILY
#define APPLECADABRA_FAMILY 0 /* 0 mouse, 1 trackpad, 2 keyboard */
#endif

typedef struct _DEVICE_CONTEXT {
    WDFDEVICE Device;
    APPLECADABRA_SETTINGS Settings;
    APPLECADABRA_BATTERY Battery;
    APPLECADABRA_TOUCH_FRAME LastFrame;
    WDFQUEUE TouchQueue; /* pending READ_TOUCH requests */
} DEVICE_CONTEXT;
WDF_DECLARE_CONTEXT_TYPE_WITH_NAME(DEVICE_CONTEXT, GetDeviceContext)

EVT_WDF_DRIVER_DEVICE_ADD ApplecadabraEvtDeviceAdd;
EVT_WDF_IO_QUEUE_IO_DEVICE_CONTROL ApplecadabraEvtIoDeviceControl;
EVT_WDF_IO_QUEUE_IO_INTERNAL_DEVICE_CONTROL ApplecadabraEvtIoInternalDeviceControl;

static VOID ParseReport(DEVICE_CONTEXT* ctx, PUCHAR report, ULONG length)
{
    UNREFERENCED_PARAMETER(ctx);
    UNREFERENCED_PARAMETER(report);
    UNREFERENCED_PARAMETER(length);
    /* TODO(hardware): decode per-model multi-touch / battery / fn-key
       reports into ctx->LastFrame and ctx->Battery, then complete any
       pending READ_TOUCH request. Formats UNKNOWN — derive from
       captures on real devices (see docs/UNKNOWNS.md). */
}

NTSTATUS DriverEntry(PDRIVER_OBJECT driverObject, PUNICODE_STRING registryPath)
{
    WDF_DRIVER_CONFIG config;
    WDF_DRIVER_CONFIG_INIT(&config, ApplecadabraEvtDeviceAdd);
    config.DriverInitFlags |= WdfDriverInitNonPnpDriver;
    return WdfDriverCreate(driverObject, registryPath, WDF_NO_OBJECT_ATTRIBUTES,
                           &config, WDF_NO_HANDLE);
}

NTSTATUS ApplecadabraEvtDeviceAdd(WDFDRIVER driver, PWDFDEVICE_INIT deviceInit)
{
    UNREFERENCED_PARAMETER(driver);
    WdfFdoInitSetFilter(deviceInit);

    WDF_OBJECT_ATTRIBUTES attributes;
    WDF_OBJECT_ATTRIBUTES_INIT_CONTEXT_TYPE(&attributes, DEVICE_CONTEXT);
    WDFDEVICE device;
    NTSTATUS status = WdfDeviceCreate(&deviceInit, &attributes, &device);
    if (!NT_SUCCESS(status)) return status;

    DEVICE_CONTEXT* ctx = GetDeviceContext(device);
    ctx->Device = device;
    ctx->Battery.Percent = 0xFF;
    ctx->Settings.Version = 1;

    /* Raw PDO interface so the unelevated tray app can reach us.
       SDDL: SYSTEM full; administrators/everyone read-write. */
    status = WdfDeviceCreateDeviceInterface(device,
                 &GUID_APPLECADABRA_RAW_INTERFACE, NULL);
    if (!NT_SUCCESS(status)) return status;

    WDF_IO_QUEUE_CONFIG queueConfig;
    WDF_IO_QUEUE_CONFIG_INIT_DEFAULT_QUEUE(&queueConfig, WdfIoQueueDispatchParallel);
    queueConfig.EvtIoDeviceControl = ApplecadabraEvtIoDeviceControl;
    queueConfig.EvtIoInternalDeviceControl = ApplecadabraEvtIoInternalDeviceControl;
    WDFQUEUE queue;
    status = WdfIoQueueCreate(device, &queueConfig, WDF_NO_OBJECT_ATTRIBUTES, &queue);
    if (!NT_SUCCESS(status)) return status;

    WDF_IO_QUEUE_CONFIG_INIT(&queueConfig, WdfIoQueueDispatchManual);
    return WdfIoQueueCreate(device, &queueConfig, WDF_NO_OBJECT_ATTRIBUTES,
                            &ctx->TouchQueue);
}

VOID ApplecadabraEvtIoInternalDeviceControl(WDFQUEUE queue, WDFREQUEST request,
                                           size_t outputBufferLength,
                                           size_t inputBufferLength,
                                           ULONG ioControlCode)
{
    UNREFERENCED_PARAMETER(outputBufferLength);
    UNREFERENCED_PARAMETER(inputBufferLength);
    DEVICE_CONTEXT* ctx = GetDeviceContext(WdfIoQueueGetDevice(queue));

    if (ioControlCode == IOCTL_INTERNAL_HID_READ_REPORT) {
        /* Forward down the stack; on completion, peek at the report.
           Completion routine wiring TODO(hardware) alongside ParseReport. */
        WDF_REQUEST_SEND_OPTIONS options;
        WDF_REQUEST_SEND_OPTIONS_INIT(&options, WDF_REQUEST_SEND_OPTION_SEND_AND_FORGET);
        WdfRequestFormatRequestUsingCurrentType(request);
        if (!WdfRequestSend(request,
                WdfDeviceGetIoTarget(WdfIoQueueGetDevice(queue)), &options)) {
            WdfRequestComplete(request, WdfRequestGetStatus(request));
        }
        UNREFERENCED_PARAMETER(ctx);
        return;
    }
    WdfRequestComplete(request, STATUS_INVALID_DEVICE_REQUEST);
}

VOID ApplecadabraEvtIoDeviceControl(WDFQUEUE queue, WDFREQUEST request,
                                    size_t outputBufferLength,
                                    size_t inputBufferLength,
                                    ULONG ioControlCode)
{
    DEVICE_CONTEXT* ctx = GetDeviceContext(WdfIoQueueGetDevice(queue));
    NTSTATUS status = STATUS_INVALID_DEVICE_REQUEST;
    size_t bytes = 0;

    switch (ioControlCode) {
    case IOCTL_APPLECADABRA_GET_BATTERY: {
        PVOID buffer;
        status = WdfRequestRetrieveOutputBuffer(request,
                     sizeof(APPLECADABRA_BATTERY), &buffer, NULL);
        if (NT_SUCCESS(status)) {
            RtlCopyMemory(buffer, &ctx->Battery, sizeof(ctx->Battery));
            bytes = sizeof(ctx->Battery);
        }
        break;
    }
    case IOCTL_APPLECADABRA_SET_SETTINGS: {
        PVOID buffer;
        status = WdfRequestRetrieveInputBuffer(request,
                     sizeof(APPLECADABRA_SETTINGS), &buffer, NULL);
        if (NT_SUCCESS(status)) {
            RtlCopyMemory(&ctx->Settings, buffer, sizeof(ctx->Settings));
        }
        break;
    }
    case IOCTL_APPLECADABRA_READ_TOUCH:
        /* Park until ParseReport produces a frame. */
        status = WdfRequestForwardToIoQueue(request, ctx->TouchQueue);
        if (NT_SUCCESS(status)) return; /* completed later */
        break;
    default:
        break;
    }
    UNREFERENCED_PARAMETER(outputBufferLength);
    UNREFERENCED_PARAMETER(inputBufferLength);
    WdfRequestCompleteWithInformation(request, status, bytes);
}
