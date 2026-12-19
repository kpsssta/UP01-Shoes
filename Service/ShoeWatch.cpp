#include <windows.h>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <string>
#pragma comment(lib, "Advapi32.lib")

namespace fs = std::filesystem;
wchar_t serviceName[] = L"ShoeWatch";
SERVICE_STATUS_HANDLE handle = nullptr;
HANDLE stopEvent = nullptr;
fs::path root;

bool inspect(std::ostream& out)
{
    SYSTEMTIME now{};
    GetLocalTime(&now);
    out << now.wYear << '-' << now.wMonth << '-' << now.wDay << ' '
        << now.wHour << ':' << now.wMinute << ':' << now.wSecond;
    bool ok = true;
    for (auto file : {L"images/picture.png", L"images/Icon.png", L"Styles.xaml", L"db/schema.sql", L"ShoeRules.dll"})
    {
        std::error_code error;
        if (!fs::is_regular_file(root / file, error))
        {
            out << " missing: " << fs::path(file).string();
            ok = false;
        }
    }
    out << (ok ? " OK" : " ERROR") << std::endl;
    return ok;
}

void report(DWORD state, DWORD code = NO_ERROR)
{
    SERVICE_STATUS status{};
    status.dwServiceType = SERVICE_WIN32_OWN_PROCESS;
    status.dwCurrentState = state;
    status.dwWin32ExitCode = code;
    status.dwControlsAccepted = state == SERVICE_RUNNING ? SERVICE_ACCEPT_STOP : 0;
    SetServiceStatus(handle, &status);
}

void WINAPI control(DWORD command)
{
    if (command == SERVICE_CONTROL_STOP)
    {
        report(SERVICE_STOP_PENDING);
        SetEvent(stopEvent);
    }
}

void WINAPI run(DWORD, LPWSTR*)
{
    handle = RegisterServiceCtrlHandlerW(serviceName, control);
    if (!handle) return;
    report(SERVICE_START_PENDING);
    stopEvent = CreateEventW(nullptr, TRUE, FALSE, nullptr);
    if (!stopEvent) return report(SERVICE_STOPPED, GetLastError());
    std::ofstream log(root / L"ShoeWatch.log", std::ios::app);
    if (!log)
    {
        CloseHandle(stopEvent);
        return report(SERVICE_STOPPED, ERROR_ACCESS_DENIED);
    }
    report(SERVICE_RUNNING);
    do
    {
        inspect(log);
    } while (WaitForSingleObject(stopEvent, 60000) == WAIT_TIMEOUT);
    CloseHandle(stopEvent);
    report(SERVICE_STOPPED);
}

int wmain(int argc, wchar_t** argv)
{
    wchar_t path[32768]{};
    if (!GetModuleFileNameW(nullptr, path, 32768)) return 2;
    root = fs::path(path).parent_path();
    if (argc == 2 && std::wstring(argv[1]) == L"--once")
        return inspect(std::cout) ? 0 : 1;
    SERVICE_TABLE_ENTRYW table[] = {{serviceName, run}, {nullptr, nullptr}};
    return StartServiceCtrlDispatcherW(table) ? 0 : int(GetLastError());
}
