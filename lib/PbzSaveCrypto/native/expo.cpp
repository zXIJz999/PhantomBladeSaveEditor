#include <sys/stat.h>
#include <sys/types.h>
#define main ooz_main
#include "ooz/kraken.cpp"
#include "ooz/bitknit.cpp"
#include "ooz/lzna.cpp"
#undef main
extern "C" __declspec(dllexport) int pbz_oodle_decompress(const unsigned char* src, size_t sl, unsigned char* dst, size_t dl) {
  return Kraken_Decompress(src, sl, dst, dl);
}
