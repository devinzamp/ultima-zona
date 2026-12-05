using UnityEngine;

// Sons: OGG CC0 (Kenney) quando existem em Resources/UZ/Audio;
// o resto é sintetizado em runtime (buffer PCM gerado por código).
// Não há SFX de tiro dedicado nos packs Kenney — o tiro continua
// sintetizado (ver DESIGN.md).
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    private AudioSource _sfx;
    private AudioSource _ui;
    private AudioClip _clickOgg;
    private AudioClip _stepOgg;

    private void Awake()
    {
        Instance = this;
        _sfx = gameObject.AddComponent<AudioSource>();
        _sfx.volume = 0.6f;
        _ui = gameObject.AddComponent<AudioSource>();
        _ui.volume = 0.8f;
        AudioListener.volume = PlayerPrefs.GetFloat("UZ_Vol", 0.8f);
        _clickOgg = Resources.Load<AudioClip>(AssetRegistry.SndClick);
        _stepOgg = Resources.Load<AudioClip>(AssetRegistry.SndStepConcrete);
    }

    // Gera um clip: freq inicial -> freq final (Hz), duração, volume, tipo.
    // type 0 = seno, 1 = ruído branco, 2 = quadrada.
    private AudioClip Synth(float f0, float f1, float dur, float vol, int type)
    {
        int rate = 22050;
        int n = (int)(rate * dur);
        float[] data = new float[n];
        System.Random rng = new System.Random(12345);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float frac = (float)i / n;
            float f = Mathf.Lerp(f0, f1, frac);
            float env = 1f - frac; // decaimento linear
            env *= env;
            float s = 0f;
            if (type == 0) s = Mathf.Sin(2f * Mathf.PI * f * t);
            else if (type == 1) s = (float)(rng.NextDouble() * 2.0 - 1.0);
            else s = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t));
            data[i] = s * vol * env;
        }
        var clip = AudioClip.Create("synth", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private void Play(AudioClip c, float vol = 1f)
    {
        if (_sfx == null) return;
        _sfx.PlayOneShot(c, vol);
    }

    public void Shot(WeaponDef w)
    {
        // Estalo de ruído grave + clique agudo.
        Play(Synth(1800f, 220f, 0.09f, 0.9f, 1));
        if (w == WeaponDef.Shotgun) Play(Synth(900f, 120f, 0.16f, 1f, 1), 0.8f);
    }

    public void Reload() { Play(Synth(700f, 300f, 0.12f, 0.5f, 2)); }
    public void Hit() { Play(Synth(1200f, 900f, 0.06f, 0.6f, 0)); }
    public void Pickup() { Play(Synth(500f, 900f, 0.1f, 0.6f, 0)); }
    public void Hurt() { Play(Synth(220f, 90f, 0.18f, 0.8f, 2)); }
    public void Heal() { Play(Synth(400f, 800f, 0.25f, 0.5f, 0)); }
    public void ZoneWarn() { Play(Synth(880f, 440f, 0.4f, 0.7f, 0)); }
    public void Click()
    {
        if (_clickOgg != null) { _ui.PlayOneShot(_clickOgg, 0.7f); return; }
        Play(Synth(900f, 700f, 0.05f, 0.5f, 0));
    }

    // Passo do jogador (OGG Kenney; fallback: clique curto sintetizado).
    public void Step()
    {
        if (_stepOgg != null) { _sfx.PlayOneShot(_stepOgg, 0.35f); return; }
        Play(Synth(300f, 150f, 0.05f, 0.25f, 1));
    }

    public void Win()
    {
        _ui.PlayOneShot(Synth(523f, 523f, 0.15f, 0.7f, 0));
        _ui.PlayOneShot(Synth(659f, 659f, 0.15f, 0.7f, 0));
        _ui.PlayOneShot(Synth(784f, 784f, 0.35f, 0.7f, 0));
    }

    public void Lose() { _ui.PlayOneShot(Synth(400f, 150f, 0.6f, 0.7f, 2)); }
}
