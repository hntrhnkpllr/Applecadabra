/* Applecadabra user/kernel interface — original design.
   The tray apps talk to the filter driver through a raw PDO device
   interface. IOCTL codes and layouts below are Applecadabra's own. */
#pragma once

#include <initguid.h>

// {A91E4C10-3F2B-4D6A-9C1E-7B5A2D8F0E31} — Applecadabra raw interface
DEFINE_GUID(GUID_APPLECADABRA_RAW_INTERFACE,
    0xa91e4c10, 0x3f2b, 0x4d6a, 0x9c, 0x1e, 0x7b, 0x5a, 0x2d, 0x8f, 0x0e, 0x31);

#define APPLECADABRA_DEVICE_TYPE 0x9A31

#define IOCTL_APPLECADABRA_GET_INFO \
    CTL_CODE(APPLECADABRA_DEVICE_TYPE, 0x800, METHOD_BUFFERED, FILE_READ_ACCESS)
#define IOCTL_APPLECADABRA_SET_SETTINGS \
    CTL_CODE(APPLECADABRA_DEVICE_TYPE, 0x801, METHOD_BUFFERED, FILE_WRITE_ACCESS)
#define IOCTL_APPLECADABRA_GET_BATTERY \
    CTL_CODE(APPLECADABRA_DEVICE_TYPE, 0x802, METHOD_BUFFERED, FILE_READ_ACCESS)
#define IOCTL_APPLECADABRA_READ_TOUCH \
    CTL_CODE(APPLECADABRA_DEVICE_TYPE, 0x803, METHOD_OUT_DIRECT, FILE_READ_ACCESS)

typedef struct _APPLECADABRA_DEVICE_INFO {
    USHORT VendorId;          // 0x05AC
    USHORT ProductId;
    UCHAR  Family;            // 0 mouse, 1 trackpad, 2 keyboard
    UCHAR  Transport;         // 0 bluetooth, 1 usb
    WCHAR  Serial[32];
} APPLECADABRA_DEVICE_INFO;

typedef struct _APPLECADABRA_BATTERY {
    UCHAR  Percent;           // 0..100, 0xFF = unknown
    UCHAR  Charging;          // 0/1
    USHORT VoltageMillivolts; // 0 = unknown
} APPLECADABRA_BATTERY;

/* One normalised touch frame streamed to user mode, where gesture
   recognition lives (Applecadabra.Core). Coordinates 0..65535. */
#define APPLECADABRA_MAX_TOUCHES 5
typedef struct _APPLECADABRA_TOUCH {
    USHORT X, Y;
    UCHAR  Id;
    UCHAR  Down;
} APPLECADABRA_TOUCH;

typedef struct _APPLECADABRA_TOUCH_FRAME {
    ULONGLONG Timestamp100ns;
    UCHAR     TouchCount;
    UCHAR     Buttons;        // physical click bits
    APPLECADABRA_TOUCH Touches[APPLECADABRA_MAX_TOUCHES];
} APPLECADABRA_TOUCH_FRAME;

/* Settings blob pushed down by the tray app. Layout is versioned;
   fields mirror Applecadabra.Core.DeviceSettings. */
typedef struct _APPLECADABRA_SETTINGS {
    ULONG Version;            // = 1
    UCHAR ButtonCount;
    UCHAR SwapPrimarySecondary;
    UCHAR LeftHanded;
    UCHAR SmoothScrolling;
    UCHAR InverseVertical;
    UCHAR InverseHorizontal;
    USHORT PrimarySplitPermille;
    USHORT MiddleSplitPermille;
} APPLECADABRA_SETTINGS;
