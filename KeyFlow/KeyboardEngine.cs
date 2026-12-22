using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace KeyFlow;

// Early prototype: watches completed words and converts only when the converted
// candidate is in the bundled local dictionary. It deliberately does not guess
// on unknown words. Keyboard hook is active only while the user enables it.
internal sealed class KeyboardEngine : IDisposable
{
    private const int WH_KEYBOARD_LL = 13, WM_KEYDOWN = 0x0100, WM_SYSKEYDOWN = 0x0104;
    private const uint LLKHF_INJECTED = 0x10;
    private IntPtr hook;
    private HookProc? proc;
    private readonly StringBuilder buffer = new();
    private readonly HashSet<string> ru = new(StringComparer.OrdinalIgnoreCase) {
        "привет","пока","спасибо","пожалуйста","сегодня","завтра","работа","проект","программа","компьютер","текст","слово","раскладка","настройки","приложение","проверка","хорошо","почему","можно","нужно","сделать","начинаем","делать","мой","моя","это","как","что","для","все","всё","да","нет","я","ты","он","она","мы","они","и","не","на","в","с","по","к","из","за","от","до","при","или","но","если","уже","тут","там","быть","будет","есть","свой","новый","новая","очень","круто","красиво","быстро","умный","автоматически"
    };
    private readonly HashSet<string> en = new(StringComparer.OrdinalIgnoreCase) {
        "hello","hi","thanks","please","today","tomorrow","work","project","program","computer","text","word","keyboard","settings","application","check","good","why","can","need","make","start","my","this","that","how","what","for","all","yes","no","i","you","he","she","we","they","and","not","on","in","with","to","from","by","or","but","if","already","here","there","be","will","have","new","very","cool","beautiful","quickly","smart","automatic"
    };
    private static readonly Dictionary<char,char> Map = new() {
      ['q']='й',['w']='ц',['e']='у',['r']='к',['t']='е',['y']='н',['u']='г',['i']='ш',['o']='щ',['p']='з',['[']='х',[']']='ъ',
      ['a']='ф',['s']='ы',['d']='в',['f']='а',['g']='п',['h']='р',['j']='о',['k']='л',['l']='д',[';']='ж',['\'']='э',
      ['z']='я',['x']='ч',['c']='с',['v']='м',['b']='и',['n']='т',['m']='ь',[',']='б',['.']='ю',
      ['й']='q',['ц']='w',['у']='e',['к']='r',['е']='t',['н']='y',['г']='u',['ш']='i',['щ']='o',['з']='p',['х']='[',['ъ']=']',
      ['ф']='a',['ы']='s',['в']='d',['а']='f',['п']='g',['р']='h',['о']='j',['л']='k',['д']='l',['ж']=';',['э']='\'',
      ['я']='z',['ч']='x',['с']='c',['м']='v',['и']='b',['т']='n',['ь']='m',['б']=',',['ю']='.'
    };
    public void Start() { if (hook != IntPtr.Zero) return; proc = Callback; hook = SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(null), 0); }
    public void Stop() { if (hook != IntPtr.Zero) { UnhookWindowsHookEx(hook); hook = IntPtr.Zero; } buffer.Clear(); }
    private IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (wParam.ToInt32() == WM_KEYDOWN || wParam.ToInt32() == WM_SYSKEYDOWN))
        {
            var data = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            if ((data.flags & LLKHF_INJECTED) == 0)
            {
                int vk = (int)data.vkCode;
                if (vk == 0x20 || vk == 0x0D || vk == 0x09 || vk == 0xBE || vk == 0xBC)
                {
                    TryConvertWord();
                    buffer.Clear();
                }
                else if (vk == 0x08) { if (buffer.Length > 0) buffer.Length--; }
                else if (vk >= 0x30 && vk <= 0x5A || vk == 0xBA || vk == 0xBB || vk == 0xDB || vk == 0xDC || vk == 0xDD || vk == 0xDE)
                {
                    char c = GetChar(vk);
                    if (c != '\0') { if (buffer.Length < 40) buffer.Append(c); }
                }
                else if (vk == 0x1B) buffer.Clear();
            }
        }
        return CallNextHookEx(hook, nCode, wParam, lParam);
    }
    private static char GetChar(int vk)
    {
        byte[] state = new byte[256]; GetKeyboardState(state);
        var sb = new StringBuilder(8);
        if (ToUnicode((uint)vk, MapVirtualKey((uint)vk, 0), state, sb, sb.Capacity, 0) > 0 && sb.Length > 0) return sb[0];
        return '\0';
    }
    private void TryConvertWord()
    {
        string original = buffer.ToString();
        if (original.Length < 2 || original.Any(char.IsDigit)) return;
        string candidate = ConvertLayout(original);
        if (candidate == original) return;
        bool known = ru.Contains(candidate) || en.Contains(candidate);
        if (!known) return;
        for (int i = 0; i < original.Length; i++) SendKey(0x08);
        foreach (char c in candidate) SendUnicode(c);
    }
    private static string ConvertLayout(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char c in s)
        {
            char lower = char.ToLowerInvariant(c);
            if (!Map.TryGetValue(lower, out char mapped)) { sb.Append(c); continue; }
            sb.Append(char.IsUpper(c) ? char.ToUpperInvariant(mapped) : mapped);
        }
        return sb.ToString();
    }
    private static void SendKey(ushort vk) { INPUT[] input = { new() { type = 1, U = new INPUTUNION { ki = new KEYBDINPUT { wVk = vk } } }, new() { type = 1, U = new INPUTUNION { ki = new KEYBDINPUT { wVk = vk, dwFlags = 2 } } } }; SendInput(2, input, Marshal.SizeOf<INPUT>()); }
    private static void SendUnicode(char c) { INPUT[] input = { new() { type = 1, U = new INPUTUNION { ki = new KEYBDINPUT { wScan = c, dwFlags = 4 } } }, new() { type = 1, U = new INPUTUNION { ki = new KEYBDINPUT { wScan = c, dwFlags = 6 } } } }; SendInput(2, input, Marshal.SizeOf<INPUT>()); }
    public void Dispose() => Stop();
    private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] private struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public UIntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] private struct INPUT { public uint type; public INPUTUNION U; }
    [StructLayout(LayoutKind.Explicit)] private struct INPUTUNION { [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)] private struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public UIntPtr dwExtraInfo; }
    [DllImport("user32.dll", SetLastError=true)] private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet=CharSet.Auto)] private static extern IntPtr GetModuleHandle(string? lpModuleName);
    [DllImport("user32.dll")] private static extern bool GetKeyboardState(byte[] lpKeyState);
    [DllImport("user32.dll")] private static extern uint MapVirtualKey(uint uCode, uint uMapType);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern int ToUnicode(uint wVirtKey, uint wScanCode, byte[] lpKeyState, StringBuilder pwszBuff, int cchBuff, uint wFlags);
    [DllImport("user32.dll")] private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
}
