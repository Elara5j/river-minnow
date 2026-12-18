using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 音频调度：循环播放水下环境音，随机冒泡，提供拾取/开门/结尾音效。M 键静音。
/// </summary>
public class AudioDirector : MonoBehaviour
{
    public float ambientVolume = 0.40f;
    public float sfxVolume = 0.70f;

    AudioSource ambient;
    AudioSource sfx;
    AudioClip bell;
    AudioClip gate;
    AudioClip bubble;
    AudioClip finale;

    float bubbleTimer = 4f;
    bool muted;

    void Awake()
    {
        ambient = gameObject.AddComponent<AudioSource>();
        ambient.loop = true;
        ambient.playOnAwake = false;
        ambient.spatialBlend = 0f;
        ambient.volume = ambientVolume;
        ambient.clip = AudioSynth.Ambience();
        ambient.Play();

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.loop = false;
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;

        bell = AudioSynth.Bell("shard_bell", 784f, 2.4f, 3.4f);
        gate = AudioSynth.Arpeggio("gate_open", new[] { 392f, 523.25f, 659.25f, 783.99f, 1046.5f }, 0.14f, 3.4f);
        bubble = AudioSynth.Bubble();
        finale = AudioSynth.FinalePad();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
        {
            muted = !muted;
            ambient.mute = muted;
            sfx.mute = muted;
        }

        if (muted) return;
        bubbleTimer -= Time.deltaTime;
        if (bubbleTimer <= 0f)
        {
            bubbleTimer = Random.Range(3.5f, 9f);
            sfx.PlayOneShot(bubble, sfxVolume * 0.35f);
        }
    }

    public void PlayCollect() { if (!muted) sfx.PlayOneShot(bell, sfxVolume); }
    public void PlayGate() { if (!muted) sfx.PlayOneShot(gate, sfxVolume * 0.9f); }

    public void PlayFinale()
    {
        ambient.Stop();
        ambient.clip = finale;
        ambient.loop = false;
        ambient.volume = ambientVolume;
        ambient.Play();
    }

    public void ResetAudio()
    {
        ambient.Stop();
        var amb = AudioSynth.Ambience();
        ambient.clip = amb;
        ambient.loop = true;
        ambient.volume = ambientVolume;
        ambient.Play();
    }
}
