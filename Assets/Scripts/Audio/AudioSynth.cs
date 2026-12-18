using UnityEngine;

/// <summary>
/// 纯代码合成音效：水下环境底噪、拾取光屑的钟声、光门开启的和弦、气泡。
/// 不依赖任何音频素材文件。
/// </summary>
public static class AudioSynth
{
    const int SR = 44100;

    static void Normalize(float[] data, float peak)
    {
        float max = 0.0001f;
        for (int i = 0; i < data.Length; i++) max = Mathf.Max(max, Mathf.Abs(data[i]));
        float k = peak / max;
        for (int i = 0; i < data.Length; i++) data[i] *= k;
    }

    /// <summary>12 秒可无缝循环的水下环境音。</summary>
    public static AudioClip Ambience(float seconds = 12f)
    {
        int n = Mathf.RoundToInt(SR * seconds);
        int fade = SR;
        int total = n + fade;
        float[] data = new float[total];
        var rnd = new System.Random(2026);
        float[] freqs = { 98f, 146.83f, 196f, 293.66f };
        float lp = 0f, lp2 = 0f;

        for (int i = 0; i < total; i++)
        {
            float t = i / (float)SR;
            float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.035f;
            lp2 += (lp - lp2) * 0.12f;

            float pad = 0f;
            for (int k = 0; k < freqs.Length; k++)
            {
                float vib = Mathf.Sin(2f * Mathf.PI * 0.07f * t + k * 1.7f) * 0.004f;
                pad += Mathf.Sin(2f * Mathf.PI * freqs[k] * (1f + vib) * t + k * 2.1f) * (0.035f / (1f + k * 0.35f));
            }

            float swell = 0.62f + 0.38f * Mathf.Sin(2f * Mathf.PI * t / seconds * 2f - 1.2f);
            data[i] = (lp2 * 1.5f + pad * 2.1f) * swell;
        }

        float[] outData = new float[n];
        System.Array.Copy(data, outData, n);
        for (int i = 0; i < fade; i++)
        {
            float w = i / (float)fade;
            outData[i] = data[i] * w + data[n + i] * (1f - w);
        }

        Normalize(outData, 0.55f);
        var clip = AudioClip.Create("amb_river", n, 1, SR, false);
        clip.SetData(outData, 0);
        return clip;
    }

    /// <summary>钟/铃：多个泛音叠加 + 指数衰减。</summary>
    public static AudioClip Bell(string name, float baseFreq, float seconds = 2.2f, float decay = 3.0f)
    {
        int n = Mathf.RoundToInt(SR * seconds);
        float[] data = new float[n];
        float[] ratio = { 1f, 2.01f, 3.02f, 4.13f, 5.43f };
        float[] amp = { 1f, 0.42f, 0.22f, 0.12f, 0.06f };

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float env = Mathf.Exp(-t * decay) * (1f - Mathf.Exp(-t * 90f));
            float s = 0f;
            for (int k = 0; k < ratio.Length; k++)
            {
                s += Mathf.Sin(2f * Mathf.PI * baseFreq * ratio[k] * t) * amp[k] * Mathf.Exp(-t * decay * (0.6f + k * 0.35f));
            }
            data[i] = s * env * 0.35f;
        }

        Normalize(data, 0.7f);
        var clip = AudioClip.Create(name, n, 1, SR, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>上行琶音：光门开启。</summary>
    public static AudioClip Arpeggio(string name, float[] notes, float noteGap = 0.16f, float seconds = 3.0f)
    {
        int n = Mathf.RoundToInt(SR * seconds);
        float[] data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float s = 0f;
            for (int k = 0; k < notes.Length; k++)
            {
                float start = k * noteGap;
                if (t < start) continue;
                float lt = t - start;
                float env = Mathf.Exp(-lt * 1.3f) * (1f - Mathf.Exp(-lt * 60f));
                s += Mathf.Sin(2f * Mathf.PI * notes[k] * lt) * env * 0.30f;
                s += Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * lt) * env * 0.10f;
            }
            data[i] = s;
        }
        Normalize(data, 0.65f);
        var clip = AudioClip.Create(name, n, 1, SR, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>气泡：频率上滑的短音。</summary>
    public static AudioClip Bubble(string name = "bubble")
    {
        int n = Mathf.RoundToInt(SR * 0.28f);
        float[] data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float f = Mathf.Lerp(360f, 980f, Mathf.Pow(t / 0.28f, 0.45f));
            float env = Mathf.Exp(-t * 16f) * (1f - Mathf.Exp(-t * 120f));
            data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.35f;
        }
        var clip = AudioClip.Create(name, n, 1, SR, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>片尾长音：温暖的和弦铺底。</summary>
    public static AudioClip FinalePad(float seconds = 14f)
    {
        int n = Mathf.RoundToInt(SR * seconds);
        float[] data = new float[n];
        float[] freqs = { 130.81f, 196f, 261.63f, 329.63f, 392f };

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float attack = Mathf.Clamp01(t / 2.5f);
            float release = Mathf.Clamp01((seconds - t) / 4f);
            float env = attack * release;
            float s = 0f;
            for (int k = 0; k < freqs.Length; k++)
            {
                float vib = Mathf.Sin(2f * Mathf.PI * (0.12f + k * 0.03f) * t) * 0.0025f;
                s += Mathf.Sin(2f * Mathf.PI * freqs[k] * (1f + vib) * t + k) * (0.06f / (1f + k * 0.3f));
            }
            data[i] = s * env;
        }
        Normalize(data, 0.5f);
        var clip = AudioClip.Create("finale_pad", n, 1, SR, false);
        clip.SetData(data, 0);
        return clip;
    }
}
