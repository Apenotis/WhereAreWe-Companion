// A Windows-only, dependency-free entry point for the portable Companion.
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <wchar.h>

#define PATH_CAP 32768
static WCHAR base_path[PATH_CAP];
static WCHAR program_dir[PATH_CAP];
static WCHAR program_exe[PATH_CAP];
static WCHAR child_args[PATH_CAP];

static int error_message(const WCHAR *message)
{
    MessageBoxW(NULL, message, L"WhereAreWe Companion", MB_OK | MB_ICONERROR);
    return 1;
}

// Preserve the rest of the original Windows command line verbatim, including
// quoting, so paths with spaces and opt-in profile arguments reach the app.
static const WCHAR *argument_tail(const WCHAR *p)
{
    BOOL quoted = FALSE;
    while (*p == L' ' || *p == L'\t') ++p;
    while (*p) {
        if (*p == L'"') quoted = !quoted;
        else if (!quoted && (*p == L' ' || *p == L'\t')) break;
        ++p;
    }
    return p;
}

int WINAPI wWinMain(HINSTANCE instance, HINSTANCE previous, PWSTR args, int show)
{
    (void)instance;
    (void)previous;
    (void)args;
    DWORD length = GetModuleFileNameW(NULL, base_path, ARRAYSIZE(base_path));
    if (length == 0 || length >= ARRAYSIZE(base_path))
        return error_message(L"Der Programmordner konnte nicht ermittelt werden.\nCould not find the application folder.");
    WCHAR *slash = wcsrchr(base_path, L'\\');
    if (!slash) return 1;
    *slash = L'\0';
    const WCHAR *tail = argument_tail(GetCommandLineW());
    if (wcslen(base_path) + wcslen(tail) + 40 >= ARRAYSIZE(child_args))
        return error_message(L"Der Programmpfad ist zu lang.\nThe application path is too long.");
    if (swprintf_s(program_dir, ARRAYSIZE(program_dir), L"%ls\\Programm", base_path) < 0 ||
        swprintf_s(program_exe, ARRAYSIZE(program_exe), L"%ls\\WhereAreWe.Wpf.exe", program_dir) < 0 ||
        swprintf_s(child_args, ARRAYSIZE(child_args), L"\"%ls\"%ls", program_exe,
            tail) < 0)
        return error_message(L"Der Programmpfad ist zu lang.\nThe application path is too long.");

    DWORD attributes = GetFileAttributesW(program_exe);
    if (attributes == INVALID_FILE_ATTRIBUTES || (attributes & FILE_ATTRIBUTE_DIRECTORY))
        return error_message(L"Bitte die ZIP vollst\u00E4ndig entpacken und den Ordner \u201EProgramm\u201C neben der EXE lassen.\nExtract the whole ZIP and keep the Programm folder next to the EXE.");

    STARTUPINFOW startup = { 0 };
    PROCESS_INFORMATION process = { 0 };
    startup.cb = sizeof(startup);
    // Propagate an explicitly requested startup visibility (e.g. background QA).
    startup.dwFlags = STARTF_USESHOWWINDOW;
    startup.wShowWindow = (WORD)show;
    if (!CreateProcessW(program_exe, child_args, NULL, NULL, FALSE, 0,
                        NULL, program_dir, &startup, &process))
        return error_message(L"Der Companion konnte nicht gestartet werden.\nThe Companion could not be started.");
    CloseHandle(process.hThread);
    CloseHandle(process.hProcess);
    return 0;
}
