namespace Applecadabra.Core;

public enum DeviceFamily { Mouse, Trackpad, Keyboard }
public enum Transport { Bluetooth, Usb }

/// <summary>One supported Apple input device model. IDs are factual hardware
/// identifiers (Apple vendor id 0x05AC) needed for driver matching.</summary>
public sealed record DeviceModel(
    DeviceFamily Family,
    string Name,
    int Generation,
    bool Rechargeable,
    IReadOnlyList<ushort> BluetoothPids,
    ushort? UsbPid,
    IReadOnlyList<int> UsbAuxInterfaces,
    bool HasNumericKeypad = false,
    bool HasTouchId = false);

public static class DeviceCatalog
{
    public const ushort AppleVendorId = 0x05AC;
    /// <summary>Bluetooth HID service UUID used in BTHENUM hardware ids.</summary>
    public const string BluetoothHidServiceUuid = "00001124-0000-1000-8000-00805f9b34fb";

    public static IReadOnlyList<DeviceModel> All { get; } = new[]
    {
        // Magic Mouse
        new DeviceModel(DeviceFamily.Mouse, "Magic Mouse (2009, AA)", 2009, false,
            new ushort[]{0x030D,0x0310}, null, Array.Empty<int>()),
        new DeviceModel(DeviceFamily.Mouse, "Magic Mouse (2015, Lightning)", 2015, true,
            new ushort[]{0x0269}, 0x0269, new[]{0,2}),
        new DeviceModel(DeviceFamily.Mouse, "Magic Mouse (2024, USB-C)", 2024, true,
            new ushort[]{0x0323}, 0x0323, new[]{0}),
        // Magic Trackpad
        new DeviceModel(DeviceFamily.Trackpad, "Magic Trackpad (2011, AA)", 2011, false,
            new ushort[]{0x030E}, null, Array.Empty<int>()),
        new DeviceModel(DeviceFamily.Trackpad, "Magic Trackpad (2015, Lightning)", 2015, true,
            new ushort[]{0x0265}, 0x0265, new[]{0,2,3}),
        new DeviceModel(DeviceFamily.Trackpad, "Magic Trackpad (2024, USB-C)", 2024, true,
            new ushort[]{0x0324}, 0x0324, new[]{0,2,3}),
        // Keyboards
        new DeviceModel(DeviceFamily.Keyboard, "Apple Wireless Keyboard (AA)", 2009, false,
            new ushort[]{0x022C,0x022D,0x022E,0x0239,0x023A,0x023B,0x0255,0x0256,0x0257},
            null, Array.Empty<int>()),
        new DeviceModel(DeviceFamily.Keyboard, "Magic Keyboard (2015)", 2015, true,
            new ushort[]{0x0267}, 0x0267, new[]{0,2}),
        new DeviceModel(DeviceFamily.Keyboard, "Magic Keyboard with Numeric Keypad (2017)", 2017, true,
            new ushort[]{0x026C}, 0x026C, new[]{0}, HasNumericKeypad:true),
        new DeviceModel(DeviceFamily.Keyboard, "Magic Keyboard (2021)", 2021, true,
            new ushort[]{0x029C}, 0x029C, new[]{0}),
        new DeviceModel(DeviceFamily.Keyboard, "Magic Keyboard with Touch ID (2021)", 2021, true,
            new ushort[]{0x029A}, 0x029A, new[]{0,2}, HasTouchId:true),
        new DeviceModel(DeviceFamily.Keyboard, "Magic Keyboard with Touch ID and Numeric Keypad (2021)", 2021, true,
            new ushort[]{0x029F}, 0x029F, new[]{0,2}, HasNumericKeypad:true, HasTouchId:true),
        new DeviceModel(DeviceFamily.Keyboard, "Magic Keyboard (2024, USB-C)", 2024, true,
            new ushort[]{0x0320}, 0x0320, new[]{0}),
        new DeviceModel(DeviceFamily.Keyboard, "Magic Keyboard with Touch ID (2024, USB-C)", 2024, true,
            new ushort[]{0x0321}, 0x0321, new[]{0,2}, HasTouchId:true),
        new DeviceModel(DeviceFamily.Keyboard, "Magic Keyboard with Touch ID and Numeric Keypad (2024, USB-C)", 2024, true,
            new ushort[]{0x0322}, 0x0322, new[]{0,2},
            HasNumericKeypad:true, HasTouchId:true),
    };

    public static DeviceModel? FindByBluetoothPid(ushort pid) =>
        All.FirstOrDefault(m => m.BluetoothPids.Contains(pid));
    public static DeviceModel? FindByUsbPid(ushort pid) =>
        All.FirstOrDefault(m => m.UsbPid == pid);
    public static IEnumerable<DeviceModel> ForFamily(DeviceFamily f) =>
        All.Where(m => m.Family == f);

    /// <summary>Windows hardware id strings for INF generation / device matching.
    /// Bluetooth appears under both vendor-id sources (USB-IF 0x0205AC and
    /// Bluetooth-SIG 0x01004C) depending on generation.</summary>
    public static IEnumerable<string> HardwareIds(DeviceModel m)
    {
        foreach (var pid in m.BluetoothPids)
        {
            yield return $@"BTHENUM\{{{BluetoothHidServiceUuid}}}_VID&000205ac_PID&{pid:x4}";
            yield return $@"BTHENUM\{{{BluetoothHidServiceUuid}}}_VID&0001004c_PID&{pid:x4}";
        }
        if (m.UsbPid is ushort u)
        {
            yield return $@"USB\Vid_{AppleVendorId:x4}&Pid_{u:x4}&MI_01";
            foreach (var aux in m.UsbAuxInterfaces)
                yield return $@"USB\Vid_{AppleVendorId:x4}&Pid_{u:x4}&MI_{aux:d2}";
        }
    }
}
