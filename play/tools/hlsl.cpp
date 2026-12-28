#include <windows.h>
#include <d3dcompiler.h>
#include <cstdio>
#include <cstring>
#include <vector>
int main(int n, char **a) { FILE *f = fopen(a[1], "rb"); std::vector<char> s(1 << 20); size_t len = fread(s.data(), 1, s.size(), f); fclose(f); FILE *o = fopen(a[2], "wb"); const char *e[] = {"vs", "ps", "quad", "soften", "tone_map", "plain", "lamp"};
  for (auto k : e) { ID3DBlob *b = 0, *err = 0; bool v = !strcmp(k, "vs") || !strcmp(k, "quad"); if (FAILED(D3DCompile(s.data(), len, a[1], 0, 0, k, v ? "vs_5_0" : "ps_5_0", D3DCOMPILE_OPTIMIZATION_LEVEL3, 0, &b, &err))) { printf("%s\n", err ? (char *)err->GetBufferPointer() : "?"); return 1; } fprintf(o, "static const unsigned char glass_%s[] = {", k); auto p = (unsigned char *)b->GetBufferPointer(); for (size_t i = 0; i < b->GetBufferSize(); i++) fprintf(o, "%d,", p[i]); fprintf(o, "};\n"); }
  fclose(o); return 0; }
