#include <windows.h>
#include <d3dcompiler.h>
#include <cstdio>
#include <string>
#include <vector>
/* hlsl in out prefix entry:profile ... : every entry becomes an array of bytes, prefix_entry */
int main(int n, char **a) { if (n < 5) return 2; FILE *f = fopen(a[1], "rb"); if (!f) return 2; std::vector<char> s(1 << 20); size_t len = fread(s.data(), 1, s.size(), f); fclose(f); std::string all;
  for (int j = 4; j < n; j++) { std::string e = a[j], p = e.substr(e.find(':') + 1); e = e.substr(0, e.find(':')); ID3DBlob *b = 0, *err = 0; if (FAILED(D3DCompile(s.data(), len, a[1], 0, 0, e.c_str(), p.c_str(), D3DCOMPILE_OPTIMIZATION_LEVEL3, 0, &b, &err))) { printf("%s\n", err ? (char *)err->GetBufferPointer() : "?"); return 1; } all += "static const unsigned char " + std::string(a[3]) + "_" + e + "[] = {"; auto q = (unsigned char *)b->GetBufferPointer(); char t[8]; for (size_t i = 0; i < b->GetBufferSize(); i++) { sprintf(t, "%d,", q[i]); all += t; } all += "};\n"; ID3DBlob *d = 0; std::string say; if (getenv("HLSL_COUNT") && SUCCEEDED(D3DDisassemble(b->GetBufferPointer(), b->GetBufferSize(), 0, 0, &d))) { std::string x((char *)d->GetBufferPointer()); auto i = x.rfind("// Approximately"); if (i != x.npos) say = x.substr(i + 3, x.find('\n', i) - i - 3); } printf("%s %zu %s\n", e.c_str(), b->GetBufferSize(), say.c_str()); }
  FILE *o = fopen(a[2], "wb"); if (!o) return 2; fwrite(all.data(), 1, all.size(), o); fclose(o); return 0; }
