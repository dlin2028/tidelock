// Iskur porcelain. Swept lines span the sheet, with expansion joints broken
// at different stations in each course. Both curves and tracks wrap exactly.
void BakeCeramic(Sheet& s)
{
    constexpr float tau = 6.28318530718f;
    const Ink groove{80,39,32,163}, shade{97,93,90,36}, light{158,170,128,0};
    const Ink metal{115,107,101,215}, shadow{72,54,13,160}, violet{130,128,232,18};
    const Ink glaze{146,140,128,0}, ink{103,128,60,0};
    struct Course {
        int y, skew;
        std::vector<int> breaks;
    };
    const Course rows[] = {
        {   0,  78, {113,522,844,1471,1811}},
        { 278, -56, {245,748,1090,1438}},
        { 494, 121, {77,658,1034,1340,1719}},
        { 840,  54, {323,982,1397,1774}},
        {1141, -87, {14,380,682,1142,1696}},
        {1381,  90, {172,718,1097,1729}},
        {1767,  46, {263,561,884,1214,1585,1919}}
    };
    auto edge = [&](int row,float x) {
        float t = tau*x/N;
        return rows[row%7].y + (row==7 ? N : 0)
            + 79*std::sin(t) + 38*std::sin(2*t + (row%7)*.77f);
    };
    for (int row = 0; row < 7; ++row) {
        const Course& r = rows[row];
        const auto &cut = r.breaks;
        int count = int(cut.size());
        auto end = [&](int k) { return k+1<count ? cut[k+1] : cut[0]+N; };
        for (int x=0; x<N; ++x) {
            float top=edge(row,x+.5f), bottom=edge(row+1,x+.5f);
            for (int y=int(std::ceil(top-.5f)); y<bottom-.5f; ++y) {
                float v = y+.5f-top, height=bottom-top;
                float f = v/height;
                float u = x+.5f - r.skew*(.33f*f+.67f*std::clamp(2.7f*f-.85f,0.f,1.f)-.5f);
                if (u<cut[0]) u+=N;
                if (u>=cut[0]+N) u-=N;
                int k=0;
                while (u>=end(k)) ++k;
                int id=(13*row+7*k)%31;
                float a=u-cut[k], b=end(k)-u, c=height-v;
                float d=std::min({a,b,v,c,(a+v-12.f-id%17)*.707f,(b+c-8.f-id%11)*.707f});
                // The shallow inset and lifted, polished lip catch the sun on
                // opposite sides. Faces have slight differences in glaze depth.
                float tone=114.f + (id*17)%25 + 5*f;
                tone -= 9.f*std::max(0.f,1.f-d/32.f);
                if (id%6==2 && a<52.f && d>10.f)
                    tone-=17.f*std::clamp((52.f-a)*.2f,0.f,1.f);
                Ink coat{tone,123.f+id%13,128,0};
                if (d < 0) coat=metal;
                else if (d < 1.65f) coat=groove;
                else if (d < 3.6f) coat=shade;
                else if (d < 5.6f) coat=light;
                else if (d < 12) coat=mix(light,coat,(d-5.6f)/6.4f);
                else if (id%3==1 && v<23 && a>38+v && b>18) {
                    if (v<16) coat=metal;
                    else if (v<21) coat=violet;
                } else if (id%4==2 && c<39 && a>36+c && b>60-c && b<206-c) {
                    if (c<15 || (c>31 && c<34)) coat=ink;
                    else if (c<28) coat=violet;
                } else if (id%3==0 && std::abs(c-19)<.9f && b>46 && a>18) coat=shade;
                s.at(x,y)=coat;
            }
        }
    }

    // Flush quarter-turn locks and their alignment witness lines.
    auto lock = [&](float x, float y, float radius) {
        s.disc(x,y,radius+1.5f,light);
        s.disc(x,y,radius,shadow);
        s.disc(x,y,radius*.74f,metal);
        s.line(x-.44f*radius,y+.21f*radius,x+.44f*radius,y-.21f*radius,1.8f,groove);
        s.line(x+radius,y-.5f*radius,x+1.7f*radius,y-.85f*radius,1.4f,ink);
    };
    auto plate = [&](float x,float y,float w,float h,float bevel,Ink fill) {
        s.poly({{x-w,y-h+bevel},{x-w+bevel,y-h},{x+w,y-h},{x+w,y+h-bevel},
                {x+w-bevel,y+h},{x-w,y+h}},fill);
    };
    // Small geometric serials and a split delta alignment symbol.
    auto legend = [&](float x,float y,int code) {
        s.poly({{x-5,y+7},{x+2,y-7},{x+7,y-7},{x,y+7}},ink);
        s.poly({{x+4,y+7},{x+9,y-3},{x+14,y+7}},violet);
        for(int i=0;i<6;++i) {
            float a=x+21+i*6;
            int bits=(code*19+i*13+i*code)%31;
            for(int j=0;j<4;++j)
                if(bits&(1<<j)) s.box(a,y-6+3*j,a+4,y-4+3*j,ink);
            s.line(a,y+9,a+3,y+9,1.5f,(bits&16) ? violet : shade);
        }
    };

    for (int row=0;row<7;++row) {
        const auto &cut=rows[row].breaks;
        for (int k=0;k<int(cut.size());++k) {
            float w=(k+1<int(cut.size()) ? cut[k+1] : cut[0]+N)-cut[k];
            int code=row*9+k*5;
            float x=cut[k]+w*.5f+(w-254)*((code*11%17)-8)*.045f;
            float h=edge(row+1,x)-edge(row,x);
            float y=edge(row,x)+.5f*h+(h-190)*((code*7%19)-9)*.036f;
            if (code%3==0 && h>245) legend(x-24,y-65,code);
            if (code%4==1 && w>345) lock(x-95,y+33,6);
            if (code%4==2 && w>345) lock(x+88,y-25,5);

            // A witness strip follows the curved upper shoulder. Short rows
            // of calibration ticks sit beside the replaceable thermal panels.
            if (code%3!=1) {
                float start=cut[k]+74;
                for (int j=0; j<6+code%12; ++j) {
                    float px=start+5*j, py=edge(row,px)+29;
                    s.line(px,py,px,py+(j%5==0 ? 11 : 5),2,j%5==0 ? violet : ink);
                }
            }

            switch (code%8) {
            case 5: {
                // Split louvres with deeply shadowed ceramic vanes.
                for (int j=0;j<7+(code%6);++j) {
                    float u=x-52+j*10, v=y+(j<2 ? 8 : 0);
                    s.line(u,v-27,u+16,y+20,8,shade);
                    s.line(u,v-26,u+16,y+19,6,shadow);
                    s.line(u+2,v-24,u+17,y+17,2,light);
                }
                break;
            }
            case 0: {
                // A porous titanium intake with a pressure-tight surround.
                float span=62+code%23;
                plate(x,y,span+9,30,21,light);
                plate(x,y,span+7,28,20,groove);
                plate(x,y,span+4,25,18,glaze);
                plate(x,y,span,21,16,metal);
                for(int j=-2;j<=2;j++)
                    for(float a=-span+6+(j&1)*4; a<span-4; a+=8) {
                        if(std::abs(a-j*4)>span-6) continue;
                        s.disc(x+a,y+7*j+1,2.9f,light);
                        s.disc(x+a,y+7*j,2.7f,shadow);
                    }
                for (int i=0;i<3;++i)
                    s.line(x+span-29+i*8,y+39,x+span-24+i*8,y+32,3,violet);
                break;
            }
            case 1: {
                // Inlaid sense lines come out of staggered feedthroughs.
                for(int i=0;i<2+code%4;++i) {
                    float u=x-90+15*i,v=y-20+7*i;
                    s.line(u,v,x-12-i*4,v,2,metal);
                    s.line(x-12-i*4,v,x+20-i*4,v+32,2,metal);
                    s.line(x+20-i*4,v+32,x+77-i*6,v+32,2,metal);
                    s.disc(u,v,4,shade);
                    s.disc(u,v,2,violet);
                    s.disc(x+77-i*6,v+32,2.8f,violet);
                }
                break;
            }
            case 6: {
                // Two glazed ports separated by a narrow thermal fuse.
                plate(x,y,64,23,19,metal);
                plate(x,y,60,19,16,shadow);
                for(int i=-1;i<=1;i+=2) {
                    plate(x+i*27,y,22,16,9,glaze);
                    lock(x+i*29,y,8);
                }
                s.box(x-2,y-16,x+2,y+16,violet);
                break;
            }
            case 2: {
                // Ceramic access shutters with a recessed asymmetric pull.
                float a=54+code%23;
                plate(x,y,a+8,49,30,light);
                plate(x,y,a+6,47,29,groove);
                plate(x,y,a+3,44,27,metal);
                plate(x,y,a,41,24,glaze);
                plate(x+a-18,y-16,9,19,6,groove);
                plate(x+a-18,y-17,6,14,5,metal);
                s.box(x+a-22,y-25,x+a-14,y-21,violet);
                lock(x-a+11,y+29,5);
                s.line(x-a+28,y-32,x-a+46,y-32,3,ink);
                if(code%3!=1) legend(x-33,y+10,code+7);
                break;
            }
            case 3: {
                // Keyed coupler with calibrated sectors.
                s.disc(x,y,43,light);
                s.disc(x,y,41,groove);
                s.disc(x,y,37,metal);
                s.disc(x,y,30,shadow);
                s.disc(x,y,26,glaze);
                for(int j=0;j<24;j++) {
                    float angle=tau*j/24, c=std::cos(angle), q=std::sin(angle);
                    float r=j%4==0 ? 53 : 48;
                    s.line(x+c*45,y+q*45,x+c*r,y+q*r,2,j%4==0 ? violet : ink);
                }
                lock(x,y,11);
                break;
            }
            case 4: legend(x-67,y+17,code+61); break;
            default: break;
            }
        }
    }
}
