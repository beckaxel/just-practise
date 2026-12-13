#include "jp_stretch.h"

#include <signalsmith-stretch/signalsmith-stretch.h>

#include <new>
#include <vector>

namespace {

// Zugriff auf einen interleaved Puffer in der Form buffer[channel][frame],
// wie ihn signalsmith-stretch erwartet. Kopiert nichts.
template <class Sample>
struct Interleaved {
    Sample *data;
    int channels;

    struct Channel {
        Sample *data;
        int channels;

        Sample &operator[](int frame) const { return data[static_cast<long>(frame) * channels]; }
    };

    Channel operator[](int channel) const { return {data + channel, channels}; }
};

using Stretcher = signalsmith::stretch::SignalsmithStretch<float>;

} // namespace

struct jp_stretch {
    Stretcher stretcher;
    int channels = 0;
    double rate_factor = 1; // gleicht die verschiedenen Abtastraten aus
};

extern "C" {

int jp_stretch_api_version(void) { return JP_STRETCH_API_VERSION; }

jp_stretch *jp_stretch_create(int channels, float input_rate, float output_rate, float max_rate, int options) {
    if (channels <= 0 || input_rate <= 0 || output_rate <= 0 || max_rate <= 0) {
        return nullptr;
    }

    try {
        auto *stretch = new jp_stretch();
        stretch->channels = channels;
        const bool split = (options & JP_STRETCH_SPLIT) != 0;
        if ((options & JP_STRETCH_CHEAPER) != 0) {
            stretch->stretcher.presetCheaper(channels, input_rate, split);
        } else {
            stretch->stretcher.presetDefault(channels, input_rate, split);
        }

        // Spielt die Ausgabe mit output_rate, klänge alles um output_rate / input_rate zu hoch; das gleicht
        // die Transposition aus. Bei gleichen Raten ist sie 1 und ändert nichts.
        stretch->rate_factor = static_cast<double>(input_rate) / output_rate;
        jp_stretch_set_pitch(stretch, 1);

        // Interne Hilfspuffer einmal auf volle Größe bringen, damit seek und process
        // später im Audio-Callback keinen Speicher mehr anlegen.
        const int length = stretch->stretcher.seekLength();
        std::vector<float> silence(static_cast<size_t>(length) * channels);
        Interleaved<float> buffer{silence.data(), channels};
        stretch->stretcher.seek(buffer, length, 1.0);
        stretch->stretcher.process(buffer, length, buffer, length);

        // Ebenso den Puffer für outputSeek, beim größten Verhältnis, das vorkommt.
        const int outputSeekLength = stretch->stretcher.outputSeekLength(max_rate);
        std::vector<float> seekSilence(static_cast<size_t>(outputSeekLength) * channels);
        Interleaved<float> seekBuffer{seekSilence.data(), channels};
        stretch->stretcher.outputSeek(seekBuffer, outputSeekLength);
        stretch->stretcher.reset();
        return stretch;
    } catch (...) {
        return nullptr;
    }
}

void jp_stretch_destroy(jp_stretch *stretch) { delete stretch; }

void jp_stretch_set_pitch(jp_stretch *stretch, double factor) {
    stretch->stretcher.setTransposeFactor(static_cast<float>(stretch->rate_factor * factor));
}

void jp_stretch_reset(jp_stretch *stretch) { stretch->stretcher.reset(); }

int jp_stretch_input_latency(const jp_stretch *stretch) { return stretch->stretcher.inputLatency(); }

int jp_stretch_output_latency(const jp_stretch *stretch) { return stretch->stretcher.outputLatency(); }

int jp_stretch_seek_length(const jp_stretch *stretch) { return stretch->stretcher.seekLength(); }

void jp_stretch_seek(jp_stretch *stretch, const float *input, int frames, double rate) {
    Interleaved<const float> in{input, stretch->channels};
    stretch->stretcher.seek(in, frames, rate);
}

int jp_stretch_output_seek_length(const jp_stretch *stretch, double rate) {
    return stretch->stretcher.outputSeekLength(static_cast<float>(rate));
}

void jp_stretch_output_seek(jp_stretch *stretch, const float *input, int frames) {
    Interleaved<const float> in{input, stretch->channels};
    stretch->stretcher.outputSeek(in, frames);
}

void jp_stretch_process(jp_stretch *stretch, const float *input, int input_frames, float *output,
                        int output_frames) {
    Interleaved<const float> in{input, stretch->channels};
    Interleaved<float> out{output, stretch->channels};
    stretch->stretcher.process(in, input_frames, out, output_frames);
}

void jp_stretch_flush(jp_stretch *stretch, float *output, int frames, float rate) {
    Interleaved<float> out{output, stretch->channels};
    stretch->stretcher.flush(out, frames, rate);
}

int jp_stretch_exact(jp_stretch *stretch, const float *input, int input_frames, float *output,
                     int output_frames) {
    try {
        Interleaved<const float> in{input, stretch->channels};
        Interleaved<float> out{output, stretch->channels};
        return stretch->stretcher.exact(in, input_frames, out, output_frames) ? 1 : 0;
    } catch (...) {
        return 0;
    }
}

} // extern "C"
