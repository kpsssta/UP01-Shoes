#pragma once
#include <iostream>
#include <string>
#include <stdexcept>
#include <cstring>
#include <filesystem>
#ifdef _WIN32
#include <windows.h>
#else
#include <fcntl.h>
#include <semaphore.h>
#include <unistd.h>
#include <sys/mman.h>
#include <sys/wait.h>
#include <cerrno>
#endif

struct Channel {
    enum Signal { Message, Reply, Done };
    char *data = nullptr;
    std::string name;
    bool owner;
#ifdef _WIN32
    HANDLE block = nullptr;
    HANDLE events[3]{};
#else
    int block = -1;
    sem_t* events[3]{};
#endif
    Channel(std::string id, bool create) : owner(create) {
        if(id.empty() || id.find_first_not_of("0123456789") != std::string::npos)
            throw std::invalid_argument("Invalid channel");
#ifdef _WIN32
        name = "Local\\Shoes" + id;
        block = create ? CreateFileMappingA(INVALID_HANDLE_VALUE, nullptr,
            PAGE_READWRITE, 0, 256, name.c_str())
            : OpenFileMappingA(FILE_MAP_WRITE, FALSE, name.c_str());
        if (!block || (create && GetLastError()==ERROR_ALREADY_EXISTS))
            throw std::runtime_error("Mapping failed");
        data = (char*)MapViewOfFile(block, FILE_MAP_WRITE, 0, 0, 256);
#else
        name = "/shoe" + id;
        block = shm_open(name.c_str(), create ? O_CREAT|O_EXCL|O_RDWR : O_RDWR, 0600);
        if (block < 0 || (create && ftruncate(block,256)))
            throw std::runtime_error("Mapping failed");
        data = (char*)mmap(nullptr,256,PROT_READ|PROT_WRITE,MAP_SHARED,block,0);
        if (data==MAP_FAILED) data=nullptr;
#endif
        if (!data) throw std::runtime_error("Buffer unavailable");
        for (int i=0;i<3;i++) {
            auto key=name+"_"+std::to_string(i);
#ifdef _WIN32
            events[i] = create ? CreateEventA(nullptr,FALSE,FALSE,key.c_str())
                : OpenEventA(EVENT_MODIFY_STATE|SYNCHRONIZE,FALSE,key.c_str());
            if (!events[i]) throw std::runtime_error("Event unavailable");
#else
            events[i]=sem_open(key.c_str(), create ? O_CREAT|O_EXCL : 0,0600,0);
            if (events[i]==SEM_FAILED) throw std::runtime_error("Semaphore failed");
#endif
        }
    }
    void send(Signal i) {
#ifdef _WIN32
        if (!SetEvent(events[i])) throw std::runtime_error("Signal failed");
#else
        if (sem_post(events[i])) throw std::runtime_error("Signal failed");
#endif
    }
    void wait(Signal i) {
#ifdef _WIN32
        if (WaitForSingleObject(events[i],10000)!=WAIT_OBJECT_0)
            throw std::runtime_error("Timeout");
#else
        timespec t{};
        clock_gettime(CLOCK_REALTIME,&t);
        t.tv_sec+=10;
        while(sem_timedwait(events[i],&t))
            if(errno!=EINTR) throw std::runtime_error("Timeout");
#endif
    }
    ~Channel() {
#ifdef _WIN32
        for(auto event: events) CloseHandle(event);
        UnmapViewOfFile(data);
        CloseHandle(block);
#else
        for(int i=0;i<3;i++) {
            sem_close(events[i]);
            if(owner) sem_unlink((name+"_"+std::to_string(i)).c_str());
        }
        munmap(data,256);
        close(block);
        if(owner) shm_unlink(name.c_str());
#endif
    }
};
