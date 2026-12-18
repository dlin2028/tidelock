// GEU. Rolled plate under drab paint, bolted field repairs, recessed cooler banks.
// One centimetre of gap at model scale is .64 texel. The cutting map wraps
// at the edges so even a full 32 m section has no rectangular perimeter seam.
void BakeField(Sheet& s)
{
    const Ink gasket{54,47,56,16}, slot{25,30,18,45}, steel{169,165,128,199},
        iron{101,100,102,121}, olive{126,131,128,5}, edge{158,154,128,28},
        stencil{229,132,128,0}, amber{179,132,246,8}, ink{55,129,60,15};
    std::mt19937 rng(419);
    auto rand = [&](int n){return int(rng() % n);};

    // Each seam is a continuous cut with a chamfer, a rolled edge, and a gasket.
    // Adjacent rows of fasteners stop short of bends and welded sections.
    auto bolt = [&](float x, float y) {
        s.disc(x,y,5,gasket);
        s.disc(x,y,3.4f,steel);
        s.disc(x,y,1.65f,iron);
    };
    auto cut = [&](std::initializer_list<Pt> corners) {
        Pt a = *corners.begin();
        for (auto b : corners) {
            float dx=b.x-a.x, dy=b.y-a.y;
            float len=std::hypot(dx,dy);
            if (len==0) continue;
            s.line(a.x,a.y,b.x,b.y,23,iron,.19f);
            s.line(a.x,a.y,b.x,b.y,10,edge);
            s.line(a.x,a.y,b.x,b.y,6,iron);
            s.line(a.x,a.y,b.x,b.y,3.8f,gasket);
            if (len>150) {
                int side=rand(2)*2-1;
                if (rand(4)) {
                    int count=int(len/112)+1;
                    for(int j=0;j<count;j++){
                        float u=(28+(len-56)*j/(count-1))/len;
                        bolt(a.x+u*dx+side*dy*14/len,a.y+u*dy-side*dx*14/len);
                    }
                } else {
                    for(int j=19;j<len-20;j+=4){
                        float x=a.x+j*dx/len+side*dy*4/len, y=a.y+j*dy/len-side*dx*4/len;
                        s.disc(x,y,3,mix(edge,steel,rand(10)*.1f),.72f);
                    }
                }
            }
            a=b;
        }
    };
    cut({{0,152},{368,152},{456,64},{986,64},{1052,130},{1534,130},{1614,210},{1830,210},{1888,152},{N,152}});
    cut({{0,628},{245,628},{302,571},{577,571},{693,687},{1018,687},{1090,615},{1304,615},{1380,539},{1666,539},{1755,628},{N,628}});
    cut({{0,1050},{300,1050},{396,1146},{906,1146},{960,1200},{1350,1200},{1464,1086},{1900,1086},{1936,1050},{N,1050}});
    cut({{0,1744},{44,1744},{152,1636},{538,1636},{610,1564},{1220,1564},{1330,1674},{1780,1674},{1850,1744},{N,1744}});
    cut({{178,1636},{178,1860},{258,1940},{258,N+152}});
    cut({{836,1564},{836,1650},{782,1704},{782,N+64}});
    cut({{1414,1674},{1414,1900},{1482,1968},{1482,N+130}});
    cut({{313,152},{313,232},{254,291},{254,483},{302,531},{302,571}});
    cut({{772,64},{772,212},{690,294},{690,684}});
    cut({{1284,130},{1284,615}});
    cut({{551,571},{551,822},{493,880},{493,1146}});
    cut({{1184,615},{1184,815},{1106,893},{1106,1200}});
    cut({{1680,553},{1680,966},{1734,1020},{1734,1086}});
    cut({{148,1050},{148,1390},{96,1442},{96,1692}});
    cut({{708,1146},{708,1220},{758,1270},{758,1564}});
    cut({{1464,1086},{1464,1674}});
    cut({{1776,1086},{1776,1170},{1858,1252},{1858,1744}});

    // Dye connected sheets independently, including panels crossing the texture origin.
    std::vector<int> fill;
    for (int i=0; i<N*N; ++i) {
        if(s.at(i%N,i/N).g!=128) continue;
        Ink paint{float(103+rand(53)),float(129+rand(10)),128,float(rand(25))};
        auto flood = [&](int x,int y) {
            Ink& p=s.at(x,y);
            if(p.g!=128) return;
            p=paint;
            fill.push_back(((y+N)%N)*N+(x+N)%N);
        };
        flood(i%N,i/N);
        while (!fill.empty()) {
            int index=fill.back(),x=index%N,y=index/N;
            fill.pop_back();
            flood(x-1,y); flood(x+1,y); flood(x,y-1); flood(x,y+1);
        }
    }

    // Removable modules have double-lipped octagonal frames, interrupted clamping
    // bars and different pitch on the mounting studs and the serviceable fasteners.
    auto bevel = [&](float x,float y,float w,float h,float c,Ink base) {
        s.poly({{x+c,y},{x+w-c,y},{x+w,y+c},{x+w,y+h-c},{x+w-c,y+h},{x+c,y+h},{x,y+h-c},{x,y+c}},base);
    };
    auto casing = [&](float x,float y,float w,float h,Ink panel) {
        auto rim = [&](float d,Ink col) {
            bevel(x+d,y+d,w-2*d,h-2*d,22-d*.6f,col);
        };
        rim(0,iron); rim(3,slot); rim(8,steel); rim(10,edge); rim(14,panel);
        for(float u : {x+25,x+w-25})
            for(float v : {y+21,y+h-21}) bolt(u,v);
    };
    auto louver = [&](float x,float y,float w,float h,int banks) {
        casing(x,y,w,h,olive);
        bevel(x+18,y+29,w-36,h-58,8,iron);
        bevel(x+21,y+32,w-42,h-64,6,slot);
        for(float v=y+37;v<y+h-40;v+=13) {
            s.box(x+23,v,x+w-23,v+8,iron);
            s.box(x+23,v+4,x+w-23,v+8,olive);
            s.line(x+24,v+8,x+w-24,v+8,2,steel);
        }
        for(int j=1;j<banks;j++){
            float u=x+20+(w-40)*j/banks;
            s.box(u-6,y+28,u+6,y+h-28,gasket);
            s.box(u-4,y+25,u+4,y+h-25,edge);
            bolt(u,y+18);
            bolt(u,y+h-18);
        }
    };
    auto hinge = [&](float x,float y) {
        bevel(x-21,y-19,42,38,5,gasket);
        bevel(x-19,y-16,38,32,4,olive);
        for (float u : {x-12,x+12}) bolt(u,y);
        s.box(x-6,y-22,x+6,y+22,iron);
        s.box(x-3,y-22,x+3,y+22,steel);
        for (float v : {y-13,y+10}) s.box(x-6,v,x+6,v+3,gasket);
    };
    auto handle = [&](float x,float y) {
        bevel(x,y,56,26,7,edge);
        bevel(x+2,y+2,52,22,5,slot);
        s.box(x+10,y+10,x+46,y+16,steel);
        s.box(x+14,y+14,x+42,y+16,iron);
        bolt(x+9,y+13); bolt(x+47,y+13);
    };
    auto hatch = [&](float x,float y,float w,float h) {
        casing(x,y,w,h,edge);
        bevel(x+33,y+34,w-66,h-68,16,iron);
        bevel(x+37,y+38,w-74,h-76,14,olive);
        for (float v : {y+48,y+h-48}) {
            hinge(x+6,v);
            bevel(x+w-24,v-9,36,18,3,gasket);
            s.box(x+w-19,v-5,x+w+8,v+5,steel);
            s.box(x+w-15,v-5,x+w-5,v+5,amber);
        }
        handle(x+w-103,y+h*.5f-13);
    };
    auto caution = [&](float x,float y,int n) {
        s.box(x-4,y-2,x+30*n+9,y+18,ink);
        for(int j=0;j<n;j++,x+=30)
            s.poly({{x,y},{x+15,y},{x+25,y+16},{x+10,y+16}},amber);
    };
    auto port = [&](float x,float y) {
        s.disc(x,y,73,iron);
        s.disc(x,y,70,slot);
        s.disc(x,y,64,steel);
        s.disc(x,y,61,edge);
        for(int i=0;i<12;i++){
            float a=i*.52359878f;
            bolt(x+53*std::cos(a),y+53*std::sin(a));
        }
        s.disc(x,y,43,gasket);
        s.disc(x,y,39,iron);
        s.disc(x,y,36,olive);
        s.box(x-15,y-6,x+15,y+6,gasket);
        s.box(x-12,y-4,x+12,y+4,steel);
        s.box(x-4,y+39,x+4,y+62,amber);
    };
    auto filler = [&](float x,float y) {
        // Six-sided locking plug with a recessed crossbar and a witness mark.
        auto hex = [&](float r,Ink color) {
            float h=.8660254f*r;
            s.poly({{x-r,y},{x-r*.5f,y+h},{x+r*.5f,y+h},
                {x+r,y},{x+r*.5f,y-h},{x-r*.5f,y-h}},color);
        };
        hex(56,iron); hex(52,slot); hex(47,steel); hex(44,olive);
        for(int j=0;j<6;j++) {
            float a=j*1.04719755f;
            bolt(x+35*std::cos(a),y+35*std::sin(a));
        }
        hex(25,iron); hex(22,slot);
        s.line(x-10,y-6,x+10,y+6,10,iron);
        s.line(x-10,y-5,x+10,y+7,5,steel);
        s.box(x-3,y+19,x+3,y+44,amber);
    };
    auto lift = [&](float x,float y) {
        // Forged lifting eye folds into a rectangular well with a keeper at one end.
        bevel(x,y,126,76,16,iron);
        bevel(x+3,y+3,120,70,14,edge);
        bevel(x+8,y+8,110,60,11,gasket);
        bevel(x+11,y+11,104,54,9,slot);
        for(float u : {x+24,x+102}) {
            s.box(u-7,y+16,u+7,y+52,iron);
            s.box(u-4,y+19,u+4,y+48,steel);
            bolt(u,y+43);
        }
        bevel(x+20,y+15,86,15,5,steel);
        s.box(x+28,y+24,x+98,y+30,iron);
        s.box(x+43,y+15,x+83,y+28,amber);
        bevel(x+54,y+44,18,24,4,olive);
        bolt(x+63,y+54);
    };

    // Numbered inspection covers. Stencilled marks use unbroken paint height.
    auto number = [&](float x,float y,int digit,float r) {
        const int mask[]={0x77,0x24,0x6b,0x6d,0x3c,0x5d,0x5f,0x64,0x7f,0x7d};
        for(int i=0;i<7;i++){
            if (!(mask[digit] & (1<<i))) continue;
            float v=y+(i/3)*7*r;
            if (i%3==0) s.box(x+r,v,x+8*r,v+2*r,stencil);
            else{
                float u=i%3==1 ? x : x+7*r;
                s.box(u,v+2.4f*r,u+2*r,v+6.6f*r,stencil);
            }
        }
    };
    auto placard = [&](float x,float y) {
        s.box(x,y,x+66,y+26,ink);
        s.box(x+3,y+3,x+13,y+23,amber);
        for(int row=0;row<4;row++){
            float u=x+17;
            while (u<x+57) {
                float w=1+rand(7);
                s.box(u,y+4+row*5,u+w,y+6+row*5,stencil);
                u+=w+2;
            }
        }
    };

    // Radiator and service group
    louver(-114,238,292,296,3);
    louver(350,203,272,149,2);
    handle(361,479); handle(558,479);
    casing(835,208,313,363,olive);
    for(int j=0;j<3;j++) {
        float x=879+84*j;
        bevel(x,249,55,224,12,iron);
        bevel(x+5,254,45,214,10,edge);
        bevel(x+8,257,39,208,9,olive);
    }
    caution(869,503,8);
    hinge(839,370); hinge(1144,370);
    placard(1193,539);
    hatch(1372,244,288,219);
    number(1433,328,2,3);
    number(1468,328,7,3);
    filler(1814,390);
    // Faded alignment marks between release pins.
    s.poly({{1770,468},{1797,441},{1827,441},{1800,468}},amber,.68f);
    s.poly({{1812,468},{1839,441},{1852,441},{1825,468}},amber,.46f);

    // Deck above the transmission trench
    lift(-40,790);
    // Split upward chevron, cut from two masks to leave a bare centre line.
    for(int side : {-1,1}) {
        float u=203+side*4,v=203+side*46;
        s.poly({{u,873},{v,841},{v,823},{u,855}},stencil,.69f);
        s.poly({{u,845},{v,813},{v,804},{u,836}},stencil,.43f);
    }
    s.box(165,790,241,795,amber,.72f);
    casing(353,684,144,90,olive);
    handle(397,714);
    hatch(593,781,322,263);
    placard(647,937);
    for(float x : {650,680,710}) s.box(x,832,x+16,854,stencil,.48f);
    for(int i=0;i<3;i++) {
        float x=988+i*27;
        bevel(x,768,19,238,9,edge);
        bevel(x+2,770,15,234,7,iron);
        bevel(x+4,772,11,230,5,gasket);
    }
    casing(1264,734,349,184,olive);
    for (float x : {1297,1402,1507}) {
        bevel(x,770,72,105,7,iron);
        bevel(x+3,773,66,99,5,gasket);
        for (float v : {786,808,830,852}) s.box(x+5,v,x+67,v+8,steel);
    }
    handle(1266,964); handle(1553,964);
    placard(1765,691);
    caution(1765,733,4);

    // Skirt armor, scavenging ports and a field repair plate
    hatch(238,1205,319,323);
    port(366,1366);
    louver(826,1269,477,222,4);
    caution(906,1508,10);
    handle(1523,1224);
    handle(1643,1224);
    casing(1512,1360,199,214,iron);
    for(int i=0;i<6;i++) {
        float y=1390+i*25;
        bevel(1547,y,129,17,6,slot);
        s.box(1555,y+3,1668,y+6,steel);
    }
    for(float y : {1160,1515}) {
        bevel(1944,y,130,60,14,iron);
        handle(1983,y+17);
    }

    // Narrow outriggers and flush quick-release catches
    for (int i=0;i<2;i++) {
        float x=327+i*220;
        casing(x,1740,184,276,olive);
        hinge(x+92,1748);
        handle(x+64,1952);
        bevel(x+43,1790,98,119,19,iron);
        bevel(x+48,1795,88,109,17,edge);
    }
    placard(909,1630);
    // Paired coolant couplings sit inside a single armoured socket.
    bevel(1168,1790,193,86,16,iron);
    bevel(1172,1794,185,78,12,slot);
    for (float x : {1216,1312}) {
        s.disc(x,1833,28,steel);
        s.disc(x,1833,25,iron);
        s.disc(x,1833,21,gasket);
        bevel(x-14,1819,28,28,8,edge);
        s.box(x-8,1830,x+8,1836,iron);
    }
    s.box(1254,1792,1274,1874,olive);
    bolt(1264,1803); bolt(1264,1863);
    s.box(1177,1887,1247,1897,amber);
    s.box(1281,1887,1351,1897,stencil,.73f);
    number(951,1815,0,4);
    number(1001,1815,3,4);
    s.box(947,1898,1041,1907,stencil);
    louver(1565,1805,289,302,2);
    caution(1877,1846,5);

    // Oil collects around recessed fasteners and between the cooler fins.
    // Abrasion on the proud lips exposes short, broken stretches of metal.
    for (int y=0;y<N;y++)
    for (int x=0;x<N;x++) {
        Ink& p=s.at(x,y);
        float stain=0;
        for (int d : {2,6,11}) {
            float low=std::min({s.at(x-d,y).g,s.at(x+d,y).g,s.at(x,y-d).g,s.at(x,y+d).g});
            stain+=std::max(0.f,117-low)/(1.f+.14f*d);
        }
        if (stain==0) continue;
        p.r*=1-std::min(.32f,stain*.003f);
        if (p.g>=149 && p.b==128 && rand(100)<35) {
            p.a=std::min(255.f,p.a+119);
            p.r+=30;
        }
    }
}
