// Interleaved wing cases. Kinks in adjacent skins deliberately miss each other.
// Each course has its own stagger, pitch, and direction of overlap.
void BakeCarapace(Sheet& s)
{
    struct Course {
        std::vector<Pt> fold;
        std::vector<int> joints;
        int rake;
    };
    const Course cases[] = {
        {{{0,-42},{308,-117},{425,-117},{512,-64},{778,-64},{1178,68},{1390,68},{1442,99},{1614,99},{1855,5},{N,-42}}, {81,564,850,1538}, 92},
        {{{0,194},{267,194},{363,153},{603,153},{822,282},{1132,282},{1460,382},{1557,382},{1893,194},{N,194}}, {265,744,1197,1658}, -83},
        {{{0,451},{361,569},{536,569},{871,431},{1031,431},{1293,559},{1769,559},{1818,530},{1901,530},{N,451}}, {111,460,933,1394,1810}, 54},
        {{{0,704},{213,704},{411,876},{683,876},{799,802},{972,802},{1356,674},{1594,674},{1756,760},{1940,760},{N,704}}, {209,522,815,1268,1710}, -118},
        {{{0,1014},{236,1069},{528,1069},{681,1144},{781,1144},{926,1038},{1173,1038},{1342,936},{1622,936},{1844,1014},{N,1014}}, {118,861,1429,1761}, 68},
        {{{0,1356},{238,1356},{493,1257},{632,1257},{909,1457},{1078,1457},{1411,1228},{1494,1228},{1631,1300},{1900,1300},{N,1356}}, {285,672,1080,1528,1899}, -66},
        {{{0,1682},{96,1682},{310,1557},{796,1557},{1060,1770},{1157,1770},{1349,1652},{1553,1652},{1705,1536},{1801,1536},{N,1682}}, {122,543,912,1457,1773}, 109}
    };
    constexpr int rows = sizeof(cases)/sizeof(*cases);
    auto fold = [&](int row, float x) {
        float u = x - N * std::floor(x/N);
        const auto& path = cases[row%rows].fold;
        Pt a = path[0];
        for (Pt b : path) {
            if (u < b.x) return a.y + (b.y-a.y) * (u-a.x)/(b.x-a.x) + (row/rows)*N;
            a = b;
        }
        return path[0].y + (row/rows)*N;
    };
    const Ink recess{48,33,39,28}, seat{85,74,93,75}, bright{189,183,141,182},
        bronze{166,161,247,98}, gunmetal{114,109,133,124}, bevel{159,157,135,93};
    std::mt19937 dice(0x1dfb7u);
    auto roll = [&](int n) { return int(dice()%n); };
    auto rivet = [&](float x,float y, bool brass = false) {
        s.disc(x,y,5,bevel);
        s.disc(x,y,4,recess);
        s.disc(x,y,2.7f,brass ? bronze : gunmetal);
        s.line(x-1,y+1,x+1,y-1,1.3f,recess);
    };

    // Cast shell, shaded down into the underlap. Measure in pixels along
    // the edge to keep the seal and contact lip independent of sheet size.
    for (int row=0; row<rows; ++row) {
        const auto& keys = cases[row].joints;
        int count = int(keys.size()), rake = cases[row].rake;
        for (int j=0; j<count; ++j) {
            const int x0=keys[j], x1=(j+1<count? keys[j+1] : keys[0]+N);
            float tone = 113+roll(39), camber=111+roll(24);
            bool brass = roll(3)==0;
            bool fluted = roll(3)==0;
            for (int x=x0-128; x<x1+128; ++x) {
                float a=fold(row,x), b=fold(row+1,x);
                float slope=(fold(row,x+24)-fold(row,x-24))/48;
                float unit=1/std::sqrt(1+slope*slope);
                for (int y=int(std::ceil(a)); y<b; ++y) {
                    float v=(y-a)/(b-a);
                    float inset=std::min(1.f,std::max(0.f,(v-.23f)*1.88f));
                    float u=x-x0-inset*rake;
                    if (u<0 || u>=x1-x0) continue;
                    float side=std::min(u,x1-x0-u);
                    float d=(y-a)*unit, back=b-y;
                    float lip=std::min(side,d-.42f*std::max(0.f,24-side));
                    float faceting=std::min({1.f,side/28,d/52,back/43});
                    float r=tone*(.73f+.27f*faceting+.13f*(.58f-v));
                    Ink p{r,camber+faceting*16,128,14};
                    if (d<42) p.r+=11;
                    if (d<26 && fluted) p=mix(p,gunmetal,.54f);
                    if (brass && d>10 && d<20) p=mix(bronze,p,.15f+.16f*v);
                    if (fluted && std::abs(d-30)<1.6f) p=seat;
                    if (!brass && !fluted && d>36 && d<39 && side>35) p=bevel;
                    if (d>54 && back>30 && side>16 && side<18) p=mix(p,seat,.55f);
                    if (lip<7) p=mix(p,bevel,.69f);
                    if (lip<4 || back<5) p=seat;
                    if (lip<2 || back<3) p=recess;
                    s.at(x,y)=p;
                }
            }
        }
    }

    // Vents, pivots, hinges, stamps, and bleed channels. Leave some skin
    // clear and avoid repeating the same hardware along either axis.
    const char* fittings[] = {"h.vc", "sp.h", "cvc.p", "h.pcV", ".vsh", "Vh.c.", "p.vhc"};
    for (int row=0; row<rows; ++row) {
        const auto& keys=cases[row].joints;
        int count=int(keys.size());
        for (int j=0; j<count; ++j) {
            float x0=keys[j], x1=j+1<count ? keys[j+1] : keys[0]+N;
            float x=(x0+x1+cases[row].rake)*.5f;
            float a=fold(row,x), b=fold(row+1,x);
            float y=(a+b)*.5f;
            int hand=(j+row)%2 ? 1 : -1;
            for (float f : {.10f,.17f,.82f,.90f}) {
                float u=x0+(x1-x0)*f;
                rivet(u,fold(row,u)+17, f<.12f && (j%2==1));
            }
            if ((row+j)%3==0) {
                // Over-centre clips pass through the gasket into the next skin.
                int clips=2+roll(3);
                for(int k=0;k<clips;k++) {
                    float u=x0+(x1-x0)*.39f+k*25;
                    float v=fold(row,u);
                    s.line(u,v-10,u,v+15,14,recess);
                    s.line(u,v-10,u,v+15,10,gunmetal);
                    s.box(u-5,v-6,u+5,v+6,bevel);
                    s.box(u-5,v+2,u+5,v+5,k==0?bronze:bright);
                    s.disc(u,v+14,3,seat);
                }
            }

            char type=fittings[row][j];
            if (type=='v' || type=='V') {
                // Radiator cassette: tapered shell, recessed channel and
                // a dark gap under each individually tipped folding vane.
                int fins=type=='V' ? 7 : 10+roll(4);
                float w=fins*8, h=std::min(55.f,(b-a)*.16f);
                auto pod=[&](float d,Ink fill){
                    float l=x-w-d, r=x+w+d;
                    float top=y-h-d, bottom=y+h+d;
                    s.poly({{l+23,top},{r-12,top},{r+12,top+22},{r-13,bottom-12},
                        {r-35,bottom},{l+2,bottom},{l-12,bottom-18},{l+2,top+17}},fill);
                };
                pod(13,seat); pod(10,bevel); pod(7,gunmetal); pod(3,type=='V'?bronze:bright); pod(0,recess);
                for (int k=1; k<fins; ++k) {
                    float u=x-w+k*16;
                    float rise=h-8-(k==1||k==fins-1?14:0);
                    s.line(u+11,y-rise,u-13,y+rise,11,seat);
                    s.line(u+10,y-rise,u-14,y+rise,7,bevel);
                    s.line(u+13,y-rise,u-11,y+rise,2,bright);
                    s.line(u-8,y+rise-12,u-11,y+rise,3,bronze);
                }
                rivet(x-w-16,y); rivet(x+w+16,y);
            } else if (type=='h') {
                // Split hinge bridging two socketed bases.
                y+=.06f*(b-a);
                s.line(x-63,y,x+63,y,44,seat);
                s.line(x-63,y,x+63,y,38,gunmetal);
                s.line(x-43,y,x+43,y,31,recess);
                for(int sign : {-1,1}) {
                    rivet(x+sign*64,y,true);
                    for(int k=0;k<3;k++) {
                        float u=x+sign*(9+k*18);
                        s.box(u-7,y-14,u+7,y+14,k==1?bronze:bevel);
                        s.box(u-7,y-14,u+7,y-9,seat);
                        s.box(u-7,y+2,u+7,y+6,bright);
                    }
                }
            } else if (type=='c') {
                for (int k=-1;k<=1;k++) {
                    float l=x-65+k*16, r=x+65+k*16, z=y+k*14;
                    s.line(l,z,r,z,10,bevel);
                    s.line(l,z,r,z,8,seat);
                    s.line(l,z,r,z,5,recess);
                    for (float t=l+8;t<r-5;t+=9) s.line(t,z-2,t+2,z+2,2,gunmetal);
                    s.line((l+r)*.5f-6,z,(l+r)*.5f+6,z,4,k==0?bronze:gunmetal);
                }
            } else if (type=='p') {
                // Recessed rotary fastener and retaining ears.
                for (int sign : {-1,1}) {
                    float u=x+sign*43;
                    s.line(x,y,u,y,28,recess);
                    s.line(x,y,u,y,22,bevel);
                    s.line(x,y,u,y,16,gunmetal);
                    rivet(u,y,true);
                }
                s.disc(x,y,35,recess); s.disc(x,y,31,bronze);
                s.disc(x,y,26,seat); s.disc(x,y,22,recess);
                s.disc(x,y,18,gunmetal);
                s.line(x-8,y+hand*8,x+8,y-hand*8,6,recess);
                s.line(x,y-27,x,y-14,3,bright);
            } else if (type=='s') {
                // Directional stamps cross the fold in three stepped teeth.
                for (int k=0; k<3; ++k) {
                    float l=x+hand*(k-1)*24;
                    s.poly({{l-15,y-34},{l+1,y-34},{l+16,y},{l-3,y+13}},k==0?bronze:bevel);
                }
            }
        }
    }
}
