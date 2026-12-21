#include "Channel.h"
int main(int argc, char** argv) try {
    auto dir = std::filesystem::absolute(argv[0]).parent_path();
#ifdef _WIN32
    auto id=std::to_string(GetCurrentProcessId());
    Channel c(id,true);
    auto path=(dir/"Child.exe").wstring();
    auto cmd=L"\""+path+L"\" "+std::wstring(id.begin(),id.end());
    STARTUPINFOW si{};
    si.cb=sizeof(si);
    PROCESS_INFORMATION pi{};
    if (!CreateProcessW(path.c_str(),cmd.data(),nullptr,nullptr,FALSE,
                        0,nullptr,nullptr,&si,&pi))
        throw std::runtime_error("Cannot launch Child.exe");
    CloseHandle(pi.hThread);
#else
    auto id=std::to_string(getpid());
    Channel c(id,true);
    auto pid=fork();
    if(pid<0) throw std::runtime_error("Cannot fork");
    if(!pid) {
        execl((dir/"Child").c_str(),"Child",id.c_str(),(char*)nullptr);
        _exit(127);
    }
#endif
    std::memcpy(c.data,"Privet ot Parent",sizeof("Privet ot Parent"));
    std::cout<<"Parent wrote: "<<c.data<<std::endl;
    c.send(Channel::Message);
    c.wait(Channel::Reply);
    std::cout<<"Parent received: "<<c.data<<std::endl;
    c.send(Channel::Done);
#ifdef _WIN32
    DWORD code=1;
    WaitForSingleObject(pi.hProcess,10000);
    GetExitCodeProcess(pi.hProcess,&code);
    CloseHandle(pi.hProcess);
    return int(code);
#else
    int status=0;
    return waitpid(pid,&status,0)==pid && WIFEXITED(status) ? WEXITSTATUS(status) : 1;
#endif
} catch (const std::exception& e) {
    std::cerr<<e.what()<<std::endl;
    return 1;
}
