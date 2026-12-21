#include "Channel.h"
int main(int argc, char** argv) try {
    if(argc!=2) throw std::invalid_argument("Usage: Child <channel>");
    Channel c(argv[1],false);
    c.wait(Channel::Message);
    std::cout<<"Child received: "<<c.data<<std::endl;
    std::memcpy(c.data,"Privet ot Child",sizeof("Privet ot Child"));
    c.send(Channel::Reply);
    c.wait(Channel::Done);
    return 0;
} catch(const std::exception& e) {
    std::cerr<<e.what()<<std::endl;
    return 1;
}
