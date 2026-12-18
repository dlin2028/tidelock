// Dark backing structure. Valve blocks and manifolds sit below the ribs.
// Channels have deeper, oil-darkened walls than ordinary expansion joints.
void BakeMachinery(Sheet& s)
{
    const Ink pit{55,38,12,0}, black{73,78,78,3}, iron{111,121,123,12},
        web{145,149,129,24}, rolled{159,167,128,67}, silver{192,181,130,183},
        bronze{156,143,226,82}, oil{61,112,95,11};
    std::mt19937 generator(4328);
    auto pick = [&](int n){return int(generator()%n);};
    auto bolt = [&](float x,float y,float r=6) {
        s.disc(x,y,r+1,black);
        s.disc(x,y,r*.79f,rolled);
        s.disc(x,y,r*.58f,silver);
        s.disc(x,y,r*.32f,pit);
    };
    auto joint = [&](std::initializer_list<Pt> points,float scale) {
        Pt a=*points.begin();
        for (Pt b:points) {
            s.line(a.x,a.y,b.x,b.y,scale*28,black,.19f);
            s.line(a.x,a.y,b.x,b.y,scale*10,rolled);
            s.line(a.x,a.y,b.x,b.y,scale*6,black);
            s.line(a.x,a.y,b.x,b.y,scale*3,pit);
            float length=std::hypot(b.x-a.x,b.y-a.y);
            if(length>108){
                for(int i=0;i<2;++i){
                    float t=(20+13*i)/length;
                    float side=(i?1:-1)*(11+scale*4)/length;
                    bolt(a.x+t*(b.x-a.x)+side*(b.y-a.y),a.y+t*(b.y-a.y)-side*(b.x-a.x),5);
                }
            }
            a=b;
        }
    };
    // The long profiles cross both texture boundaries. Stagger changes in
    // elevation to avoid a uniform horizontal register on the belly of a hull.
    joint({{0,275},{289,275},{357,207},{942,207},{1017,282},{1255,282},{1377,160},
           {1566,160},{1681,275},{N,275}},1);
    joint({{0,854},{418,854},{590,682},{1215,682},{1360,827},{1733,827},
           {1800,760},{1964,760},{2011,854},{N,854}},1.6f);
    joint({{0,1096},{593,1096},{661,1028},{1225,1028},{1395,1198},{1800,1198},
           {1902,1096},{N,1096}},.84f);
    joint({{0,1706},{461,1706},{548,1619},{772,1619},{843,1690},{1161,1690},
           {1224,1753},{1894,1753},{1941,1706},{N,1706}},1.25f);
    joint({{971,1690},{971,2284}},1);
    joint({{1612,1753},{1612,2254}},.92f);
    joint({{510,207},{510,762}},.87f);
    joint({{1324,213},{1324,357},{1286,395},{1286,753}},1.15f);
    joint({{608,1620},{608,1081}},1);
    joint({{1264,1753},{1264,1067}},.8f);

    // A stepped lightening cutout, with a milled outer edge and a second
    // recessed ledge. Leave a mechanical land for fasteners at each end.
    auto socket = [&](float x,float y,float w,float h,float chamfer){
        auto inset = [&](float d, Ink ink) {
            float l=x+d, b=y+d, r=x+w-d, t=y+h-d, c=chamfer-.58f*d;
            s.poly({{l+c,b},{r-c,b},{r,b+c},{r,t-c},{r-c,t},{l+c,t},{l,t-c},{l,b+c}},ink);
        };
        inset(-3,black); inset(0,rolled); inset(4,web);
        inset(11,iron); inset(15,black); inset(20,pit);
        for(int i=0;i<2;++i)
            for(int j=0;j<2;++j)
                bolt(x+(i?w-8:8),y+(j?h-chamfer-12:chamfer+12),4.8f);
    };

    // Hydraulic bundles follow two different doglegs. Layered sweeps round
    // the tubes. Crimp sleeves and retaining straps project above the jackets.
    auto conduit = [&](float x,float y,float width,int count,float offset) {
        float height=84+count*25+std::abs(offset);
        socket(x,y,width,height,33);
        for (int i=0;i<count;++i) {
            float cy=y+51+i*25+std::max(0.f,-offset);
            float bend=x+width*.43f+(offset>0?-1:1)*i*11;
            float end=bend+std::abs(offset)+12;
            Ink jacket=i%3==0?iron:(i%3==1?Ink{126,103,128,42}:Ink{80,110,117,4});
            auto pipe = [&](float r,Ink c,float dy) {
                float a=cy+dy,b=a+offset;
                s.line(x+32,a,bend,a,r,c);
                s.line(bend,a,end,b,r,c);
                s.line(end,b,x+width-32,b,r,c);
            };
            pipe(22,black,0); pipe(17,jacket,0);
            pipe(9,mix(jacket,rolled,.35f),-1);
            pipe(3,mix(jacket,silver,.48f),-3);
            for(int dir:{-1,1}){
                float a=dir<0?x+55:x+width-55, b=cy+(dir>0?offset:0);
                s.box(a-23,b-11,a+23,b+11,iron);
                s.box(a-19,b-7,a+19,b+7,web);
                s.box(a+7*dir,b-10,a+13*dir,b+10,silver);
                for(int k=-12;k<=0;k+=4)
                    s.box(a+k*dir,b-10,a+(k+2)*dir,b+10,black);
                if(i==count-2) s.box(a+32*dir,b-8,a+37*dir,b+8,bronze);
            }
        }
        for(float t:{.23f,.77f}){
            float a=x+width*t;
            s.box(a-19,y-3,a+19,y+height+3,black);
            s.box(a-14,y-5,a+14,y+height+5,rolled);
            s.box(a-10,y-2,a+10,y+height+2,iron);
            s.box(a-8,y+21,a+8,y+height-21,web);
            bolt(a,y+8); bolt(a,y+height-8);
        }
    };
    conduit(64,-93,812,5,58);
    conduit(1348,1310,970,7,-83);

    auto radiator = [&](float x,float y,float w,float h,int bays,int pitch) {
        socket(x,y,w,h,35);
        float span=(w-68)/bays;
        for(int i=0;i<bays;++i){
            float a=x+34+span*i,b=a+span;
            s.box(a-5,y+28,a+4,y+h-28,iron);
            for (float j=y+35; j<y+h-40; j+=pitch){
                s.box(a+4,j,b-6,j+pitch*.7f,black);
                s.box(a+4,j+3,b-6,j+pitch*.65f,iron);
                s.box(a+4,j+3,b-6,j+5,rolled);
                s.box(a+6,j+5,a+11,j+pitch*.69f,web);
            }
            if(i%2) bolt(a,y+h-42,5);
        }
    };
    radiator(587,310,597,272,3,18);
    radiator(-96,1159,598,114,4,12);
    radiator(1726,-200,226,374,1,25);
    radiator(696,1151,161,377,1,13);

    // A split casting has reinforced seats, retaining ring, grease nipples
    // and a pinion with the teeth sunk into the surrounding oil bath.
    auto bearing = [&](float x,float y,float r,int teeth) {
        s.disc(x,y,r+7,black); s.disc(x,y,r+2,rolled);
        s.disc(x,y,r-2,web); s.disc(x,y,r-8,iron);
        s.disc(x,y,r*.76f,black); s.disc(x,y,r*.67f,pit);
        for(int i=0;i<teeth;++i){
            float a=i*6.2831853f/teeth, c=r*std::cos(a), d=r*std::sin(a);
            float width=1.66f*r/teeth;
            s.line(x+c*.48f,y+d*.48f,x+c*.595f,y+d*.595f,width,rolled);
            if(i%3==0) bolt(x+c*.865f,y+d*.865f,r*.053f);
        }
        s.disc(x,y,r*.54f,rolled); s.disc(x,y,r*.50f,black);
        s.disc(x,y,r*.452f,iron); s.disc(x,y,r*.42f,web);
        s.disc(x,y,r*.33f,iron); s.disc(x,y,r*.28f,black);
        s.disc(x,y,r*.25f,silver); s.disc(x,y,r*.21f,web);
        s.disc(x,y,r*.17f,iron); s.disc(x,y,r*.118f,pit);
        for(int i=-5;i<=4;++i){
            float a=i*.05f,c=r*std::cos(a),d=r*std::sin(a);
            float t=i%5?.817f:.78f;
            s.line(x+c*t,y+d*t,x+c*.84f,y+d*.84f,2,bronze);
        }
    };
    bearing(1553,483,175,36);
    bearing(1850,610,75,21);
    bearing(1114,1322,93,24);
    bearing(1139,8,69,15);

    // Deep pressed ribs in welded doublers interrupt the runs of dark steel.
    auto rib = [&](float x,float y,float w,float h) {
        s.line(x,y,x+w,y+h,55,black,.48f);
        s.line(x,y,x+w,y+h,42,rolled);
        s.line(x,y,x+w,y+h,36,iron);
        s.line(x,y,x+w,y+h,21,web);
        s.line(x,y,x+w,y+h,9,rolled);
        for(int i=0;i<2;++i) bolt(x+w*i,y+h*i,9);
    };
    rib(71,350,341,344); rib(243,349,169,169); rib(60,500,246,249);
    rib(116,977,301,0); rib(623,784,537,0);
    rib(1331,-189,0,301); rib(1421,-189,0,301);
    rib(435,1356,0,192); rib(318,1356,0,192);
    rib(961,1466,205,88);
    rib(1502,926,317,0);
    // Short alignment keys, locking tabs and pairs of inspection holes.
    auto key = [&](float x,float y,int slots) {
        float w=slots*18+60;
        s.line(x,y,x+w,y,37,black);
        s.line(x,y,x+w,y,31,rolled);
        s.line(x,y,x+w,y,25,iron);
        s.line(x+19,y,x+w-19,y,19,pit);
        for(int i=0;i<slots;++i){
            float l=x+30+18*i;
            s.box(l,y-10,l+10,y+10,web);
            s.box(l,y-5,l+10,y-2,i==0 ? bronze : silver);
        }
        bolt(x+2,y); bolt(x+w-2,y);
    };
    key(491,1803,5); key(1056,1815,2); key(1486,1034,6);
    key(712,914,3); key(72,738,2); key(642,610,6); key(1933,367,3);
    for(Pt p:std::vector<Pt>{{154,369},{529,1410},{1249,101},{1460,775},{647,1775},
                             {934,1556},{1840,1100},{1052,935},{966,1147},{126,1813}}) {
        for(int side:{-1,1}) {
            float x=p.x+side*17;
            s.disc(x,p.y,13,black);
            s.disc(x,p.y,11,rolled);
            s.disc(x,p.y,8,iron);
            s.disc(x,p.y,6,pit);
        }
    }
    // Small variations in finish from separate passes of the rolling mill.
    for(int y=0;y<N;++y) {
        float band=(pick(49)-24)*.09f;
        for(int x=0;x<N;++x){
            Ink& p=s.at(x,y);
            if (p.g!=128 || p.r!=128) continue;
            float u=6.2831853f*x/N,v=6.2831853f*y/N;
            p.r+=band+5*std::cos(3*u-v)+3*std::sin(7*u+2*v);
            p.a+=5+5*std::cos(7*v+.6f*std::sin(8*u));
        }
    }
    // Narrow lubricating streaks accumulate at a few low points of the slots.
    for (int i=0; i<4200; ++i) {
        int x=pick(N),y=pick(N);
        if(s.at(x,y).g>88 || s.at(x,y-13).g<107) continue;
        float length=30+pick(112);
        for(int j=0; j<length; ++j){
            float t=1-j/length;
            s.disc(x+std::sin(j*.06f),y-j,1+6*t,oil,.036f*t);
        }
    }
}
