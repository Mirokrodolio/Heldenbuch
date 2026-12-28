#include <windows.h>
#include <string.h>

#define ANZAHL 22
static const char* const Namen[ANZAHL] = {
    "AcquireDDThreadLock", "CompleteCreateSysmemSurface", "D3DParseUnknownCommand", "DDGetAttachedSurfaceLcl", "DDInternalLock", "DDInternalUnlock", "DSoundHelp",
    "DirectDrawCreate", "DirectDrawCreateClipper", "DirectDrawCreateEx", "DirectDrawEnumerateA", "DirectDrawEnumerateExA", "DirectDrawEnumerateExW", "DirectDrawEnumerateW",
    "DllCanUnloadNow", "DllGetClassObject", "GetDDSurfaceLocal", "GetOLEThunkData", "GetSurfaceFromDC", "RegisterSpecialCase", "ReleaseDDThreadLock", "SetAppCompatData" };

static HMODULE Selbst;
static HMODULE VonWindows;
static FARPROC Ziele[ANZAHL];
static volatile LONG GearOffen;

static void GearLaden(void)
{
    wchar_t pfad[MAX_PATH]; DWORD n, alt;
    if (InterlockedExchange(&GearOffen, 0) == 0) return;
    n = GetModuleFileNameW(Selbst, pfad, MAX_PATH);
    if (n == 0 || n >= MAX_PATH) return;
    while (n > 0 && pfad[n - 1] != L'\\') n--;
    if (n + 15 > MAX_PATH) return;
    lstrcpyW(pfad + n, L"SacredGear.dll");
    if (GetFileAttributesW(pfad) == INVALID_FILE_ATTRIBUTES) return;
    SetThreadErrorMode(SEM_FAILCRITICALERRORS | SEM_NOOPENFILEERRORBOX, &alt);
    LoadLibraryW(pfad);
    SetThreadErrorMode(alt, NULL);
}

static FARPROC __cdecl Holen(int i)
{
    GearLaden();
    if (Ziele[i] == NULL)
    {
        if (VonWindows == NULL)
        {
            wchar_t pfad[MAX_PATH]; UINT n = GetSystemDirectoryW(pfad, MAX_PATH);
            if (n > 0 && n + 11 < MAX_PATH) { lstrcpyW(pfad + n, L"\\ddraw.dll"); VonWindows = LoadLibraryW(pfad); }
        }
        if (VonWindows != NULL) Ziele[i] = GetProcAddress(VonWindows, Namen[i]);
    }
    return Ziele[i];
}

static HRSRC   (WINAPI* EchtFind)(HMODULE, LPCSTR, LPCSTR);
static HGLOBAL (WINAPI* EchtLoad)(HMODULE, HRSRC);
static DWORD   (WINAPI* EchtSize)(HMODULE, HRSRC);
static BYTE* Text; static DWORD TextLaenge;

static BYTE* Lies(const char* pfad, DWORD* laenge)
{
    BYTE* p = NULL; DWORD n, da = 0; HANDLE f = CreateFileA(pfad, GENERIC_READ, FILE_SHARE_READ, NULL, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, NULL);
    if (f == INVALID_HANDLE_VALUE) return NULL;
    n = GetFileSize(f, NULL);
    if (n != INVALID_FILE_SIZE && n >= 4 && n < (64u << 20)) p = (BYTE*)HeapAlloc(GetProcessHeap(), HEAP_ZERO_MEMORY, n + 2);
    if (p != NULL && (!ReadFile(f, p, n, &da, NULL) || da != n)) { HeapFree(GetProcessHeap(), 0, p); p = NULL; }
    CloseHandle(f); *laenge = n; return p;
}

static void Sprache(char* s)
{
    static const char Alle[] = "US DE FR SP IT PL HU JP VC RU CZ"; DWORD n = 0, i, a, e; BYTE* t = Lies("Settings.cfg", &n);
    lstrcpyA(s, "DE");
    if (t == NULL) return;
    for (i = 0; i < n; i = e + 1)
    {
        for (e = i; e < n && t[e] != '\n'; e++) { }
        while (i < e && t[i] <= ' ') i++;
        if (e - i < 10 || memcmp(t + i, "LANGUAGE", 8) != 0) continue;
        for (a = i + 8; a < e && t[a] <= ' '; a++) { }
        if (a >= e || t[a] != ':') continue;
        for (a++; a < e && t[a] <= ' '; a++) { }
        if (a + 2 > e || (a + 2 < e && t[a + 2] > ' ')) continue;
        for (i = 0; i + 1 < sizeof Alle; i += 3) if (t[a] == (BYTE)Alle[i] && t[a + 1] == (BYTE)Alle[i + 1]) { s[0] = (char)t[a]; s[1] = (char)t[a + 1]; }
        break;
    }
    SecureZeroMemory(t, n); HeapFree(GetProcessHeap(), 0, t);
}

static BOOL Heil(const BYTE* p, DWORD n)
{
    const DWORD* z = (const DWORD*)p; DWORD i, k = z[0];
    if (k == 0 || k > (n - 4) / 16) return FALSE;
    for (i = 0; i < k; i++)
        if ((i > 0 && z[1 + 4 * i] <= z[4 * i - 3]) || z[2 + 4 * i] > n - 4 || z[4 + 4 * i] > n - 4 - z[2 + 4 * i]) return FALSE;
    return TRUE;
}

static BOOL TextHolen(void)
{
    char pfad[] = ".\\SCRIPTS\\DE\\global.res", s[4]; DWORD n = 0, i; WORD v = 0x45AD, *w; BYTE* p;
    if (Text != NULL) return TRUE;
    Sprache(s); pfad[10] = s[0]; pfad[11] = s[1];
    p = Lies(pfad, &n);
    if (p == NULL) return FALSE;
    if (!Heil(p, n)) { HeapFree(GetProcessHeap(), 0, p); return FALSE; }
    if (n & 1) n++;
    for (w = (WORD*)p, i = 0; i < n / 2; i++) v = w[i] = (WORD)(w[i] ^ v);
    TextLaenge = n; Text = p; return TRUE;
}

static HRSRC WINAPI Find(HMODULE m, LPCSTR name, LPCSTR art)
{
    GearLaden();
    if (name == MAKEINTRESOURCEA(107) && (ULONG_PTR)art > 0xFFFF && strcmp(art, "BINARY") == 0 && m == GetModuleHandleW(NULL) && TextHolen()) return (HRSRC)Text;
    return EchtFind(m, name, art);
}
static HGLOBAL WINAPI Load(HMODULE m, HRSRC r) { return Text != NULL && r == (HRSRC)Text ? (HGLOBAL)Text : EchtLoad(m, r); }
static DWORD WINAPI Size(HMODULE m, HRSRC r) { return Text != NULL && r == (HRSRC)Text ? TextLaenge : EchtSize(m, r); }

static FARPROC* Eintrag(const char* name)
{
    BYTE* b = (BYTE*)GetModuleHandleW(NULL); const IMAGE_NT_HEADERS32* nt = (const IMAGE_NT_HEADERS32*)(b + ((const IMAGE_DOS_HEADER*)b)->e_lfanew);
    DWORD va = nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT].VirtualAddress; const IMAGE_IMPORT_DESCRIPTOR* d;
    if (va == 0) return NULL;
    for (d = (const IMAGE_IMPORT_DESCRIPTOR*)(b + va); d->Name != 0; d++)
    {
        const DWORD* n; FARPROC* z;
        if (d->OriginalFirstThunk == 0 || _stricmp((const char*)(b + d->Name), "kernel32.dll") != 0) continue;
        for (n = (const DWORD*)(b + d->OriginalFirstThunk), z = (FARPROC*)(b + d->FirstThunk); *n != 0; n++, z++)
            if ((*n & IMAGE_ORDINAL_FLAG32) == 0 && strcmp((const char*)(b + *n + 2), name) == 0) return z;
    }
    return NULL;
}
static void Setze(FARPROC* z, FARPROC neu) { DWORD alt; if (VirtualProtect(z, sizeof *z, PAGE_READWRITE, &alt)) { *z = neu; VirtualProtect(z, sizeof *z, alt, &alt); } }

static void TexteAnbieten(void)
{
    FARPROC *f = Eintrag("FindResourceA"), *l = Eintrag("LoadResource"), *s = Eintrag("SizeofResource");
    if (f == NULL || l == NULL || s == NULL) return;
    *(FARPROC*)&EchtFind = *f; *(FARPROC*)&EchtLoad = *l; *(FARPROC*)&EchtSize = *s;
    Setze(l, (FARPROC)Load); Setze(s, (FARPROC)Size); Setze(f, (FARPROC)Find);
}

#define EINGANG(i) __declspec(naked) void Eingang##i(void) { __asm { push ecx } __asm { push edx } __asm { push i } __asm { call Holen } __asm { add esp, 4 } __asm { pop edx } __asm { pop ecx } __asm { jmp eax } }
EINGANG(0)  EINGANG(1)  EINGANG(2)  EINGANG(3)  EINGANG(4)  EINGANG(5)  EINGANG(6)  EINGANG(7)  EINGANG(8)  EINGANG(9)  EINGANG(10)
EINGANG(11) EINGANG(12) EINGANG(13) EINGANG(14) EINGANG(15) EINGANG(16) EINGANG(17) EINGANG(18) EINGANG(19) EINGANG(20) EINGANG(21)

static BOOL ImSpiel(void)
{
    wchar_t pfad[MAX_PATH]; DWORD n = GetModuleFileNameW(NULL, pfad, MAX_PATH);
    if (n == 0 || n >= MAX_PATH) return FALSE;
    while (n > 0 && pfad[n - 1] != L'\\') n--;
    return lstrcmpiW(pfad + n, L"sacred.exe") == 0;
}

static BOOL CodeLesbar(void)
{
    const BYTE* b = (const BYTE*)GetModuleHandleW(NULL);
    const IMAGE_NT_HEADERS32* nt = (const IMAGE_NT_HEADERS32*)(b + ((const IMAGE_DOS_HEADER*)b)->e_lfanew);
    const IMAGE_SECTION_HEADER* s = IMAGE_FIRST_SECTION(nt); DWORD start = nt->OptionalHeader.AddressOfEntryPoint; WORD i;
    for (i = 0; i < nt->FileHeader.NumberOfSections; i++, s++)
        if (start >= s->VirtualAddress && start - s->VirtualAddress < s->Misc.VirtualSize) return memcmp(s->Name, ".text", 6) == 0;
    return FALSE;
}

BOOL WINAPI DllMain(HINSTANCE dll, DWORD grund, LPVOID x)
{
    (void)x;
    if (grund == DLL_PROCESS_ATTACH)
    {
        Selbst = dll; DisableThreadLibraryCalls(dll);
        if (ImSpiel()) { GearOffen = 1; TexteAnbieten(); if (CodeLesbar()) GearLaden(); }
    }
    return TRUE;
}
