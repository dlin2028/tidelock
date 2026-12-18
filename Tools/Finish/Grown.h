// Xebyll carapace. Build on a torus so both the calcified lips and the
// much finer rings continue across all four edges of the slab.
void BakeGrown(Sheet& s)
{
    std::mt19937 rng(0x1759a23u);
    auto random = [&] { return (rng() >> 8) * (1.f / 16777216.f); };
    auto wrap = [](float d) { return d - N * std::floor(.5f + d / N); };
    auto sq = [](float x) { return x * x; };
    auto smooth = [](float a, float b, float x) {
        float v = std::clamp((x-a)/(b-a), 0.f, 1.f);
        return v*v*(3-2*v);
    };

    // Independent scales of slow bending, chipped edges and fibrous grain.
    // Each octave uses a whole number of cells across the sheet.
    auto noise = [](float x, float y, int nx, int ny, unsigned seed) {
        x *= float(nx)/N;
        y *= float(ny)/N;
        int i = int(std::floor(x)), j = int(std::floor(y));
        float u = x-i, v = y-j;
        u *= u*(3-2*u);
        v *= v*(3-2*v);
        auto h = [=](int a, int b) {
            unsigned k = seed ^ (((a+nx)%nx)*0x9e3779b1u) ^ (((b+ny)%ny)*0x63d83595u);
            k = (k ^ (k >> 16)) * 0x7feb352du;
            k = (k ^ (k >> 15)) * 0x846ca68bu;
            return ((k ^ (k >> 16)) >> 8) * (2.f / 16777216.f) - 1.f;
        };
        return (1-v)*((1-u)*h(i,j)+u*h(i+1,j)) + v*((1-u)*h(i,j+1)+u*h(i+1,j+1));
    };

    // Distribute the ossification centres by minimum separation. Each one
    // grows with its own curvature, pigmentation, width and ring spacing.
    struct Scute { float x, y, tilt, curve, stretch, tint, period, nacre; };
    std::vector<Scute> shell;
    for (int t=0; t<2000 && shell.size()<48; ++t)
    {
        float x = N*random(), y = N*random();
        bool clear = true;
        for (auto& a : shell)
            if (sq(wrap(x-a.x))+sq(wrap(y-a.y)*.77f)<sq(164.f)) { clear=false; break; }
        if (clear) shell.push_back({x, y, .59f*random()-.31f, .0022f*random()-.0011f,
            .85f+.44f*random(), random()*41-21, .26f+.21f*random(), random()});
    }

    for (int j=0; j<N; ++j)
    for (int i=0; i<N; ++i)
    {
        float x = i+.5f, y = j+.5f;
        float grain = noise(x,y,516,483,73);
        float flake = noise(x,y,137,104,59) + .42f*grain;
        float cloud = noise(x,y,15,11,9);
        float stain = noise(x,y,41,47,232) + .46f*flake;
        float u = x + 99*noise(x,y,3,4,30) + 21*noise(x,y,10,14,13) + 3*stain;
        float v = y + 107*noise(x,y,5,2,42) + 18*noise(x,y,17,8,6) + 2.8f*noise(x,y,59,47,112) + flake;

        // Meet neighbouring lobes along a recessed suture. Preserve the
        // orientation of the winning lobe so just one edge rolls over its mate.
        float first=1e10f, second=first, a=0, b=0;
        const Scute* lobe = nullptr;
        for (auto& c : shell)
        {
            float dy = wrap(v-c.y);
            if (sq(dy*.75f) >= second) continue;
            float dx = wrap(u-c.x);
            float h = dx + dy*(c.tilt + dy*c.curve);
            float d = sq(h*c.stretch*1.33f) + sq(dy*.75f);
            if (d >= second) continue;
            if (d < first) {
                second = first; first = d;
                lobe=&c; a=h; b=dy;
            }
            else second = d;
        }
        float radius = std::sqrt(first);
        float edge = (std::sqrt(second)-radius)*.45f;
        float depth = smooth(17, 1.2f, edge + 1.7f*stain);
        float joint = smooth(5.7f, 1.3f, edge);
        float curl = smooth(-.54f,.68f,(b-.55f*a)/(radius+1));
        float lip = smooth(3,9,edge) * smooth(28,8,edge) * (.22f + .78f*curl);

        // Closely spaced increments of translucent horn radiate from the base
        // of a plate. Intermittent larger steps follow the suture itself.
        float r = std::sqrt(sq(a*1.84f) + sq(b+300+3*lobe->tint));
        float phase = r*lobe->period + 1.72f*cloud + .42f*stain + 1.17f*std::sin(a*.039f+b*.016f);
        float ridge = .5f+.5f*std::cos(phase);
        float ring = sq(sq(ridge))*(.13f+.87f*smooth(-.43f,.81f,cloud+stain*.58f));
        float lamina = sq(sq(.5f+.5f*std::cos(edge*.56f + stain*.55f))) * smooth(62,10,edge);
        float fibres = noise(u,v,373,43,874);
        float pearl = smooth(.18f,.91f,stain*.3f+cloud*.35f+lobe->nacre);
        float calcite = lip*(.77f+.18f*stain)+.31f*ring*pearl+.37f*lamina*curl;

        // The central tendon bifurcates into narrow conduits in a few of
        // the plates. Branches taper towards the outside of the shell.
        float lateral = a + 10*std::sin(b*.024f) + b*lobe->tilt*.54f + 6*cloud + stain*2.1f;
        float arm = std::abs(lateral);
        float channel = smooth(6.2f,1,arm);
        float slope = (lateral<0 ? 1.25f : .95f) + .54f*cloud + lobe->tilt;
        float branch = b - arm*(slope-.0022f*arm) + (lateral<0 ? 36 : 0);
        float fork = std::abs(std::sin(branch*(lobe->period*.129f) + lobe->period*4));
        float veins = std::max(channel, smooth(.24f,.035f,fork)*smooth(91,9,arm));
        veins *= smooth(.56f,1.06f,lobe->nacre)*smooth(12,62,edge);
        float glint = smooth(.07f,.82f,cloud+stain*.4f+.29f) * smooth(1,5,edge)*smooth(9,4,edge);
        float shade = 126 + lobe->tint + 17*cloud + 8*stain + 6*flake + 6*fibres
                      + 6*std::cos(phase*.23f) + 10*ring;
        float height = 141 - .105f*radius + 9*cloud + 3*grain + 6*ring + 8*lamina + 4*fibres;
        float mineral = 123 + 11*stain + 13*cloud + 5*std::cos(phase);
        s.at(i,j) = {shade + 31*calcite - 43*depth - 24*joint - 22*veins,
                     height + 57*lip - 60*depth - 34*joint - 26*veins,
                     mineral + 117*calcite - 57*depth - 41*joint - 55*veins,
                     8*pearl + 192*glint + 227*veins + 31*joint};
    }

    // Brood pores occur in families on the shaded side of the sutures.
    for (int k=0; k<1100; ++k)
    {
        float x = N*random(), y = N*random();
        if (s.at(int(x),int(y)).g > 95) continue;
        float angle = random()*6.2831853f;
        float length = random()*36+14;
        for (int j=0; j<13; ++j)
        {
            float t = random(), r = (1.7f+random()*4.4f)*(1.25f-t);
            float u = x + std::cos(angle)*t*length + 16*random()-8;
            float v = y + std::sin(angle)*t*length + 21*random()-10;
            s.disc(u,v,r*1.35f,{163,163,184,7},.50f);
            s.disc(u,v,r,{89,82,63,40},.76f);
            s.disc(u+.08f*r,v+.16f*r,r*.67f,{69,27,37,105+119*random()},.97f);
        }
    }
}
