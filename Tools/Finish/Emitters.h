// Weapon atlas. Texels store premultiplied tint, white-hot core and extinction.
// Tiles follow Tide.Motif, left to right starting at the bottom. Strips run up.
namespace Emitters {
float sat(float x) { return std::clamp(x, 0.f, 1.f); }
float smooth(float x) { x = sat(x); return x*x*(3-2*x); }
float bell(float x) { return std::exp(-x*x); }
float hash(int x, int y) {
    uint32_t n = uint32_t(x)*71344769u + uint32_t(y)*91196317u;
    n = (n^(n>>16))*0x7feb352du;
    n = (n^(n>>15))*0x846ca68bu;
    return float((n^(n>>16)) & 65535u)/32767.5f - 1;
}
float noise(float x, float y) {
    int i = int(std::floor(x)), j = int(std::floor(y));
    float u = smooth(x-i), v = smooth(y-j);
    return (1-v)*((1-u)*hash(i,j)+u*hash(i+1,j)) + v*((1-u)*hash(i,j+1)+u*hash(i+1,j+1));
}
float clouds(float x, float y) {
    float sum = 0, w = .58f;
    for (int i=0; i<6; ++i) {
        sum += w*noise(x,y);
        float a = 1.71f*x - 1.18f*y;
        y = 1.18f*x + 1.71f*y + 21;
        x = a;
        w *= .54f;
    }
    return sum;
}

Ink mask(int tile, float x, float y) {
    float r = std::hypot(x,y), t = (1+y)*.5f, a = std::atan2(y,x);
    float edge = smooth((1-std::max(std::abs(x),std::abs(y)))*10);
    auto ink = [edge](float tint, float white=0, float opacity=0) -> Ink {
        return {255*edge*sat(tint),255*edge*sat(white),255*edge*sat(opacity),255};
    };
    switch (tile) {
        case 0: { // starburst with a broken secondary corona
            float hot = r*(1+.16f*clouds(13*x,13*y));
            float flare = .71f*bell(3.6f*hot);
            for (int i=0; i<9; ++i) {
                float theta = i*.698132f + .26f*hash(i,41);
                float along = x*std::cos(theta)+y*std::sin(theta);
                float d = y*std::cos(theta)-x*std::sin(theta);
                if (along > 0) flare += (.49f+.31f*hash(i,9))*bell(d/(.012f+.071f*along))*smooth(1-along/(.73f+.35f*hash(i,31)));
            }
            return ink(flare + .23f*bell(2*hot)*(1+noise(34*x,34*y)), bell(hot*6));
        }
        case 1: return ink(.8f*bell(y*46)*bell(x*2)+.54f*bell(6*r)+.18f*bell(12*y)*bell(2*x),bell(13*r));
        case 2: return ink((.72f*bell(3.4f*r)+.28f*bell(1.8f*r))*smooth(3-3*r));
        case 3: { // advancing front fades on the inner side
            float n = clouds(11*x,11*y);
            float d = r-.78f+.025f*n;
            return ink((.21f*bell(d*(d>0 ? 19 : 6))+.68f*bell(48*d))*sat(.69f+1.28f*n));
        }
        case 4: {
            float d = r-.73f+.039f*clouds(x*9,y*9);
            float pulse = smooth(.7f+1.6f*noise(x*6,y*6));
            return ink((.67f*bell(d*39)+.25f*bell(d*8)+.2f*bell((d+.1f)*72))*pulse, .45f*bell(d*57)*pulse);
        }
        case 5: {
            float u = x+.29f*clouds(4*x,3*y);
            float heat = .92f-std::hypot(u*1.3f,y+.1f)+.65f*clouds(7*u,3*y-2*u);
            return ink(smooth(heat*2),smooth((heat-.43f)*2.1f));
        }
        case 6: return ink(.93f*bell(3.5f*(std::abs(x)+std::abs(y)))+.42f*bell(x*22)*bell(y*2)+.31f*bell(y*18)*bell(x*3),bell(6*r));
        case 7: case 8: case 9: case 10: {
            float n = clouds(4*x+tile*7,4*y);
            float folds = clouds(9*x+n*2,9*y+n*1.7f);
            float grain = noise(104*x,104*y);
            float d = .59f-r+.5f*n+.22f*folds;
            float alpha, shade = .72f + .3f*folds + .21f*y;
            if (tile==7) alpha = smooth(.46f+1.7f*d+.23f*grain);
            else if (tile==8) alpha = smooth(.42f+2.4f*d);
            else if (tile==9) alpha = sat((.82f-r+.48f*n)*(.84f+.76f*grain+.75f*folds));
            else {
                alpha = smooth(65*(.67f-r+.08f*std::sin(a*3)+.1f*std::cos(a*5)+.06f*n));
                shade = .55f+.45f*smooth(22*(x+y*.67f));
            }
            return ink(alpha*shade,0,alpha);
        }
        case 11: return ink(.44f*bell(x*2.2f)+.71f*bell(x*7),.74f*bell(x*13));
        case 12: {
            float n = clouds(5*x,7*t);
            float d = (x+.25f*n*t)/(.82f-.49f*t);
            float gas = sat(1.24f-t*1.29f+.66f*n);
            return ink(gas*bell(d*1.35f),.89f*bell(d*3.6f)*smooth(1.2f-1.9f*t+.41f*n));
        }
        case 13: {
            float q = t*32, j = std::floor(q);
            float arc = .26f*(hash(j,9)*(1-q+j)+hash(j+1,9)*(q-j))+.35f*noise(11*t,48);
            float d = x-arc*std::sin(3.14159f*t);
            return ink(.74f*bell(19*d)+.37f*bell(4*d)+.21f*bell(33*(d+.44f*noise(19*t,23))),.68f*bell(28*d));
        }
        case 14: {
            float wave = std::sin(t*3.14159f);
            float d = x-.36f*wave*std::sin(t*10);
            return ink(.6f*bell(15*d)+.28f*bell(3*x)+.43f*bell(23*(x+.34f*wave*std::cos(t*8))),.28f*bell(23*d));
        }
        default: {
            float n = clouds(4*x,13*t);
            float alpha = smooth(.79f-x*x*1.7f+.84f*n+.37f*clouds(7*x+n,23*t));
            return ink(alpha*(.77f+.33f*n),0,alpha);
        }
    }
}

void bakeAtlas(Sheet& sheet) {
    constexpr int side = N/4;
    for(int y=0; y<N; ++y) for(int x=0; x<N; ++x)
        sheet.at(x,y) = mask(x/side + (y/side)*4, (x%side+.5f)*2/side-1, (y%side+.5f)*2/side-1);
}
}
