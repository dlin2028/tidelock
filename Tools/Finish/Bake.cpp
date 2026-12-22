#include "Sheet.h"
#include "Emitters.h"
#include "Field.h"
#include "Carapace.h"
#include "Ceramic.h"
#include "Grown.h"
#include "Abrasion.h"
#include "Machinery.h"
#include <fstream>
#include <stdexcept>
#include <string>
#include <zlib.h>

using Bytes = std::vector<unsigned char>;
void word(std::ostream& out, uint32_t v) {
    for (int i=24; i>=0; i-=8) out.put(char(v >> i));
}
void chunk(std::ostream& out, const char* name, const Bytes& data) {
    word(out, data.size());
    out.write(name,4);
    auto crc = crc32(0,reinterpret_cast<const Bytef*>(name),4);
    if (!data.empty()) {
        out.write(reinterpret_cast<const char*>(data.data()),data.size());
        crc = crc32(crc,data.data(),data.size());
    }
    word(out,crc);
}

void bake(const std::string& path, void (*draw)(Sheet&)) {
    Sheet s;
    draw(s);
    Bytes rows;
    rows.reserve((N*4+1)*N);
    for (int y=N-1; y>=0; --y) {
        rows.push_back(1);
        std::array<int,4> prev{};
        for (int x=0; x<N; ++x) {
            Ink p=s.at(x,y);
            int i=0;
            for (float channel : {p.r,p.g,p.b,p.a}) {
                if (!std::isfinite(channel)) throw std::runtime_error("Invalid material channel");
                int value=int(std::clamp(channel+.5f,0.f,255.f));
                rows.push_back(value-prev[i]);
                prev[i++]=value;
            }
        }
    }
    uLongf size=compressBound(rows.size());
    Bytes data(size);
    if (compress2(data.data(),&size,rows.data(),rows.size(),6)!=Z_OK) throw std::runtime_error("PNG compression failed");
    data.resize(size);
    std::ofstream out(path,std::ios::binary);
    out.exceptions(std::ios::failbit | std::ios::badbit);
    out.write("\211PNG\r\n\032\n",8);
    chunk(out,"IHDR",{0,0,N>>8,N&255, 0,0,N>>8,N&255, 8,6,0,0,0});
    chunk(out,"IDAT",data);
    chunk(out,"IEND",{});
}

int main(int argc, char** argv) {
    if (argc==3 && std::string(argv[1])=="--emitters") {
        bake(argv[2],Emitters::bakeAtlas);
        return 0;
    }
    if (argc!=2) return 2;
    std::string root=argv[1];
    bake(root+"/Field.png",BakeField);
    bake(root+"/Carapace.png",BakeCarapace);
    bake(root+"/Ceramic.png",BakeCeramic);
    bake(root+"/Grown.png",BakeGrown);
    bake(root+"/Abrasion.png",BakeAbrasion);
    bake(root+"/Machinery.png",BakeMachinery);
}
