using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

// ============================================================
//  EC-1 Mapper  —  KATO EC-1 单手柄 → 键盘按键
//  EC-1 在系统里是一个 HID 手柄（VID 2E8A / PID 106D），
//  按键 7/8/9/10 组成 4 位二进制编码，表示手柄所在的档位。
//  档位轴：非常(1) → B8(2) → … → B1(9) → 中立(10) → P1(11) → … → P5(15)
//  手柄每走一档，就向游戏发一次对应的方向键。
// ============================================================
static class Program
{
    static Mutex singleInstance;
    public static string DataDir
    {
        get
        {
            string d = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EC1Mapper");
            try { if (!System.IO.Directory.Exists(d)) System.IO.Directory.CreateDirectory(d); }
            catch { }
            return d;
        }
    }

    public static void LogStartup(string s)
    {
        try
        {
            System.IO.File.AppendAllText(System.IO.Path.Combine(DataDir, "ec1_mapper.log"),
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + s + "\r\n");
        }
        catch { }
    }

    public static void LogCrash(string s)
    {
        try
        {
            System.IO.File.AppendAllText(System.IO.Path.Combine(DataDir, "crash.log"),
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + s + "\r\n\r\n");
        }
        catch { }
    }

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--selftest")
        {
            int[,] cases = new int[,] { { 11, 13 }, { 2, 3 }, { 3, 2 }, { 9, 10 }, { 10, 11 }, { 2, 1 }, { 1, 2 }, { 7, 12 }, { 15, 1 }, { 12, 15 }, { 13, 11 } };
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < cases.GetLength(0); i++)
            {
                int a = cases[i, 0], b = cases[i, 1];
                List<string> r = Planner.Build(a, b);
                sb.Append(Notch.Name(a) + " -> " + Notch.Name(b) + " : ");
                for (int k = 0; k < r.Count; k++) { if (k > 0) sb.Append(' '); sb.Append(r[k]); }
                sb.AppendLine();
            }
            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.StartupPath, "selftest.txt"), sb.ToString(), new UTF8Encoding(false));
            return;
        }
        if (args.Length > 0 && args[0] == "--shot")
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            MapperForm f = new MapperForm();
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new System.Drawing.Point(-20000, -20000);
            f.ShowInTaskbar = false;
            f.Show();
            Application.DoEvents();
            System.Threading.Thread.Sleep(1500);
            Application.DoEvents();
            Bitmap bmp = new Bitmap(f.Width, f.Height);
            f.DrawToBitmap(bmp, new System.Drawing.Rectangle(0, 0, f.Width, f.Height));
            bmp.Save(System.IO.Path.Combine(Application.StartupPath, "shot.png"), System.Drawing.Imaging.ImageFormat.Png);
            f.Close();
            return;
        }
        if (args.Length >= 2 && args[0] == "--shotdlg")
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            DisclaimerForm d = new DisclaimerForm();
            d.StartPosition = FormStartPosition.Manual;
            d.Location = new System.Drawing.Point(-20000, -20000);
            d.ShowInTaskbar = false;
            d.Show();
            Application.DoEvents();
            System.Threading.Thread.Sleep(600);
            Application.DoEvents();
            Bitmap b = new Bitmap(d.Width, d.Height);
            d.DrawToBitmap(b, new System.Drawing.Rectangle(0, 0, d.Width, d.Height));
            b.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
            d.ScrollToEnd();
            Application.DoEvents();
            System.Threading.Thread.Sleep(300);
            Application.DoEvents();
            Bitmap b2 = new Bitmap(d.Width, d.Height);
            d.DrawToBitmap(b2, new System.Drawing.Rectangle(0, 0, d.Width, d.Height));
            string btm = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(args[1]),
                System.IO.Path.GetFileNameWithoutExtension(args[1]) + "_bottom.png");
            b2.Save(btm, System.Drawing.Imaging.ImageFormat.Png);
            d.ScrollToMarker("【繁體中文】");
            Application.DoEvents();
            System.Threading.Thread.Sleep(300);
            Application.DoEvents();
            Bitmap b3 = new Bitmap(d.Width, d.Height);
            d.DrawToBitmap(b3, new System.Drawing.Rectangle(0, 0, d.Width, d.Height));
            string tc = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(args[1]),
                System.IO.Path.GetFileNameWithoutExtension(args[1]) + "_tc.png");
            b3.Save(tc, System.Drawing.Imaging.ImageFormat.Png);
            d.Close();
            return;
        }
        bool created;
        singleInstance = new Mutex(true, "Ec1Mapper_SingleInstance", out created);
        if (!created)
        {
            MessageBox.Show("EC-1 Mapper 已经在运行了。", "EC-1 Mapper", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        LogStartup("=== 启动 ===");
        AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e)
        {
            LogCrash(e.ExceptionObject != null ? e.ExceptionObject.ToString() : "null");
        };
        try
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (DisclaimerForm dlg = new DisclaimerForm())
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
            }
            Application.Run(new MapperForm());
        }
        catch (Exception ex)
        {
            LogCrash(ex.ToString());
        }
    }
}

// ------------------------------------------------------------------
//  系统 API
// ------------------------------------------------------------------
static class Native
{
    public const uint GENERIC_READ = 0x80000000;
    public const uint FILE_SHARE_READ = 1;
    public const uint FILE_SHARE_WRITE = 2;
    public const uint OPEN_EXISTING = 3;
    public const int DIGCF_PRESENT = 2;
    public const int DIGCF_DEVICEINTERFACE = 0x10;
    public const int ERROR_NO_MORE_ITEMS = 259;
    public const ushort HIDP_INPUT = 0;
    public const int HIDP_OK = 0x00110000;
    public const int SIZEOF_CAPS = 72;

    public static Guid GUID_HID = new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");

    [StructLayout(LayoutKind.Sequential)]
    public struct SP_DEVICE_INTERFACE_DATA
    {
        public int cbSize;
        public Guid InterfaceClassGuid;
        public int Flags;
        public IntPtr Reserved;
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr e, IntPtr h, int f);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr di, ref Guid g, int idx, ref SP_DEVICE_INTERFACE_DATA d);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SP_DEVICE_INTERFACE_DATA d, IntPtr det, int sz, out int req, IntPtr di);
    [DllImport("setupapi.dll", SetLastError = true)]
    public static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr CreateFile(string n, uint a, uint s, IntPtr sa, uint c, uint f, IntPtr t);
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool ReadFile(IntPtr h, byte[] b, int n, out int read, IntPtr ov);

    [StructLayout(LayoutKind.Sequential)]
    public struct HIDD_ATTRIBUTES { public int Size; public ushort VendorID; public ushort ProductID; public ushort VersionNumber; }

    [DllImport("hid.dll", SetLastError = true)]
    public static extern bool HidD_GetAttributes(IntPtr h, ref HIDD_ATTRIBUTES a);
    [DllImport("hid.dll", SetLastError = true)]
    public static extern bool HidD_GetPreparsedData(IntPtr h, out IntPtr pp);
    [DllImport("hid.dll", SetLastError = true)]
    public static extern bool HidD_FreePreparsedData(IntPtr pp);
    [DllImport("hid.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool HidD_GetProductString(IntPtr h, StringBuilder b, int len);

    [StructLayout(LayoutKind.Sequential)]
    public struct HIDP_CAPS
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

    [StructLayout(LayoutKind.Explicit, Size = 72)]
    public struct BCAPS
    {
        [FieldOffset(0)] public ushort UsagePage;
        [FieldOffset(2)] public byte ReportID;
        [FieldOffset(12)] public byte IsRange;
        [FieldOffset(56)] public ushort Usage;
        [FieldOffset(58)] public ushort UsageMax;
    }

    [DllImport("hid.dll")]
    public static extern int HidP_GetCaps(IntPtr pp, ref HIDP_CAPS c);
    [DllImport("hid.dll")]
    public static extern int HidP_GetButtonCaps(ushort t, IntPtr caps, ref ushort len, IntPtr pp);
    [DllImport("hid.dll")]
    public static extern int HidP_GetUsages(ushort t, ushort page, ushort link, [Out] ushort[] list, ref uint len, IntPtr pp, byte[] rep, int repLen);

    // ---- 键盘 ----
    [StructLayout(LayoutKind.Sequential)]
    public struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    public struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    public struct HARDWAREINPUT { public uint uMsg; public ushort wParamL; public ushort wParamH; }
    [StructLayout(LayoutKind.Explicit)]
    public struct INPUTUNION
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct INPUT { public uint type; public INPUTUNION u; }

    public const uint INPUT_KEYBOARD = 1;
    public const uint KEYEVENTF_EXTENDEDKEY = 1;
    public const uint KEYEVENTF_KEYUP = 2;

    [DllImport("user32.dll", SetLastError = true)]
    public static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [DllImport("user32.dll")]
    public static extern uint MapVirtualKey(uint code, uint mapType);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumProc cb, IntPtr p);
    public delegate bool EnumProc(IntPtr h, IntPtr p);

    [DllImport("user32.dll")]
    public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    [DllImport("user32.dll")]
    public static extern bool UnregisterHotKey(IntPtr h, int id);

    public const int WM_HOTKEY = 0x0312;
    public const uint MOD_ALT = 1, MOD_CONTROL = 2;
}

// ------------------------------------------------------------------
//  EC-1 设备
// ------------------------------------------------------------------
class Ec1Device : IDisposable
{
    public IntPtr Handle = IntPtr.Zero;
    public IntPtr Pp = IntPtr.Zero;
    public string Status = "未连接";
    public ushort ButtonPage = 0x09;
    public int ReportLen = 12;
    public string Product = "";

    readonly ushort[] usages = new ushort[256];

    public void Dispose() { Close(); }

    public void Close()
    {
        if (Pp != IntPtr.Zero) { try { Native.HidD_FreePreparsedData(Pp); } catch { } Pp = IntPtr.Zero; }
        if (Handle != IntPtr.Zero && Handle != new IntPtr(-1)) { try { Native.CloseHandle(Handle); } catch { } }
        Handle = IntPtr.Zero;
    }

    public bool Open()
    {
        Close();
        string path = FindPath();
        if (path == null) { Status = "未找到 EC-1（USB 插入并接 AC 电源）"; return false; }
        Handle = Native.CreateFile(path, Native.GENERIC_READ, Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE,
            IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
        if (Handle == new IntPtr(-1) || Handle == IntPtr.Zero)
        {
            Handle = IntPtr.Zero;
            Status = "打开设备失败（错误 " + Marshal.GetLastWin32Error() + "）";
            return false;
        }
        if (!Native.HidD_GetPreparsedData(Handle, out Pp))
        {
            Close(); Status = "读取描述符失败"; return false;
        }
        Native.HIDP_CAPS caps = new Native.HIDP_CAPS();
        if (Native.HidP_GetCaps(Pp, ref caps) != Native.HIDP_OK) { Close(); Status = "GetCaps 失败"; return false; }
        ReportLen = Math.Max((int)caps.InputReportByteLength, 8);

        ushort nb = caps.NumberInputButtonCaps;
        if (nb > 0)
        {
            IntPtr mem = Marshal.AllocHGlobal(Native.SIZEOF_CAPS * nb);
            try
            {
                ushort l = nb;
                if (Native.HidP_GetButtonCaps(Native.HIDP_INPUT, mem, ref l, Pp) == Native.HIDP_OK && l > 0)
                {
                    Native.BCAPS bc = (Native.BCAPS)Marshal.PtrToStructure(mem, typeof(Native.BCAPS));
                    ButtonPage = bc.UsagePage;
                }
            }
            finally { Marshal.FreeHGlobal(mem); }
        }
        Status = "已连接 " + (Product.Length > 0 ? Product : "EC-1");
        Program.LogStartup("设备已连接: " + Status);
        return true;
    }

    string FindPath()
    {
        Guid g = Native.GUID_HID;
        IntPtr set = Native.SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, Native.DIGCF_PRESENT | Native.DIGCF_DEVICEINTERFACE);
        if (set == IntPtr.Zero || set == new IntPtr(-1)) return null;
        string found = null;
        try
        {
            for (int i = 0; ; i++)
            {
                Native.SP_DEVICE_INTERFACE_DATA d = new Native.SP_DEVICE_INTERFACE_DATA();
                d.cbSize = Marshal.SizeOf(typeof(Native.SP_DEVICE_INTERFACE_DATA));
                if (!Native.SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref d))
                {
                    if (Marshal.GetLastWin32Error() != Native.ERROR_NO_MORE_ITEMS) break;
                    break;
                }
                int req = 0;
                Native.SetupDiGetDeviceInterfaceDetail(set, ref d, IntPtr.Zero, 0, out req, IntPtr.Zero);
                if (req <= 0) continue;
                IntPtr buf = Marshal.AllocHGlobal(req);
                try
                {
                    bool ok = false;
                    int[] sizes = new int[] { 8, 6, 4 };
                    for (int s = 0; s < sizes.Length; s++)
                    {
                        Marshal.WriteInt32(buf, sizes[s]);
                        if (Native.SetupDiGetDeviceInterfaceDetail(set, ref d, buf, req, out req, IntPtr.Zero)) { ok = true; break; }
                    }
                    if (!ok) continue;
                    string p = Marshal.PtrToStringUni(new IntPtr(buf.ToInt64() + 4));
                    if (string.IsNullOrEmpty(p)) continue;
                    IntPtr hh = Native.CreateFile(p, Native.GENERIC_READ, Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE,
                        IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
                    if (hh == new IntPtr(-1) || hh == IntPtr.Zero) continue;
                    try
                    {
                        Native.HIDD_ATTRIBUTES a = new Native.HIDD_ATTRIBUTES();
                        a.Size = Marshal.SizeOf(typeof(Native.HIDD_ATTRIBUTES));
                        if (!Native.HidD_GetAttributes(hh, ref a)) continue;
                        if (a.VendorID == 0x2E8A && a.ProductID == 0x106D)
                        {
                            StringBuilder sb = new StringBuilder(256);
                            Native.HidD_GetProductString(hh, sb, 512);
                            Product = sb.ToString();
                            found = p;
                        }
                    }
                    finally { Native.CloseHandle(hh); }
                }
                finally { Marshal.FreeHGlobal(mem_safe(buf)); }
                if (found != null) break;
            }
        }
        finally { Native.SetupDiDestroyDeviceInfoList(set); }
        return found;
    }

    static IntPtr mem_safe(IntPtr p) { return p; }

    public bool ReadReport(out int read)
    {
        byte[] buf = new byte[Math.Max(ReportLen, 64)];
        bool ok = Native.ReadFile(Handle, buf, buf.Length, out read, IntPtr.Zero);
        if (!ok) return false;
        LastReport = buf;
        return true;
    }

    public byte[] LastReport = new byte[64];

    // 返回 0..15 的档位编码；0 表示无效
    public int Decode(out string buttonsText)
    {
        buttonsText = "";
        byte[] buf = LastReport;
        if (buf == null) return 0;
        uint len = (uint)usages.Length;
        int r = Native.HidP_GetUsages(Native.HIDP_INPUT, ButtonPage, 0, usages, ref len, Pp, buf, ReportLen);
        if (r != Native.HIDP_OK) return 0;

        bool b7 = false, b8 = false, b9 = false, b10 = false;
        StringBuilder sb = new StringBuilder();
        for (uint i = 0; i < len; i++)
        {
            if (sb.Length > 0) sb.Append(",");
            sb.Append(usages[i]);
            if (usages[i] == 7) b7 = true;
            else if (usages[i] == 8) b8 = true;
            else if (usages[i] == 9) b9 = true;
            else if (usages[i] == 10) b10 = true;
        }
        buttonsText = sb.ToString();
        return (b10 ? 1 : 0) + (b9 ? 2 : 0) + (b8 ? 4 : 0) + (b7 ? 8 : 0);
    }
}

// ------------------------------------------------------------------
//  键盘发送
// ------------------------------------------------------------------
static class Sender
{
    public static readonly string[] ModNames = { "Ctrl", "Alt", "Shift" };

    public static void Tap(string combo, int holdMs)
    {
        List<ushort> mods; ushort vk, scan;
        if (!Parse(combo, out mods, out vk, out scan)) return;

        List<Native.INPUT> down = new List<Native.INPUT>();
        foreach (ushort m in mods) down.Add(MakeKey(m, false));
        down.Add(MakeKeyVk(vk, scan, false));
        Send(down);

        Thread.Sleep(Math.Max(10, holdMs));

        List<Native.INPUT> up = new List<Native.INPUT>();
        up.Add(MakeKeyVk(vk, scan, true));
        for (int i = mods.Count - 1; i >= 0; i--) up.Add(MakeKey(mods[i], true));
        Send(up);
    }

    static void Send(List<Native.INPUT> list)
    {
        if (list.Count == 0) return;
        Native.INPUT[] arr = list.ToArray();
        Native.SendInput((uint)arr.Length, arr, Marshal.SizeOf(typeof(Native.INPUT)));
    }

    public static bool IsExtended(ushort vk)
    {
        switch ((Keys)vk)
        {
            case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down:
            case Keys.Home: case Keys.End: case Keys.PageUp: case Keys.PageDown:
            case Keys.Insert: case Keys.Delete: case Keys.NumLock:
            case Keys.Divide: case Keys.RControlKey: case Keys.RMenu:
            case Keys.PrintScreen: case Keys.RShiftKey:
                return true;
        }
        return false;
    }

    static Native.INPUT MakeKey(ushort vk, bool up)
    {
        return MakeKeyVk(vk, (ushort)Native.MapVirtualKey(vk, 0), up);
    }

    static Native.INPUT MakeKeyVk(ushort vk, ushort scan, bool up)
    {
        Native.INPUT inp = new Native.INPUT();
        inp.type = Native.INPUT_KEYBOARD;
        inp.u.ki.wVk = vk;
        inp.u.ki.wScan = scan;
        inp.u.ki.dwFlags = (uint)((up ? Native.KEYEVENTF_KEYUP : 0) | (IsExtended(vk) ? Native.KEYEVENTF_EXTENDEDKEY : 0));
        inp.u.ki.time = 0;
        inp.u.ki.dwExtraInfo = IntPtr.Zero;
        return inp;
    }

    public static bool Parse(string combo, out List<ushort> mods, out ushort vk, out ushort scan)
    {
        mods = new List<ushort>();
        vk = 0; scan = 0;
        if (combo == null) return false;
        string s = combo.Trim();
        if (s.Length == 0) return false;
        string[] parts = s.Split('+');
        string keyName = parts[parts.Length - 1].Trim();
        for (int i = 0; i < parts.Length - 1; i++)
        {
            string m = parts[i].Trim().ToLowerInvariant();
            if (m == "ctrl" || m == "control") mods.Add((ushort)Keys.ControlKey);
            else if (m == "alt") mods.Add((ushort)Keys.Menu);
            else if (m == "shift") mods.Add((ushort)Keys.ShiftKey);
        }
        Keys k = KeyFromName(keyName);
        if (k == Keys.None) return false;
        vk = (ushort)k;
        scan = (ushort)Native.MapVirtualKey(vk, 0);
        return true;
    }

    public static string Pretty(Keys k)
    {
        switch (k)
        {
            case Keys.Oemcomma: return ",";
            case Keys.OemPeriod: return ".";
            case Keys.OemQuestion: return "/";
            case Keys.OemMinus: return "-";
            case Keys.Oemplus: return "=";
            case Keys.OemSemicolon: return ";";
            case Keys.OemQuotes: return "'";
            case Keys.OemOpenBrackets: return "[";
            case Keys.OemCloseBrackets: return "]";
            case Keys.OemPipe: return "\\";
            case Keys.Oemtilde: return "`";
            case Keys.Space: return "Space";
            case Keys.Escape: return "Esc";
            case Keys.Return: return "Enter";
            case Keys.Back: return "Backspace";
        }
        if (k >= Keys.D0 && k <= Keys.D9) return ((int)(k - Keys.D0)).ToString();
        return k.ToString();
    }

    public static Keys KeyFromName(string name)
    {
        name = name.Trim();
        if (name.Length == 0) return Keys.None;
        if (name.Length == 1)
        {
            char c = name[0];
            if (c >= '0' && c <= '9') return (Keys)((int)Keys.D0 + (c - '0'));
            if (c >= 'a' && c <= 'z') return (Keys)char.ToUpperInvariant(c);
            if (c >= 'A' && c <= 'Z') return (Keys)c;
            switch (c)
            {
                case ',': return Keys.Oemcomma;
                case '.': return Keys.OemPeriod;
                case '/': return Keys.OemQuestion;
                case '-': return Keys.OemMinus;
                case '=': return Keys.Oemplus;
                case ';': return Keys.OemSemicolon;
                case '\'': return Keys.OemQuotes;
                case '[': return Keys.OemOpenBrackets;
                case ']': return Keys.OemCloseBrackets;
                case '\\': return Keys.OemPipe;
                case '`': return Keys.Oemtilde;
            }
        }
        try
        {
            Keys k = (Keys)Enum.Parse(typeof(Keys), name, true);
            return k;
        }
        catch { }
        return Keys.None;
    }
}

// ------------------------------------------------------------------
//  档位名
// ------------------------------------------------------------------
static class Notch
{
    public const int Emergency = 1;
    public const int Neutral = 10;

    public static readonly string[] Names =
    {
        "无效", "非常", "B8", "B7", "B6", "B5", "B4", "B3", "B2", "B1",
        "中立", "P1", "P2", "P3", "P4", "P5"
    };

    public static string Name(int code)
    {
        if (code < 0 || code >= Names.Length) return "?";
        return Names[code];
    }
}

// ------------------------------------------------------------------
//  档位变化 → 动作序列（纯逻辑，便于测试）
// ------------------------------------------------------------------
static class Planner
{
    public static List<string> Build(int from, int to)
    {
        List<string> actions = new List<string>();
        if (from == to || from < 1 || to < 1) return actions;
        int dir = to > from ? 1 : -1;
        for (int c = from; c != to; c += dir)
        {
            int next = c + dir;
            if (next == Notch.Neutral) actions.Add("OFF");
            else if (next == Notch.Emergency) actions.Add("EMG");
            else if (c >= Notch.Neutral && next >= Notch.Neutral) actions.Add(dir > 0 ? "TUP" : "TDN");
            else if (c <= Notch.Neutral && next <= Notch.Neutral) actions.Add(dir > 0 ? "BDN" : "BUP");
            else actions.Add("?");
        }
        return actions;
    }
}
//  主窗体
// ------------------------------------------------------------------
class MapperForm : Form
{
    // 配置
    string targetProc = "";
    bool scopeWindow = true;
    bool enabled = true;
    int debounceMs = 80;
    int keyHoldMs = 40;
    int gapMs = 40;
    int offDelayMs = 50;
    string kBrakeUp = ".";
    string kBrakeDown = ",";
    string kTractionUp = "Z";
    string kTractionDown = "A";
    string kEmergency = "/";
    string kOffQ = "Q";
    string kOffM = "M";

    // 状态
    Ec1Device dev = new Ec1Device();
    Thread reader;
    volatile bool stopping = false;
    readonly object sync = new object();
    int pending = 0;
    int pendingSince = 0;
    int committed = -1;
    string lastButtons = "";
    string deviceText = "";
    readonly Queue<Action> sendQueue = new Queue<Action>();
    Thread sender;
    readonly object sendLock = new object();
    bool senderRun = true;

    // 控件
    Label lblDevice, lblNotch, lblButtons, lblTargetState;
    CheckBox chkEnable;
    TextBox tbBrakeUp, tbBrakeDown, tbTractionUp, tbTractionDown, tbEmergency, tbOffQ, tbOffM;
    NumericUpDown numDebounce, numHold, numGap, numOffDelay;
    ComboBox cmbTarget;
    ListBox lstLog;
    System.Windows.Forms.Timer tick;
    Button btnRefresh;
    Button btnScope;

    public MapperForm()
    {
        Text = "EC-1 Mapper  —  KATO EC-1 手柄转键盘";
        ClientSize = new Size(900, 640);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(700, 520);

        LoadConfig();

        BuildUi();
        StartSender();
        StartReader();

        tick = new System.Windows.Forms.Timer();
        tick.Interval = 25;
        tick.Tick += new EventHandler(OnTick);
        tick.Start();

        FormClosing += new FormClosingEventHandler(OnClosing);
    }

    // -------------------- 界面 --------------------
    void BuildUi()
    {
        TableLayoutPanel root = new TableLayoutPanel();
        root.Dock = DockStyle.Fill;
        root.ColumnCount = 2;
        root.RowCount = 2;
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        root.Margin = new Padding(0);
        Controls.Add(root);

        Panel left = new Panel();
        left.Dock = DockStyle.Fill;
        left.Margin = new Padding(0);
        left.Padding = new Padding(14);
        left.BackColor = Color.FromArgb(245, 245, 247);
        root.Controls.Add(left, 0, 0);

        lblDevice = new Label();
        lblDevice.SetBounds(12, 10, 270, 40);
        lblDevice.Text = "正在连接…";
        lblDevice.ForeColor = Color.DimGray;
        left.Controls.Add(lblDevice);

        Label l0 = new Label();
        l0.Text = "当前档位";
        l0.SetBounds(12, 56, 200, 18);
        l0.ForeColor = Color.DimGray;
        left.Controls.Add(l0);

        lblNotch = new Label();
        lblNotch.SetBounds(10, 74, 276, 64);
        lblNotch.Font = new Font("Microsoft YaHei", 34, FontStyle.Bold);
        lblNotch.ForeColor = Color.FromArgb(30, 90, 160);
        lblNotch.Text = "—";
        left.Controls.Add(lblNotch);

        lblButtons = new Label();
        lblButtons.SetBounds(12, 142, 270, 20);
        lblButtons.ForeColor = Color.Gray;
        lblButtons.Text = "键位: -";
        left.Controls.Add(lblButtons);

        chkEnable = new CheckBox();
        chkEnable.SetBounds(12, 172, 270, 24);
        chkEnable.Text = "启用映射（Ctrl+Alt+M 切换）";
        chkEnable.Checked = enabled;
        chkEnable.CheckedChanged += new EventHandler(OnEnableChanged);
        left.Controls.Add(chkEnable);

        Button btnSync = new Button();
        btnSync.SetBounds(12, 204, 130, 30);
        btnSync.Text = "同步到当前位置";
        btnSync.Click += new EventHandler(OnSync);
        left.Controls.Add(btnSync);

        Button btnTest = new Button();
        btnTest.SetBounds(152, 204, 130, 30);
        btnTest.Text = "试发中立宏";
        btnTest.Click += new EventHandler(OnTestOff);
        left.Controls.Add(btnTest);

        Label l1 = new Label();
        l1.Text = "默认预设：RUNNING TRAIN（走ル列車）\r\n手柄每走一档发一次键；\r\n到达中立时发 Q，隔 50ms 再发 M。\r\n换向手柄暂不映射。";
        l1.SetBounds(12, 242, 276, 92);
        l1.ForeColor = Color.Gray;
        left.Controls.Add(l1);

        lblTargetState = new Label();
        lblTargetState.SetBounds(12, 342, 270, 40);
        lblTargetState.ForeColor = Color.Gray;
        left.Controls.Add(lblTargetState);

        // ---- 右侧 ----
        Panel right = new Panel();
        right.Dock = DockStyle.Fill;
        right.Margin = new Padding(0);
        right.AutoScroll = true;
        root.Controls.Add(right, 1, 0);

        GroupBox gbKeys = new GroupBox();
        gbKeys.Text = "键位映射（点进输入框后直接按键盘即可录入）";
        gbKeys.SetBounds(8, 8, 490, 236);
        right.Controls.Add(gbKeys);

        tbBrakeUp = AddKeyRow(gbKeys, "制动增加（往 B8 方向）", kBrakeUp, 24);
        tbBrakeDown = AddKeyRow(gbKeys, "制动减少（往中立方向）", kBrakeDown, 54);
        tbTractionUp = AddKeyRow(gbKeys, "牵引增加（往 P5 方向）", kTractionUp, 84);
        tbTractionDown = AddKeyRow(gbKeys, "牵引减少（往中立方向）", kTractionDown, 114);
        tbEmergency = AddKeyRow(gbKeys, "紧急制动（进入非常）", kEmergency, 144);
        tbOffQ = AddKeyRow(gbKeys, "到达中立：第一个键", kOffQ, 174);
        tbOffM = AddKeyRow(gbKeys, "到达中立：第二个键", kOffM, 204);

        GroupBox gbOpt = new GroupBox();
        gbOpt.Text = "选项";
        gbOpt.SetBounds(8, 250, 490, 150);
        right.Controls.Add(gbOpt);

        Label la = new Label(); la.Text = "发送范围"; la.SetBounds(12, 22, 70, 20); gbOpt.Controls.Add(la);
        btnScope = new Button();
        btnScope.SetBounds(86, 18, 220, 28);
        btnScope.FlatStyle = FlatStyle.Flat;
        btnScope.Click += new EventHandler(OnScopeToggle);
        gbOpt.Controls.Add(btnScope);

        Label la2 = new Label(); la2.Text = "目标进程"; la2.SetBounds(12, 56, 70, 20); gbOpt.Controls.Add(la2);

        btnRefresh = new Button();
        btnRefresh.SetBounds(400, 20, 76, 24);
        btnRefresh.Text = "刷新";
        btnRefresh.Click += new EventHandler(OnRefreshWindows);
        gbOpt.Controls.Add(btnRefresh);

        cmbTarget = new ComboBox();
        cmbTarget.DropDownStyle = ComboBoxStyle.DropDown;
        cmbTarget.SetBounds(86, 52, 390, 24);
        gbOpt.Controls.Add(cmbTarget);

        Label lb = new Label(); lb.Text = "稳定判定"; lb.SetBounds(12, 84, 70, 20); gbOpt.Controls.Add(lb);
        numDebounce = AddNum(gbOpt, 86, 84, 60, 500, debounceMs, " ms");

        Label lc = new Label(); lc.Text = "按键按住"; lc.SetBounds(230, 84, 70, 20); gbOpt.Controls.Add(lc);
        numHold = AddNum(gbOpt, 300, 84, 10, 500, keyHoldMs, " ms");

        Label ld = new Label(); ld.Text = "按键间隔"; ld.SetBounds(12, 114, 70, 20); gbOpt.Controls.Add(ld);
        numGap = AddNum(gbOpt, 86, 114, 5, 500, gapMs, " ms");

        Label le = new Label(); le.Text = "中立间隔"; le.SetBounds(230, 114, 70, 20); gbOpt.Controls.Add(le);
        numOffDelay = AddNum(gbOpt, 300, 114, 0, 500, offDelayMs, " ms");

        GroupBox gbLog = new GroupBox();
        gbLog.Text = "动作日志";
        gbLog.SetBounds(8, 406, 490, 150);
        right.Controls.Add(gbLog);

        lstLog = new ListBox();
        lstLog.SetBounds(10, 20, 470, 120);
        lstLog.Font = new Font("Consolas", 9);
        gbLog.Controls.Add(lstLog);

        Button btnSave = new Button();
        btnSave.Text = "保存配置";
        btnSave.SetBounds(8, 562, 100, 30);
        btnSave.Click += new EventHandler(OnSave);
        right.Controls.Add(btnSave);

        Label lf = new Label();
        lf.Text = "配置文件：ec1_mapper.cfg（与本程序同目录）";
        lf.SetBounds(120, 568, 380, 20);
        lf.ForeColor = Color.Gray;
        right.Controls.Add(lf);
        UpdateScopeUi();

        Label foot = new Label();
        foot.Text = "© 2026 zdd131227";
        foot.Dock = DockStyle.Fill;
        foot.Margin = new Padding(0);
        foot.TextAlign = ContentAlignment.MiddleCenter;
        foot.ForeColor = Color.FromArgb(120, 120, 120);
        foot.BackColor = Color.FromArgb(246, 247, 249);
        foot.Font = new Font("Microsoft YaHei", 8.5f);
        root.Controls.Add(foot, 0, 1);
        root.SetColumnSpan(foot, 2);
    }

    TextBox AddKeyRow(GroupBox box, string label, string value, int y)
    {
        Label l = new Label();
        l.Text = label;
        l.SetBounds(14, y + 4, 210, 20);
        box.Controls.Add(l);

        TextBox tb = new TextBox();
        tb.SetBounds(230, y, 90, 24);
        tb.Text = value;
        tb.TextAlign = HorizontalAlignment.Center;
        tb.ReadOnly = true;
        tb.ShortcutsEnabled = false;
        tb.KeyDown += new KeyEventHandler(OnKeyCapture);
        box.Controls.Add(tb);

        Label hint = new Label();
        hint.Text = "按键盘录入";
        hint.SetBounds(326, y + 4, 150, 20);
        hint.ForeColor = Color.Silver;
        box.Controls.Add(hint);
        return tb;
    }

    NumericUpDown AddNum(Control parent, int x, int y, int min, int max, int val, string suffix)
    {
        NumericUpDown n = new NumericUpDown();
        n.SetBounds(x, y, 64, 24);
        n.Minimum = min;
        n.Maximum = max;
        n.Value = val;
        parent.Controls.Add(n);

        Label s = new Label();
        s.Text = suffix;
        s.SetBounds(x + 68, y + 4, 40, 20);
        parent.Controls.Add(s);
        return n;
    }

    // -------------------- 键位录入 --------------------
    void OnKeyCapture(object sender, KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        e.Handled = true;
        TextBox tb = (TextBox)sender;
        Keys k = e.KeyCode;
        if (k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu ||
            k == Keys.LWin || k == Keys.RWin || k == Keys.None)
            return;

        string s = "";
        if ((e.Modifiers & Keys.Control) == Keys.Control) s += "Ctrl+";
        if ((e.Modifiers & Keys.Alt) == Keys.Alt) s += "Alt+";
        if ((e.Modifiers & Keys.Shift) == Keys.Shift) s += "Shift+";
        tb.Text = s + Sender.Pretty(k);
    }

    // -------------------- 读取线程 --------------------
    void StartReader()
    {
        stopping = false;
        reader = new Thread(ReaderLoop);
        reader.IsBackground = true;
        reader.Start();
    }

    void ReaderLoop()
    {
        while (!stopping)
        {
            if (dev.Handle == IntPtr.Zero)
            {
                if (!dev.Open())
                {
                    deviceText = dev.Status;
                    Thread.Sleep(1200);
                    continue;
                }
                deviceText = dev.Status;
            }
            int read;
            if (!dev.ReadReport(out read))
            {
                dev.Close();
                committed = -1;
                deviceText = "设备已断开，正在重连…";
                Program.LogStartup("设备断开");
                Thread.Sleep(400);
                continue;
            }
            string btns;
            int code = dev.Decode(out btns);
            lock (sync)
            {
                lastButtons = btns;
                if (code > 0 && code != pending)
                {
                    pending = code;
                    pendingSince = Environment.TickCount;
                }
            }
        }
    }

    void OnTick(object sender, EventArgs e)
    {
        int code, since, from;
        string btns;
        lock (sync)
        {
            code = pending;
            since = pendingSince;
            btns = lastButtons;
        }
        lblDevice.Text = deviceText;
        lblButtons.Text = "键位: " + (btns.Length == 0 ? "-" : btns);

        if (code > 0 && code != committed && Environment.TickCount - since >= debounceMs)
        {
            from = committed;
            committed = code;
            lblNotch.Text = Notch.Name(code);
            Program.LogStartup("档位 " + (from > 0 ? Notch.Name(from) : "初始") + " -> " + Notch.Name(code));
            if (from > 0) ApplyTransition(from, code);
            else Log("已同步到 " + Notch.Name(code) + "（不发送按键）");
        }
        else if (code > 0 && code != committed)
        {
            lblNotch.Text = Notch.Name(code) + " …";
        }

        bool active = ScopeMatches();
        if (!scopeWindow)
        {
            lblTargetState.Text = "发送范围：全局\r\n不挑窗口，任何程序都发";
            lblTargetState.ForeColor = Color.FromArgb(20, 120, 50);
        }
        else
        {
            lblTargetState.Text = "目标窗口：" + (targetProc.Length == 0 ? "未选择" : targetProc)
                + "\r\n" + (targetProc.Length == 0 ? "不会发送按键" : (active ? "已激活" : "未激活"));
            lblTargetState.ForeColor = active ? Color.SeaGreen : Color.Gray;
        }
    }

    bool ScopeMatches()
    {
        if (!scopeWindow) return true;
        if (targetProc.Length == 0) return false;
        string fg = ForegroundProcess();
        return string.Equals(fg, targetProc, StringComparison.OrdinalIgnoreCase);
    }

    static string ForegroundProcess()
    {
        IntPtr h = Native.GetForegroundWindow();
        if (h == IntPtr.Zero) return "";
        uint pid;
        Native.GetWindowThreadProcessId(h, out pid);
        try
        {
            Process p = Process.GetProcessById((int)pid);
            return p.ProcessName + ".exe";
        }
        catch { return ""; }
    }

    // -------------------- 档位 → 按键 --------------------
    void ApplyTransition(int from, int to)
    {
        List<string> actions = Planner.Build(from, to);

        bool allowed = enabled && ScopeMatches();
        string head = Notch.Name(from) + " → " + Notch.Name(to) + "  ";
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < actions.Count; i++)
        {
            if (i > 0) sb.Append(' ');
            sb.Append(ActionLabel(actions[i]));
        }
        Log(head + (allowed ? "" : "（未激活/已停用，只记录不发送）") + "  [" + sb.ToString() + "]");
        Program.LogStartup(head + (allowed ? "" : "(未发送)") + "  [" + sb.ToString() + "]");
        if (!allowed) return;

        List<string> list = actions;
        Enqueue(delegate { PlayActions(list); });
    }

    string ActionLabel(string a)
    {
        switch (a)
        {
            case "TUP": return kTractionUp;
            case "TDN": return kTractionDown;
            case "BUP": return kBrakeUp;
            case "BDN": return kBrakeDown;
            case "EMG": return kEmergency;
            case "OFF": return "Q+M";
        }
        return "?";
    }

    void PlayActions(List<string> actions)
    {
        foreach (string a in actions)
        {
            switch (a)
            {
                case "TUP": Sender.Tap(kTractionUp, keyHoldMs); break;
                case "TDN": Sender.Tap(kTractionDown, keyHoldMs); break;
                case "BUP": Sender.Tap(kBrakeUp, keyHoldMs); break;
                case "BDN": Sender.Tap(kBrakeDown, keyHoldMs); break;
                case "EMG": Sender.Tap(kEmergency, keyHoldMs); break;
                case "OFF":
                    Sender.Tap(kOffQ, keyHoldMs);
                    Thread.Sleep(offDelayMs);
                    Sender.Tap(kOffM, keyHoldMs);
                    break;
            }
            Thread.Sleep(gapMs);
        }
    }

    void Enqueue(Action a)
    {
        lock (sendLock) { sendQueue.Enqueue(a); Monitor.Pulse(sendLock); }
    }

    void StartSender()
    {
        sender = new Thread(delegate ()
        {
            while (senderRun)
            {
                Action a = null;
                lock (sendLock)
                {
                    if (sendQueue.Count == 0) Monitor.Wait(sendLock, 200);
                    if (sendQueue.Count > 0) a = sendQueue.Dequeue();
                }
                if (a != null) { try { a(); } catch { } }
            }
        });
        sender.IsBackground = true;
        sender.Start();
    }

    void Log(string s)
    {
        if (lstLog == null) return;
        string line = DateTime.Now.ToString("HH:mm:ss") + "  " + s;
        if (lstLog.InvokeRequired)
        {
            try { lstLog.BeginInvoke(new Action(delegate { Log(s); })); } catch { }
            return;
        }
        lstLog.Items.Insert(0, line);
        while (lstLog.Items.Count > 200) lstLog.Items.RemoveAt(lstLog.Items.Count - 1);
    }

    // -------------------- 界面事件 --------------------
    void OnEnableChanged(object sender, EventArgs e)
    {
        enabled = chkEnable.Checked;
        Log(enabled ? "映射已启用" : "映射已暂停");
    }

    void OnScopeToggle(object sender, EventArgs e)
    {
        scopeWindow = !scopeWindow;
        UpdateScopeUi();
        Log(scopeWindow ? "发送范围：仅目标窗口" : "发送范围：全局（不限制窗口）");
    }

    void UpdateScopeUi()
    {
        if (btnScope == null) return;
        if (scopeWindow)
        {
            btnScope.Text = "仅目标窗口   （点一下切到全局）";
            btnScope.BackColor = Color.WhiteSmoke;
            btnScope.ForeColor = Color.FromArgb(40, 40, 40);
        }
        else
        {
            btnScope.Text = "全局，不挑窗口（点一下切回）";
            btnScope.BackColor = Color.FromArgb(214, 238, 214);
            btnScope.ForeColor = Color.FromArgb(20, 90, 40);
        }
        if (cmbTarget != null) cmbTarget.Enabled = scopeWindow;
    }

    void OnSync(object sender, EventArgs e)
    {
        int code;
        lock (sync) { code = pending; }
        if (code <= 0) { Log("当前无有效档位读数，无法同步"); return; }
        committed = code;
        lblNotch.Text = Notch.Name(code);
        Log("已同步到 " + Notch.Name(code) + "（不发送按键）");
    }

    void OnTestOff(object sender, EventArgs e)
    {
        Log("试发中立宏：" + kOffQ + " … " + kOffM);
        Enqueue(delegate
        {
            Sender.Tap(kOffQ, keyHoldMs);
            Thread.Sleep(offDelayMs);
            Sender.Tap(kOffM, keyHoldMs);
        });
    }

    void OnRefreshWindows(object sender, EventArgs e)
    {
        string cur = cmbTarget.Text;
        List<string> procs = new List<string>();
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Native.EnumWindows(delegate (IntPtr h, IntPtr p)
        {
            if (!Native.IsWindowVisible(h)) return true;
            int len = Native.GetWindowTextLength(h);
            if (len <= 0) return true;
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            try
            {
                string name = Process.GetProcessById((int)pid).ProcessName + ".exe";
                if (seen.Add(name)) procs.Add(name);
            }
            catch { }
            return true;
        }, IntPtr.Zero);
        procs.Sort();
        cmbTarget.Items.Clear();
        foreach (string s in procs) cmbTarget.Items.Add(s);
        if (cur.Length > 0) cmbTarget.Text = cur;
        Log("已刷新窗口列表，共 " + procs.Count + " 个进程");
    }

    void OnSave(object sender, EventArgs e)
    {
        ReadUiToConfig();
        SaveConfig();
        Log("配置已保存");
    }

    void ReadUiToConfig()
    {
        targetProc = cmbTarget.Text.Trim();
       enabled = chkEnable.Checked;
        debounceMs = (int)numDebounce.Value;
        keyHoldMs = (int)numHold.Value;
        gapMs = (int)numGap.Value;
        offDelayMs = (int)numOffDelay.Value;
        kBrakeUp = tbBrakeUp.Text.Trim();
        kBrakeDown = tbBrakeDown.Text.Trim();
        kTractionUp = tbTractionUp.Text.Trim();
        kTractionDown = tbTractionDown.Text.Trim();
        kEmergency = tbEmergency.Text.Trim();
        kOffQ = tbOffQ.Text.Trim();
        kOffM = tbOffM.Text.Trim();
    }

    // -------------------- 配置 --------------------
    string ConfigPath { get { return Path.Combine(Application.StartupPath, "ec1_mapper.cfg"); } }

    void LoadConfig()
    {
        if (!File.Exists(ConfigPath)) return;
        try
        {
            foreach (string raw in File.ReadAllLines(ConfigPath, Encoding.UTF8))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int i = line.IndexOf('=');
                if (i <= 0) continue;
                string k = line.Substring(0, i).Trim().ToLowerInvariant();
                string v = line.Substring(i + 1).Trim();
                switch (k)
                {
                    case "target": targetProc = v; break;
                    case "scope": scopeWindow = v != "global"; break;
                    case "enabled": enabled = v != "0"; break;
                    case "debounce": debounceMs = Int(v, 80); break;
                    case "keyhold": keyHoldMs = Int(v, 40); break;
                    case "gap": gapMs = Int(v, 40); break;
                    case "offdelay": offDelayMs = Int(v, 50); break;
                    case "k_brakeup": kBrakeUp = v; break;
                    case "k_brakedown": kBrakeDown = v; break;
                    case "k_tractionup": kTractionUp = v; break;
                    case "k_tractiondown": kTractionDown = v; break;
                    case "k_emergency": kEmergency = v; break;
                    case "k_offq": kOffQ = v; break;
                    case "k_offm": kOffM = v; break;
                }
            }
        }
        catch { }
    }

    static int Int(string s, int def)
    {
        int r;
        if (int.TryParse(s, out r)) return r;
        return def;
    }

    void SaveConfig()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("# EC-1 Mapper 配置");
        sb.AppendLine("# (c) 2026 zdd131227");
        sb.AppendLine("target=" + targetProc);
        sb.AppendLine("scope=" + (scopeWindow ? "window" : "global"));
        sb.AppendLine("enabled=" + (enabled ? "1" : "0"));
        sb.AppendLine("debounce=" + debounceMs);
        sb.AppendLine("keyhold=" + keyHoldMs);
        sb.AppendLine("gap=" + gapMs);
        sb.AppendLine("offdelay=" + offDelayMs);
        sb.AppendLine("k_brakeup=" + kBrakeUp);
        sb.AppendLine("k_brakedown=" + kBrakeDown);
        sb.AppendLine("k_tractionup=" + kTractionUp);
        sb.AppendLine("k_tractiondown=" + kTractionDown);
        sb.AppendLine("k_emergency=" + kEmergency);
        sb.AppendLine("k_offq=" + kOffQ);
        sb.AppendLine("k_offm=" + kOffM);
        File.WriteAllText(ConfigPath, sb.ToString(), new UTF8Encoding(false));
    }

    // -------------------- 热键 / 收尾 --------------------
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.RegisterHotKey(Handle, 1, Native.MOD_CONTROL | Native.MOD_ALT, (uint)Keys.M);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_HOTKEY && m.WParam.ToInt32() == 1)
        {
            chkEnable.Checked = !chkEnable.Checked;
            return;
        }
        base.WndProc(ref m);
    }

    void OnClosing(object sender, FormClosingEventArgs e)
    {
        try { Native.UnregisterHotKey(Handle, 1); } catch { }
        stopping = true;
        senderRun = false;
        lock (sendLock) { Monitor.Pulse(sendLock); }
        try { ReadUiToConfig(); SaveConfig(); } catch { }
        try { dev.Close(); } catch { }
    }
}
