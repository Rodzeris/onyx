#pragma once
#include "wall.h"
/* What is in the air: every flake, leaf and spark is a thing of its own with its own way, laid out by the processor and drawn as a small picture. */
struct Bit { float x, y, w, h; /* middle and half size, in heights of the screen */ float c, s, shape, soft; float r, g, b, a; float u0, u1, u2, u3; };
enum Shape_ { Flake, Streak, Glow, Leaf_, Petal, Disc, Star, Tail, Splash, Bead, Wet, Cinder, Cel, Shard, Wing, Bird = 16 };
struct AirLight { float aspect, much, up, lit[3], mean[3]; double t, dt; int tall = 2160; float size = 1; };
struct Layer; void dustOf(const float bands[48], const AirLight &l, const Layer &q, vector<Bit> &out);
struct Drops; using DropsRef = std::shared_ptr<Drops>;
void airBits(int kind, const AirLight &l, DropsRef &drops, vector<Bit> &out);
void cityBits(const AirLight &l, vector<Bit> &out); void starBits(const AirLight &l, vector<Bit> &out, int n, float much); void cinderBits(const AirLight &l, vector<Bit> &out, float much);
float lightning(double t, float &where); float portalOpen(double t); float fireworks(double t, float much, float &where);
