// PC encoder for the boot music: bootmusic.raw (48 kHz stereo s16le) -> adpcm.h's format. Decodes its own output with the module's
// decoder and fails below 30 dB signal-to-noise.
//   encode <in.raw> <out.adpcm> [decoded.raw]
#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include "adpcm.h"

int main(int argc, char **argv)
{
    FILE *in = argc > 2 ? fopen(argv[1], "rb") : NULL, *out = in ? fopen(argv[2], "wb") : NULL;
    FILE *check = argc > 3 ? fopen(argv[3], "wb") : NULL;
    if (!in || !out)
        return fprintf(stderr, "usage: encode <in.raw> <out.adpcm> [decoded.raw]\n"), 1;
    AdpcmState enc[2] = { { 0, 0 } }, dec[2] = { { 0, 0 } };
    double signal = 0, noise = 0;
    short frame[2];
    while (fread(frame, 4, 1, in) == 1)
    {
        int byte = 0;
        short decoded[2];
        for (int ch = 0; ch < 2; ch++)
        {
            // The code whose decoded value lands closest
            int best = 0, error = 1 << 30;
            for (int code = 0; code < 16; code++)
            {
                AdpcmState s = enc[ch];
                int e = abs(adpcm_decode(&s, code) - frame[ch]);
                if (e < error)
                    error = e, best = code;
            }
            adpcm_decode(&enc[ch], best);
            byte |= best << (4 * ch);
        }
        fputc(byte, out);
        for (int ch = 0; ch < 2; ch++)
        {
            decoded[ch] = adpcm_decode(&dec[ch], ch ? byte >> 4 : byte & 15);
            double e = decoded[ch] - frame[ch];
            signal += (double)frame[ch] * frame[ch];
            noise += e * e;
        }
        if (check)
            fwrite(decoded, 4, 1, check);
    }
    double snr = 10 * log10(signal / noise);
    printf("bootmusic.adpcm: %ld bytes, %.1f dB signal-to-noise\n", ftell(out), snr);
    if (check)
        fclose(check);
    return fclose(out) != 0 || !(snr > 30);
}
