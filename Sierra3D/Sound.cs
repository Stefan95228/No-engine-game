using Silk.NET.SDL;
namespace Sierra3D;

public static unsafe class Sound
{
    private static Sdl? _sdl;
    private static uint _device;

    public static void Init(Sdl sdl)
    {
        _sdl = sdl;
        _sdl.InitSubSystem(Sdl.InitAudio);
        AudioSpec desired = new AudioSpec { Freq = 44100, Format = Sdl.AudioS16Sys, Channels = 1, Samples = 1024 };
        AudioSpec obtained = new AudioSpec();
        _device = _sdl.OpenAudioDevice((byte*)null, 0, &desired, &obtained, 0);
        if (_device != 0)
        {
            _sdl.PauseAudioDevice(_device, 0);
        }
    }

    public static void TonePlay(float startFreq, float endFreq, float duration, float volume, bool noise = false)
    {
        if (_sdl == null || _device == 0)
        {
            return;
        }

        int sampleCount = (int)(44100 * duration);
        short[] samples = new short[sampleCount];
        float phase = 0f;
        Random rng = new Random();

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleCount;
            float freq = startFreq + (endFreq - startFreq) * t;
            phase += freq / 44100;
            float wave = noise ? (float)(rng.NextDouble() * 2.0f - 1.0f) : ((phase % 1f) < 0.5f ? 1f : -1f);
            samples[i] = (short)(wave * volume * (1f - t) * 32767f);
        }

        fixed (short* ptr = samples)
        {
            _sdl.QueueAudio(_device, ptr, (uint)(sampleCount * sizeof(short)));
        }
    }

    public static void Close()
    {
        if (_sdl != null && _device != 0)
        {
            _sdl.CloseAudioDevice(_device);
        }
    }
}