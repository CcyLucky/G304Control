using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace G304Control
{
    public enum PowerMode
    {
        Endurance = 0,
        Performance = 1
    }

    public class G304State
    {
        public bool Connected { get; set; }
        public string DeviceName { get; set; }
        public string ProtocolVersion { get; set; }
        public string ConnectionNote { get; set; }

        // Battery & Voltage
        public int BatteryPercent { get; set; }
        public int? NextBatteryLevel { get; set; }
        public int? RawVoltageMv { get; set; }
        public bool HasRawVoltage { get; set; }
        public string BatteryStateText { get; set; }
        public string VoltageText { get; set; }
        public string VoltageDetailNote { get; set; }

        // Parameters
        public bool IsOnboardMode { get; set; }
        public int CurrentDpi { get; set; }
        public int DefaultDpi { get; set; }
        public int MinDpi { get; set; }
        public int MaxDpi { get; set; }
        public int DpiStep { get; set; }

        public int ReportRateHz { get; set; }
        public byte SupportedReportRateMask { get; set; }
        public PowerMode PowerMode { get; set; }

        // Onboard Profile Sector 1 (255 bytes)
        public byte[] RawSector1 { get; set; }
        public int[] ProfileDpiStages { get; set; } // 5 slots (0 = disabled)
        public int ProfileDefaultDpiIndex { get; set; }
        public int ProfileSwitchedDpiIndex { get; set; }
        public int ProfileReportRateHz { get; set; }
        public uint[] ProfileButtonCodes { get; set; } // 6 buttons, 4-byte big-endian codes
    }

    public class ButtonActionOption
    {
        public string Label { get; set; }
        public uint Code { get; set; }

        public ButtonActionOption(string label, uint code)
        {
            Label = label;
            Code = code;
        }

        public override string ToString()
        {
            return Label;
        }
    }

    public static class G304HidController
    {
        #region Win32 Interop

        [StructLayout(LayoutKind.Sequential)]
        struct SP_DEVICE_INTERFACE_DATA
        {
            public int cbSize;
            public Guid InterfaceClassGuid;
            public int Flags;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        struct SP_DEVICE_INTERFACE_DETAIL_DATA
        {
            public int cbSize;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 512)]
            public string DevicePath;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct HIDP_CAPS
        {
            public ushort Usage;
            public ushort UsagePage;
            public ushort InputReportByteLength;
            public ushort OutputReportByteLength;
            public ushort FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
            public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes;
            public ushort NumberInputButtonCaps;
            public ushort NumberInputValueCaps;
            public ushort NumberInputDataIndices;
            public ushort NumberOutputButtonCaps;
            public ushort NumberOutputValueCaps;
            public ushort NumberOutputDataIndices;
            public ushort NumberFeatureButtonCaps;
            public ushort NumberFeatureValueCaps;
            public ushort NumberFeatureDataIndices;
        }

        [DllImport("hid.dll")]
        static extern void HidD_GetHidGuid(out Guid hidGuid);

        [DllImport("hid.dll")]
        static extern bool HidD_GetPreparsedData(SafeFileHandle hidDeviceObject, out IntPtr preparsedData);

        [DllImport("hid.dll")]
        static extern bool HidD_FreePreparsedData(IntPtr preparsedData);

        [DllImport("hid.dll")]
        static extern int HidP_GetCaps(IntPtr preparsedData, out HIDP_CAPS capabilities);

        [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
        static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator, IntPtr hwndParent, int flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        static extern bool SetupDiEnumDeviceInterfaces(IntPtr deviceInfoSet, IntPtr deviceInfoData, ref Guid interfaceClassGuid, int memberIndex, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData);

        [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
        static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr deviceInfoSet, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData, ref SP_DEVICE_INTERFACE_DETAIL_DATA deviceInterfaceDetailData, int deviceInterfaceDetailDataSize, out int requiredSize, IntPtr deviceInfoData);

        [DllImport("setupapi.dll")]
        static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        static extern SafeFileHandle CreateFile(string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool WriteFile(SafeFileHandle hFile, byte[] lpBuffer, int nNumberOfBytesToWrite, out int lpNumberOfBytesWritten, ref System.Threading.NativeOverlapped lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool ReadFile(SafeFileHandle hFile, byte[] lpBuffer, int nNumberOfBytesToRead, out int lpNumberOfBytesRead, ref System.Threading.NativeOverlapped lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CancelIoEx(SafeFileHandle hFile, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr CreateEvent(IntPtr lpEventAttributes, bool bManualReset, bool bInitialState, string lpName);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GetOverlappedResult(SafeFileHandle hFile, ref System.Threading.NativeOverlapped lpOverlapped, out int lpNumberOfBytesTransferred, bool bWait);

        const int DIGCF_PRESENT = 0x02;
        const int DIGCF_DEVICEINTERFACE = 0x10;
        const uint GENERIC_READ = 0x80000000;
        const uint GENERIC_WRITE = 0x40000000;
        const uint FILE_SHARE_READ = 0x01;
        const uint FILE_SHARE_WRITE = 0x02;
        const uint OPEN_EXISTING = 3;
        const uint FILE_FLAG_OVERLAPPED = 0x40000000;

        #endregion

        public static readonly ButtonActionOption[] StandardButtonActions = new ButtonActionOption[]
        {
            new ButtonActionOption("左键 (Left Click)", 0x80010001u),
            new ButtonActionOption("右键 (Right Click)", 0x80010002u),
            new ButtonActionOption("中键 (Middle Click)", 0x80010004u),
            new ButtonActionOption("后退 (Back)", 0x80010008u),
            new ButtonActionOption("前进 (Forward)", 0x80010010u),
            new ButtonActionOption("DPI 循环切换 (DPI Cycle)", 0x90050000u),
            new ButtonActionOption("提高 DPI (DPI Up)", 0x90040000u),
            new ButtonActionOption("降低 DPI (DPI Down)", 0x90030000u),
            new ButtonActionOption("默认 DPI (DPI Default)", 0x90070000u),
            new ButtonActionOption("DPI 狙击/临时切换 (DPI Shift)", 0x900A0000u),
            new ButtonActionOption("复制 (Ctrl + C)", 0x80020106u),
            new ButtonActionOption("粘贴 (Ctrl + V)", 0x80020119u),
            new ButtonActionOption("撤销 (Ctrl + Z)", 0x8002011Du),
            new ButtonActionOption("关闭标签 (Ctrl + W)", 0x8002011Au),
            new ButtonActionOption("回车 (Enter)", 0x80020028u),
            new ButtonActionOption("空格 (Space)", 0x8002002Cu),
            new ButtonActionOption("Esc", 0x80020029u),
            new ButtonActionOption("禁用 (Disabled)", 0xFFFFFFFFu)
        };

        private static int _swIdCounter = 1;
        private static readonly object _ioLock = new object();

        // Solaar Li-ion table (for devices with 0x1001)
        private static readonly int[] VoltageTableMv = { 3500, 3579, 3646, 3671, 3717, 3751, 3778, 3811, 3859, 3922, 3989, 4067, 4186 };
        private static readonly int[] VoltageTablePct = { 0, 2, 5, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100 };

        public static string DescribeButtonCode(uint code)
        {
            foreach (var opt in StandardButtonActions)
            {
                if (opt.Code == code) return opt.Label;
            }
            return string.Format("自定义按键 (0x{0:X8})", code);
        }

        public static string EstimateAaVoltageRange(int pct)
        {
            if (pct >= 80) return "约 1.40 – 1.55 V (高电量)";
            if (pct >= 45) return "约 1.25 – 1.39 V (中等电量)";
            if (pct >= 15) return "约 1.10 – 1.24 V (偏低电量)";
            return "低于 1.10 V (即将耗尽)";
        }

        public static G304State ReadState()
        {
            lock (_ioLock)
            {
                SafeFileHandle handle;
                byte devIdx;
                string pidTag;
                if (!OpenTargetHandle(out handle, out devIdx, out pidTag))
                {
                    return new G304State
                    {
                        Connected = false,
                        DeviceName = "未检测到 G304 / 罗技鼠标",
                        ConnectionNote = "请插入接收器或移动鼠标将其唤醒",
                        VoltageText = "--",
                        BatteryStateText = "离线/休眠"
                    };
                }

                using (handle)
                {
                    byte[] ping = QueryHidpp(handle, devIdx, 0x00, 1, new byte[] { 0, 0, 0x55 });
                    if (ping == null || ping[2] == 0xFF)
                    {
                        return new G304State
                        {
                            Connected = false,
                            DeviceName = "G304 Lightspeed (休眠中)",
                            ConnectionNote = "接收器已连接，请移动或点击鼠标唤醒",
                            VoltageText = "--",
                            BatteryStateText = "休眠"
                        };
                    }

                    var state = new G304State
                    {
                        Connected = true,
                        ProtocolVersion = string.Format("HID++ v{0}.{1}", ping[4], ping[5]),
                        ConnectionNote = string.Format("接收器 {0} · 设备槽位 #{1}", pidTag, devIdx),
                        MinDpi = 200,
                        MaxDpi = 12000,
                        DpiStep = 50,
                        ReportRateHz = 1000,
                        SupportedReportRateMask = 0x8B,
                        PowerMode = PowerMode.Performance,
                        ProfileDpiStages = new int[5],
                        ProfileButtonCodes = new uint[6]
                    };

                    // Name (0x0005)
                    state.DeviceName = ReadDeviceName(handle, devIdx) ?? "Logitech G304 Lightspeed";

                    // Battery: prefer 0x1001 if present, else 0x1000, else 0x1004
                    ReadBattery(handle, devIdx, state);

                    // DPI (0x2201)
                    ReadDpiInfo(handle, devIdx, state);

                    // Report Rate (0x8060)
                    ReadReportRate(handle, devIdx, state);

                    // Power Mode (0x8090)
                    ReadPowerMode(handle, devIdx, state);

                    // Onboard Profiles (0x8100)
                    ReadOnboardProfile(handle, devIdx, state);

                    return state;
                }
            }
        }

        public static string ApplyLiveParameters(int dpi, int reportRateHz, PowerMode powerMode, bool hostMode)
        {
            lock (_ioLock)
            {
                SafeFileHandle handle;
                byte devIdx;
                string pidTag;
                if (!OpenTargetHandle(out handle, out devIdx, out pidTag))
                    return "未检测到已唤醒的 G304 设备，请移动鼠标后重试。";

                using (handle)
                {
                    byte opIdx = FindFeatureIndex(handle, devIdx, 0x8100);
                    if (opIdx != 0)
                    {
                        // Mode 2 = Host mode (allows live 0x8060 / 0x8090 updates), Mode 1 = Onboard
                        QueryHidpp(handle, devIdx, opIdx, 1, new byte[] { (byte)(hostMode ? 2 : 1) });
                    }

                    byte dpiIdx = FindFeatureIndex(handle, devIdx, 0x2201);
                    if (dpiIdx != 0)
                    {
                        byte[] r = QueryHidpp(handle, devIdx, dpiIdx, 3, new byte[] { 0x00, (byte)(dpi >> 8), (byte)(dpi & 0xFF) });
                        if (r == null || r[2] == 0xFF)
                            return "设置 DPI 失败，请重试。";
                    }

                    byte rrIdx = FindFeatureIndex(handle, devIdx, 0x8060);
                    if (rrIdx != 0 && hostMode)
                    {
                        byte ms = HzToMs(reportRateHz);
                        byte[] r = QueryHidpp(handle, devIdx, rrIdx, 2, new byte[] { ms });
                        if (r == null || r[2] == 0xFF)
                            return "设置回报率失败（设备可能处于板载模式限制）。";
                    }

                    byte msIdx = FindFeatureIndex(handle, devIdx, 0x8090);
                    if (msIdx != 0 && hostMode)
                    {
                        byte modeVal = (byte)(powerMode == PowerMode.Performance ? 1 : 0);
                        QueryHidpp(handle, devIdx, msIdx, 1, new byte[] { modeVal, 0x00, 0x01, 0x00 });
                    }

                    return null;
                }
            }
        }

        public static string SaveOnboardProfile(
            int[] dpiStages,
            int defaultDpiIndex,
            int activeDpi,
            int reportRateHz,
            PowerMode powerMode,
            uint[] buttonCodes)
        {
            if (dpiStages == null || dpiStages.Length != 5) return "DPI 档位数量必须为 5。";
            if (buttonCodes == null || buttonCodes.Length != 6) return "按键配置数量必须为 6。";

            lock (_ioLock)
            {
                SafeFileHandle handle;
                byte devIdx;
                string pidTag;
                if (!OpenTargetHandle(out handle, out devIdx, out pidTag))
                    return "未检测到已唤醒的 G304 设备，请移动鼠标后重试。";

                using (handle)
                {
                    byte opIdx = FindFeatureIndex(handle, devIdx, 0x8100);
                    if (opIdx == 0)
                        return "当前设备不支持 0x8100 板载内存配置文件。";

                    byte[] sec1 = ReadSector1(handle, devIdx, opIdx);
                    if (sec1 == null)
                        return "读取鼠标板载内存扇区失败。";

                    // Update Report Rate (offset 0x00)
                    sec1[0x00] = HzToMs(reportRateHz);

                    // Update Default & Switched DPI index (offsets 0x01, 0x02)
                    byte defIdx = (byte)Math.Max(0, Math.Min(4, defaultDpiIndex));
                    sec1[0x01] = defIdx;
                    sec1[0x02] = defIdx;

                    // Update 5 DPI stages (offsets 0x03..0x0C, little-endian uint16)
                    for (int i = 0; i < 5; i++)
                    {
                        int d = dpiStages[i];
                        if (d > 0)
                            d = Math.Max(200, Math.Min(12000, ((d + 25) / 50) * 50));
                        int pos = 0x03 + i * 2;
                        sec1[pos] = (byte)(d & 0xFF);
                        sec1[pos + 1] = (byte)((d >> 8) & 0xFF);
                    }

                    // Update 6 button bindings (offsets 0x20..0x37, big-endian uint32)
                    for (int i = 0; i < 6; i++)
                    {
                        uint code = buttonCodes[i];
                        int pos = 0x20 + i * 4;
                        sec1[pos] = (byte)((code >> 24) & 0xFF);
                        sec1[pos + 1] = (byte)((code >> 16) & 0xFF);
                        sec1[pos + 2] = (byte)((code >> 8) & 0xFF);
                        sec1[pos + 3] = (byte)(code & 0xFF);
                    }

                    // Compute CRC-16-CCITT (0x1021, init 0xFFFF) over first 253 bytes
                    ushort crc = Crc16Ccitt(sec1, 253);
                    sec1[253] = (byte)((crc >> 8) & 0xFF);
                    sec1[254] = (byte)(crc & 0xFF);

                    // Write Sector 1 via 0x8100 fn 6 (memoryAddrWrite), fn 7 (memoryWrite), fn 8 (memoryWriteEnd)
                    byte[] addrResp = QueryHidpp(handle, devIdx, opIdx, 6, new byte[] { 0x00, 0x01, 0x00, 0x00, 0x00, 0xFF });
                    if (addrResp == null || addrResp[2] == 0xFF)
                        return "初始化板载闪存写入失败。";

                    for (int off = 0; off < 255; off += 16)
                    {
                        byte[] chunk = new byte[16];
                        int take = Math.Min(16, 255 - off);
                        Array.Copy(sec1, off, chunk, 0, take);
                        byte[] wResp = QueryHidpp(handle, devIdx, opIdx, 7, chunk);
                        if (wResp == null || wResp[2] == 0xFF)
                            return string.Format("写入板载数据失败（偏移 {0}）。", off);
                    }

                    byte[] endResp = QueryHidpp(handle, devIdx, opIdx, 8, null);
                    if (endResp == null || endResp[2] == 0xFF)
                        return "提交板载配置校验失败。";

                    // Ensure Onboard Memory Mode (1) is active and reload profile 1
                    QueryHidpp(handle, devIdx, opIdx, 1, new byte[] { 0x01 });
                    QueryHidpp(handle, devIdx, opIdx, 3, new byte[] { 0x00, 0x01 });

                    // Apply live power mode and active DPI
                    byte msIdx = FindFeatureIndex(handle, devIdx, 0x8090);
                    if (msIdx != 0)
                    {
                        byte modeVal = (byte)(powerMode == PowerMode.Performance ? 1 : 0);
                        QueryHidpp(handle, devIdx, msIdx, 1, new byte[] { modeVal, 0x00, 0x01, 0x00 });
                    }

                    if (activeDpi >= 200)
                    {
                        byte dpiIdx = FindFeatureIndex(handle, devIdx, 0x2201);
                        if (dpiIdx != 0)
                            QueryHidpp(handle, devIdx, dpiIdx, 3, new byte[] { 0x00, (byte)(activeDpi >> 8), (byte)(activeDpi & 0xFF) });
                    }

                    return null;
                }
            }
        }

        private static bool OpenTargetHandle(out SafeFileHandle bestHandle, out byte bestDevIdx, out string pidTag)
        {
            bestHandle = null;
            bestDevIdx = 1;
            pidTag = "";

            Guid hidGuid;
            HidD_GetHidGuid(out hidGuid);
            IntPtr infoSet = SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
            if (infoSet == IntPtr.Zero || infoSet == new IntPtr(-1))
                return false;

            var candidates = new List<string>();
            try
            {
                SP_DEVICE_INTERFACE_DATA ifData = new SP_DEVICE_INTERFACE_DATA();
                ifData.cbSize = Marshal.SizeOf(ifData);
                int idx = 0;

                while (SetupDiEnumDeviceInterfaces(infoSet, IntPtr.Zero, ref hidGuid, idx++, ref ifData))
                {
                    SP_DEVICE_INTERFACE_DETAIL_DATA detail = new SP_DEVICE_INTERFACE_DETAIL_DATA();
                    detail.cbSize = IntPtr.Size == 8 ? 8 : 6;
                    int reqSize;
                    if (!SetupDiGetDeviceInterfaceDetail(infoSet, ref ifData, ref detail, Marshal.SizeOf(detail), out reqSize, IntPtr.Zero))
                        continue;

                    string lower = detail.DevicePath.ToLowerInvariant();
                    if (!lower.Contains("vid_046d"))
                        continue;

                    // Prefer G304 PID_C53F first
                    if (lower.Contains("pid_c53f"))
                        candidates.Insert(0, detail.DevicePath);
                    else
                        candidates.Add(detail.DevicePath);
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(infoSet);
            }

            foreach (string path in candidates)
            {
                SafeFileHandle h = CreateFile(path, GENERIC_READ | GENERIC_WRITE, FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, FILE_FLAG_OVERLAPPED, IntPtr.Zero);
                if (h.IsInvalid) continue;

                IntPtr preparsed;
                HIDP_CAPS caps = new HIDP_CAPS();
                bool ok = false;
                if (HidD_GetPreparsedData(h, out preparsed))
                {
                    HidP_GetCaps(preparsed, out caps);
                    HidD_FreePreparsedData(preparsed);
                    ok = (caps.UsagePage == 0xFF00 && caps.InputReportByteLength == 20 && caps.OutputReportByteLength == 20);
                }

                if (!ok)
                {
                    h.Dispose();
                    continue;
                }

                // Probe device index 0xFF (wired) then 1..6 (wireless receiver)
                byte[] indices = new byte[] { 1, 2, 0xFF, 3, 4, 5, 6 };
                foreach (byte di in indices)
                {
                    byte[] ping = QueryHidpp(h, di, 0x00, 1, new byte[] { 0, 0, 0x55 });
                    if (ping != null && ping[2] != 0xFF)
                    {
                        bestHandle = h;
                        bestDevIdx = di;
                        pidTag = ExtractPid(path);
                        return true;
                    }
                }
                h.Dispose();
            }

            return false;
        }

        private static string ExtractPid(string path)
        {
            int idx = path.IndexOf("pid_", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0 && idx + 8 <= path.Length)
                return path.Substring(idx, 8).ToUpperInvariant();
            return "VID_046D";
        }

        private static byte FindFeatureIndex(SafeFileHandle h, byte devIdx, ushort featureId)
        {
            byte[] resp = QueryHidpp(h, devIdx, 0x00, 0, new byte[] { (byte)(featureId >> 8), (byte)(featureId & 0xFF) });
            if (resp != null && resp[2] != 0xFF)
                return resp[4];
            return 0;
        }

        private static string ReadDeviceName(SafeFileHandle h, byte devIdx)
        {
            byte idx = FindFeatureIndex(h, devIdx, 0x0005);
            if (idx == 0) return null;

            byte[] cntResp = QueryHidpp(h, devIdx, idx, 0, null);
            if (cntResp == null || cntResp[2] == 0xFF) return null;

            int len = cntResp[4];
            if (len <= 0 || len > 64) return null;

            StringBuilder sb = new StringBuilder();
            for (int off = 0; off < len; off += 16)
            {
                byte[] chunk = QueryHidpp(h, devIdx, idx, 1, new byte[] { (byte)off });
                if (chunk == null || chunk[2] == 0xFF) break;
                int take = Math.Min(16, len - off);
                sb.Append(Encoding.UTF8.GetString(chunk, 4, take));
            }
            return sb.ToString().TrimEnd('\0').Trim();
        }

        private static void ReadBattery(SafeFileHandle h, byte devIdx, G304State state)
        {
            // 1) Battery Voltage (0x1001) - exact mV if supported
            byte vIdx = FindFeatureIndex(h, devIdx, 0x1001);
            if (vIdx != 0)
            {
                byte[] r = QueryHidpp(h, devIdx, vIdx, 0, null);
                if (r != null && r[2] != 0xFF)
                {
                    int mv = (r[4] << 8) | r[5];
                    byte flags = r[6];
                    if (mv >= 1000 && mv <= 5500)
                    {
                        bool extPower = (flags & 0x80) != 0;
                        state.HasRawVoltage = true;
                        state.RawVoltageMv = mv;
                        state.BatteryPercent = InterpolateTable(mv, VoltageTableMv, VoltageTablePct);
                        state.VoltageText = string.Format("{0} mV ({1:0.000} V)", mv, mv / 1000.0);
                        state.BatteryStateText = extPower ? "外接供电/充电中" : "电池供电中";
                        state.VoltageDetailNote = "硬件实测端电压 (HID++ 0x1001)";
                        return;
                    }
                }
            }

            // 2) Battery Status (0x1000) - standard G304 AA discrete battery reporting
            byte bIdx = FindFeatureIndex(h, devIdx, 0x1000);
            if (bIdx != 0)
            {
                byte[] r0 = QueryHidpp(h, devIdx, bIdx, 0, null);
                if (r0 != null && r0[2] != 0xFF)
                {
                    int pct = Math.Max(0, Math.Min(100, (int)r0[4]));
                    int next = r0[5];
                    byte status = r0[6];

                    state.HasRawVoltage = false;
                    state.RawVoltageMv = null;
                    state.BatteryPercent = pct;
                    state.NextBatteryLevel = next;
                    state.VoltageText = EstimateAaVoltageRange(pct);
                    state.BatteryStateText = status == 0 ? "使用 1.5V AA 电池中" : "外接/充电状态 (" + status + ")";
                    state.VoltageDetailNote = string.Format("G304 固件 (0x1000) 仅上报离散电量档位（当前 {0}%，下一档 {1}%），上为 AA 电池参考电压区间", pct, next);
                    return;
                }
            }

            state.VoltageText = "硬件未上报";
            state.BatteryStateText = "未知";
            state.VoltageDetailNote = "未发现兼容电池特征";
        }

        private static void ReadDpiInfo(SafeFileHandle h, byte devIdx, G304State state)
        {
            byte idx = FindFeatureIndex(h, devIdx, 0x2201);
            if (idx == 0) return;

            byte[] listResp = QueryHidpp(h, devIdx, idx, 1, new byte[] { 0x00 });
            if (listResp != null && listResp[2] != 0xFF)
            {
                int minDpi = (listResp[5] << 8) | listResp[6];
                int stepRaw = (listResp[7] << 8) | listResp[8];
                int maxDpi = (listResp[9] << 8) | listResp[10];
                if (minDpi >= 50 && maxDpi >= minDpi)
                {
                    state.MinDpi = minDpi;
                    state.MaxDpi = maxDpi;
                    if ((stepRaw & 0xE000) != 0)
                        state.DpiStep = stepRaw & 0x1FFF;
                }
            }

            byte[] curResp = QueryHidpp(h, devIdx, idx, 2, new byte[] { 0x00 });
            if (curResp != null && curResp[2] != 0xFF)
            {
                state.CurrentDpi = (curResp[5] << 8) | curResp[6];
                state.DefaultDpi = (curResp[7] << 8) | curResp[8];
            }
        }

        private static void ReadReportRate(SafeFileHandle h, byte devIdx, G304State state)
        {
            byte idx = FindFeatureIndex(h, devIdx, 0x8060);
            if (idx == 0) return;

            byte[] listResp = QueryHidpp(h, devIdx, idx, 0, null);
            if (listResp != null && listResp[2] != 0xFF)
                state.SupportedReportRateMask = listResp[4];

            byte[] curResp = QueryHidpp(h, devIdx, idx, 1, null);
            if (curResp != null && curResp[2] != 0xFF)
                state.ReportRateHz = MsToHz(curResp[4]);
        }

        private static void ReadPowerMode(SafeFileHandle h, byte devIdx, G304State state)
        {
            byte idx = FindFeatureIndex(h, devIdx, 0x8090);
            if (idx == 0) return;

            byte[] r0 = QueryHidpp(h, devIdx, idx, 0, null);
            if (r0 != null && r0[2] != 0xFF)
                state.PowerMode = (r0[4] & 0x01) != 0 ? PowerMode.Performance : PowerMode.Endurance;
        }

        private static void ReadOnboardProfile(SafeFileHandle h, byte devIdx, G304State state)
        {
            byte idx = FindFeatureIndex(h, devIdx, 0x8100);
            if (idx == 0) return;

            byte[] modeResp = QueryHidpp(h, devIdx, idx, 2, null);
            if (modeResp != null && modeResp[2] != 0xFF)
                state.IsOnboardMode = (modeResp[4] == 0x01);

            byte[] sec1 = ReadSector1(h, devIdx, idx);
            if (sec1 != null)
            {
                state.RawSector1 = sec1;
                state.ProfileReportRateHz = MsToHz(sec1[0x00]);
                state.ProfileDefaultDpiIndex = sec1[0x01];
                state.ProfileSwitchedDpiIndex = sec1[0x02];

                for (int i = 0; i < 5; i++)
                {
                    int pos = 0x03 + i * 2;
                    state.ProfileDpiStages[i] = sec1[pos] | (sec1[pos + 1] << 8);
                }

                for (int i = 0; i < 6; i++)
                {
                    int pos = 0x20 + i * 4;
                    state.ProfileButtonCodes[i] =
                        ((uint)sec1[pos] << 24) |
                        ((uint)sec1[pos + 1] << 16) |
                        ((uint)sec1[pos + 2] << 8) |
                        sec1[pos + 3];
                }
            }
        }

        private static byte[] ReadSector1(SafeFileHandle h, byte devIdx, byte opIdx)
        {
            byte[] sec1 = new byte[255];
            for (int off = 0; off < 240; off += 16)
            {
                byte[] mr = QueryHidpp(h, devIdx, opIdx, 5, new byte[] { 0x00, 0x01, (byte)(off >> 8), (byte)(off & 0xFF) });
                if (mr == null || mr[2] == 0xFF) return null;
                Array.Copy(mr, 4, sec1, off, 16);
            }
            byte[] mrLast = QueryHidpp(h, devIdx, opIdx, 5, new byte[] { 0x00, 0x01, 0x00, 0xEF });
            if (mrLast == null || mrLast[2] == 0xFF) return null;
            Array.Copy(mrLast, 5, sec1, 240, 15);
            return sec1;
        }

        private static byte HzToMs(int hz)
        {
            switch (hz)
            {
                case 1000: return 1;
                case 500: return 2;
                case 250: return 4;
                case 125: return 8;
                default: return 1;
            }
        }

        private static int MsToHz(byte ms)
        {
            if (ms <= 0) return 1000;
            return Math.Max(125, Math.Min(1000, 1000 / ms));
        }

        private static ushort Crc16Ccitt(byte[] data, int len)
        {
            ushort crc = 0xFFFF;
            for (int i = 0; i < len; i++)
            {
                crc ^= (ushort)(data[i] << 8);
                for (int b = 0; b < 8; b++)
                {
                    if ((crc & 0x8000) != 0)
                        crc = (ushort)((crc << 1) ^ 0x1021);
                    else
                        crc <<= 1;
                }
            }
            return crc;
        }

        private static int InterpolateTable(int mv, int[] tableMv, int[] tablePct)
        {
            if (mv <= tableMv[0]) return tablePct[0];
            int last = tableMv.Length - 1;
            if (mv >= tableMv[last]) return tablePct[last];

            for (int i = 0; i < last; i++)
            {
                if (mv >= tableMv[i] && mv <= tableMv[i + 1])
                {
                    double ratio = (double)(mv - tableMv[i]) / (tableMv[i + 1] - tableMv[i]);
                    return (int)Math.Round(tablePct[i] + ratio * (tablePct[i + 1] - tablePct[i]));
                }
            }
            return tablePct[0];
        }

        private static byte[] QueryHidpp(SafeFileHandle h, byte devIdx, byte featIdx, byte funcId, byte[] args)
        {
            int nextSw = System.Threading.Interlocked.Increment(ref _swIdCounter);
            byte swId = (byte)((nextSw % 15) + 1);
            byte funcSw = (byte)((funcId << 4) | swId);

            byte[] req = new byte[20];
            req[0] = 0x11;
            req[1] = devIdx;
            req[2] = featIdx;
            req[3] = funcSw;
            if (args != null)
                Array.Copy(args, 0, req, 4, Math.Min(16, args.Length));

            if (!WriteOverlapped(h, req)) return null;

            DateTime deadline = DateTime.UtcNow.AddMilliseconds(900);
            while (DateTime.UtcNow < deadline)
            {
                byte[] resp = ReadOverlapped(h, 20, 420);
                if (resp == null) break;
                if (resp[1] == devIdx && resp[2] == featIdx && resp[3] == funcSw)
                    return resp;
                if (resp[1] == devIdx && resp[2] == 0xFF && resp[3] == featIdx && resp[4] == funcSw)
                    return resp;
            }
            return null;
        }

        private static bool WriteOverlapped(SafeFileHandle handle, byte[] buf)
        {
            IntPtr evt = CreateEvent(IntPtr.Zero, true, false, null);
            if (evt == IntPtr.Zero) return false;
            try
            {
                var ov = new System.Threading.NativeOverlapped { EventHandle = evt };
                int written;
                if (!WriteFile(handle, buf, buf.Length, out written, ref ov))
                {
                    if (Marshal.GetLastWin32Error() != 997) return false;
                    if (WaitForSingleObject(evt, 500) != 0)
                    {
                        CancelIoEx(handle, IntPtr.Zero);
                        return false;
                    }
                    if (!GetOverlappedResult(handle, ref ov, out written, false)) return false;
                }
                return true;
            }
            finally
            {
                CloseHandle(evt);
            }
        }

        private static byte[] ReadOverlapped(SafeFileHandle handle, int len, int timeoutMs)
        {
            IntPtr evt = CreateEvent(IntPtr.Zero, true, false, null);
            if (evt == IntPtr.Zero) return null;
            try
            {
                byte[] buf = new byte[len];
                var ov = new System.Threading.NativeOverlapped { EventHandle = evt };
                int read;
                if (!ReadFile(handle, buf, len, out read, ref ov))
                {
                    if (Marshal.GetLastWin32Error() != 997) return null;
                    if (WaitForSingleObject(evt, (uint)timeoutMs) != 0)
                    {
                        CancelIoEx(handle, IntPtr.Zero);
                        return null;
                    }
                    if (!GetOverlappedResult(handle, ref ov, out read, false)) return null;
                }
                return buf;
            }
            finally
            {
                CloseHandle(evt);
            }
        }
    }
}
