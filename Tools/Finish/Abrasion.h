// Twelve metres of surface detail. Each channel describes a different physical
// response, so a polished slide can use the tool grain without inheriting paint.
void BakeAbrasion(Sheet& s)
{
    std::mt19937 rng(0x49D257E1);
    auto random = [&]() { return float(rng() >> 8) / 16777216.f; };
    auto signedNoise = [&]() { return 2 * random() - 1; };
    auto saturate = [](float x) { return std::clamp(x, 0.f, 1.f); };

    // All lattices wrap independently, including after domain warping. Cell
    // counts deliberately differ between axes and between neighbouring octaves.
    auto noise = [](float x, float y, int cols, int rows) {
        float u = x * (float(cols) / N), v = y * (float(rows) / N);
        int a = int(std::floor(u)), b = int(std::floor(v));
        u -= a;
        v -= b;
        u = u * u * (3 - 2 * u);
        v = v * v * (3 - 2 * v);
        auto sample = [&](int i, int j) {
            uint32_t h = uint32_t((i + cols) % cols) * 0x8da6b343u ^
                         uint32_t((j + rows) % rows) * 0xd8163841u ^
                         uint32_t(cols) * 0xcb1ab31fu;
            h = (h ^ (h >> 16)) * 0x7feb352du;
            h = (h ^ (h >> 15)) * 0x846ca68bu;
            return float(h >> 8) / 8388608.f - 1;
        };
        return (sample(a,b) * (1-u) + sample(a+1,b) * u) * (1-v) +
               (sample(a,b+1) * (1-u) + sample(a+1,b+1) * u) * v;
    };

    for (int y = 0; y < N; ++y)
    for (int x = 0; x < N; ++x)
    {
        float dx = 47 * noise(x,y,13,17) + 7 * noise(x,y,71,53);
        float dy = 39 * noise(x,y,19,11) + 4 * noise(x,y,83,67);
        float u = x + dx, v = y + dy;
        float wash = 61 * noise(u,v,5,8) + 48 * noise(u,v,17,14) +
                     36 * noise(u,v,37,39) + 24 * noise(u,v,89,102) +
                     15 * noise(u,v,261,249);
        float run = noise(x + dx * .1f, y, 304, 17);
        float grime = 121 + 1.06f * wash + 14 * run + 9 * signedNoise();
        float peel = 130 + 42 * noise(x,y,823,852) + 25 * noise(x,y,341,374) +
                     13 * noise(x,y,138,165) + 28 * signedNoise();
        float steel = 128 + 40 * noise(x,y,16,N) + 38 * noise(x,y,87,N) +
                      25 * noise(x,y,216,976) + 18 * signedNoise();
        s.at(x,y) = {peel, 0, grime, steel};
    }

    // The contact patch is integrated along its major axis. A rounded, soft
    // margin keeps thin cuts legible after mip generation and glancing views.
    auto stroke = [&](float x, float y, float angle, float length, float radius,
                      float bow, auto deposit) {
        float c = std::cos(angle), d = std::sin(angle);
        int width = int(std::ceil(radius + 1));
        int steps = int(std::ceil(length * 1.25f));
        float halfStep = .5f * length / steps;
        for (int k = 0; k <= steps; ++k)
        {
            float t = float(k) / steps;
            float bend = bow * 4 * t * (1-t);
            float cx = x + c * length * t - d * bend;
            float cy = y + d * length * t + c * bend;
            for (int j = int(cy)-width; j <= int(cy)+width; ++j)
            for (int i = int(cx)-width; i <= int(cx)+width; ++i)
            {
                float a = i-cx, b = j-cy;
                float along = a*c + b*d;
                if (along < -halfStep || along >= halfStep) continue;
                float r = std::abs(a*d - b*c);
                if (r < radius+1) deposit(s.at(i,j), t, r);
            }
        }
    };

    // Stretched oil stains and runs below fittings. Parallel drips share a
    // starting height, then fade at different lengths and leave a darker lip.
    for (int i = 0; i < 138; ++i)
    {
        float x = random()*N, y = random()*N;
        bool oil = i % 5 == 0;
        float angle = -1.5707963f + signedNoise() * (oil ? 1.8f : .036f);
        float radius = oil ? 10+random()*24 : 2+random()*5;
        float length = 19 + random() * (oil ? 109 : 177);
        int runs = 1 + int(random()*5);
        for (int j = 0; j < runs; ++j)
        {
            float width = radius * (.18f+.82f*random());
            float strength = 41 + 53*random();
            float cx = x + signedNoise()*19, cy = y + signedNoise()*4;
            float reach = length * (.3f+.7f*random()), drift = signedNoise()*width*.36f;
            stroke(cx, cy, angle, reach, width, drift, [&](Ink& p, float t, float r) {
                float w = width * (.19f + .81f * std::sqrt(1-t));
                float profile = saturate(1 - r/(w+.5f));
                float lip = saturate(1 - std::abs(w-r)/1.25f);
                p.b += strength * (1-t) * saturate(7*t) * (profile + .28f*lip);
            });
        }
    }

    // Pitting concentrates where the wash collects. Breakthroughs leave a
    // rough oxidized ring around the exposed centre of the paint.
    for (int i = 0; i < 3700; ++i)
    {
        int x = int(random()*N), y = int(random()*N);
        if (s.at(x,y).b < 174*random()) continue;
        int count = 1+int(random()*11);
        float spread = 4+random()*26;
        float size = random();
        for (int j = 0; j < count; ++j)
        {
            int cx = x + int(signedNoise()*spread), cy = y + int(signedNoise()*spread);
            float radius = .62f + random()*size*size*4.2f;
            int reach = int(std::ceil(radius*1.7f));
            for (int v = -reach; v <= reach; ++v)
            for (int u = -reach; u <= reach; ++u)
            {
                Ink& p = s.at(cx+u,cy+v);
                float d = std::sqrt(float(u*u+v*v)) / radius + signedNoise()*.21f;
                float rim = saturate(1-std::abs(d-.94f)*2.9f);
                float pit = saturate((.95f-d)*1.7f);
                p.r += 26*rim - 78*pit;
                p.b += 74*rim + 41*pit;
                p.g = std::max(p.g, pit * (38 + 177*random()));
            }
        }
    }

    // Parallel scoring left by one pass of a tool, with occasional deep nicks.
    for (int i = 0; i < 1300; ++i)
    {
        float x = random()*N, y = random()*N;
        float width = .42f+random()*.68f;
        float cut = signedNoise()*98;
        float angle = signedNoise()*.012f, length = 16+random()*278, bow = signedNoise()*.5f;
        stroke(x, y, angle, length, width, bow, [&](Ink& p, float t, float r) {
            p.a += cut * saturate(width+.45f-r) * saturate(12*t*(1-t));
        });
    }

    // Scrapes cluster around common impacts. Each tooth drags on a slightly
    // different path. Long scratches taper as contact pressure falls away.
    for (int i = 0; i < 790; ++i)
    {
        float x = random()*N, y = random()*N, angle = random()*6.2831853f;
        float extent = random();
        float length = 5 + 138*extent*extent*extent;
        float bend = signedNoise()*length*.026f;
        int teeth = 1 + int(random() * (i%6 == 0 ? 11 : 3));
        float radius = (i%29 == 0 ? 1.63f : .31f) + random()*.65f;
        for (int j = 0; j < teeth; ++j)
        {
            float width = radius * (j == 0 ? 1 : .69f);
            float depth = 120 + 166*random();
            float cx = x+signedNoise()*6, cy = y+signedNoise()*6;
            float heading = angle+signedNoise()*.035f, reach = length*(.37f+.76f*random());
            stroke(cx, cy, heading, reach, width, bend, [&](Ink& p, float t, float r) {
                float contact = saturate(14*t) * (1-t*t);
                float cut = saturate(.54f + width*contact - r + signedNoise()*.22f);
                float shine = cut * depth * saturate(contact*2.1f);
                p.g = std::max(p.g, shine);
                p.r -= .19f*shine;
                p.b -= .28f*shine;
            });
        }
    }
}
