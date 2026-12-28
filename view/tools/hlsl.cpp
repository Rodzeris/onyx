// Compiles every entry of look.hlsl into a header: hlsl look.hlsl shader.h vs_name:vs_5_0 ps_name:ps_5_0 ...
#include <windows.h>
#include <d3dcompiler.h>
#include <cstdio>
#include <cstring>
#include <vector>
int main(int n, char **a) {
  FILE *f = fopen(a[1], "rb"); std::vector<char> s(1 << 20); size_t len = fread(s.data(), 1, s.size(), f); fclose(f); FILE *o = fopen(a[2], "wb");
  for (int i = 3; i < n; i++) {
    char e[64]; strcpy(e, a[i]); char *p = strchr(e, ':'); *p = 0; ID3DBlob *b = 0, *err = 0;
    if (FAILED(D3DCompile(s.data(), len, a[1], 0, 0, e, p + 1, D3DCOMPILE_OPTIMIZATION_LEVEL3, 0, &b, &err))) { printf("%s\n", err ? (char *)err->GetBufferPointer() : "?"); fclose(o); remove(a[2]); return 1; }
    fprintf(o, "static const unsigned char sh_%s[] = {", e); auto q = (unsigned char *)b->GetBufferPointer(); for (size_t j = 0; j < b->GetBufferSize(); j++) fprintf(o, "%d,", q[j]); fprintf(o, "};\n");
  }
  fclose(o); return 0;
}
