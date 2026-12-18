#pragma once
#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <initializer_list>
#include <random>
#include <utility>
#include <vector>

// Linear material data, in byte units until the final quantization.
// Armour maps store value, relief, accent and exposed substrate.
constexpr int N = 2048;
struct Ink { float r, g, b, a; };
struct Pt { float x, y; };

inline Ink mix(Ink a, Ink b, float t) {
    return {a.r + (b.r - a.r)*t, a.g + (b.g - a.g)*t, a.b + (b.b - a.b)*t, a.a + (b.a - a.a)*t};
}

struct Sheet {
    std::vector<Ink> pixels = std::vector<Ink>(N*N, {128,128,128,0});
    Ink& at(int x, int y) { return pixels[(x & (N-1)) + (y & (N-1))*N]; }

    void put(int x, int y, Ink color, float alpha = 1) {
        Ink& dst = at(x,y);
        dst = mix(dst,color,std::clamp(alpha,0.f,1.f));
    }

    void box(float x0, float y0, float x1, float y1, Ink color, float alpha = 1) {
        if (x1 < x0) std::swap(x0,x1);
        if (y1 < y0) std::swap(y0,y1);
        for (int y = std::floor(y0); y < y1; ++y) {
            float row = std::min(y+1.f,y1) - std::max(float(y),y0);
            for (int x = std::floor(x0); x < x1; ++x)
                put(x,y,color,alpha*row*(std::min(x+1.f,x1)-std::max(float(x),x0)));
        }
    }

    void line(float x0, float y0, float x1, float y1, float width, Ink color, float alpha = 1) {
        float dx=x1-x0, dy=y1-y0, inv=1/std::max(1e-8f,dx*dx+dy*dy);
        float radius=width*.5f+.5f;
        for (int y=std::floor(std::min(y0,y1)-radius); y<std::max(y0,y1)+radius; ++y)
        for (int x=std::floor(std::min(x0,x1)-radius); x<std::max(x0,x1)+radius; ++x) {
            float u=x+.5f-x0, v=y+.5f-y0, t=std::clamp((u*dx+v*dy)*inv,0.f,1.f);
            u-=t*dx; v-=t*dy;
            float coverage=radius-std::sqrt(u*u+v*v);
            if (coverage>0) put(x,y,color,alpha*std::min(coverage,1.f));
        }
    }

    void disc(float cx, float cy, float r, Ink color, float alpha = 1) {
        line(cx,cy,cx,cy,2*r,color,alpha);
    }

    // Even-odd scan conversion with four vertical samples and analytic horizontal coverage.
    void poly(const std::vector<Pt>& points, Ink color, float alpha = 1) {
        if (points.size()<3) return;
        float low=points[0].y, high=low, left=points[0].x, right=left;
        for (Pt p : points) {
            low=std::min(low,p.y); high=std::max(high,p.y);
            left=std::min(left,p.x); right=std::max(right,p.x);
        }
        int x0=std::floor(left), x1=std::ceil(right);
        std::vector<float> intersections, coverage(x1-x0);
        for (int y=std::floor(low); y<high; ++y) {
            std::fill(coverage.begin(),coverage.end(),0.f);
            for (float row=y+.125f; row<y+1; row+=.25f) {
                intersections.clear();
                Pt a=points.back();
                for (Pt b : points) {
                    if ((a.y>row)!=(b.y>row)) intersections.push_back(a.x+(b.x-a.x)*(row-a.y)/(b.y-a.y));
                    a=b;
                }
                std::sort(intersections.begin(),intersections.end());
                for (size_t j=1; j<intersections.size(); j+=2) {
                    float l=intersections[j-1], r=intersections[j];
                    for (int x=std::max(x0,int(std::floor(l))); x<r && x<x1; ++x)
                        coverage[x-x0]+=.25f*(std::min(x+1.f,r)-std::max(float(x),l));
                }
            }
            for (int x=x0; x<x1; ++x)
                if (coverage[x-x0]>0) put(x,y,color,alpha*coverage[x-x0]);
        }
    }
};
