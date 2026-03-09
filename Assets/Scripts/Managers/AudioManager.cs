using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// AudioManager - Gestión centralizada de sonidos.
/// Demuestra: Arrays, Singleton, Random para variación de sonidos.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Sonidos del Jugador")]
    [SerializeField] private AudioClip[] shootSounds;
    [SerializeField] private AudioClip[] jumpSounds;
    [SerializeField] private AudioClip[] hurtSounds;
    [SerializeField] private AudioClip playerDeathSound;

    [Header("Sonidos de Enemigos")]
    [SerializeField] private AudioClip[] enemyHurtSounds;
    [SerializeField] private AudioClip[] enemyDeathSounds;
    [SerializeField] private AudioClip[] enemyAttackSounds;

    [Header("Sonidos de Coleccionables")]
    [SerializeField] private AudioClip coinPickupSound;
    [SerializeField] private AudioClip healthPickupSound;
    [SerializeField] private AudioClip itemPickupSound;

    [Header("Música")]
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip gameMusic;
    [SerializeField] private AudioClip victoryMusic;
    [SerializeField] private AudioClip gameOverMusic;

    [Header("Configuración")]
    [SerializeField] [Range(0f, 1f)] private float masterVolume = 1f;
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 1f;
    [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.7f;

    private AudioSource sfxSource;
    private AudioSource musicSource;
    private Coroutine musicFadeCoroutine;

    // ── Pool de fuentes de audio para efectos simultáneos ─────────────────────
    private List<AudioSource> sfxPool = new List<AudioSource>();
    private const int POOL_SIZE = 8;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Crear fuentes de audio
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.volume = musicVolume * masterVolume;

        // Pool de AudioSources para SFX
        for (int i = 0; i < POOL_SIZE; i++)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            sfxPool.Add(src);
        }
    }

    private void Start()
    {
        PlayMusic(menuMusic);

        if (GameManager.Instance != null)
            GameManager.Instance.OnGameStateChanged += OnGameStateChanged;
    }

    // ── Reproducción de SFX ───────────────────────────────────────────────────
    private AudioSource GetAvailableSource()
    {
        foreach (var src in sfxPool)
            if (!src.isPlaying) return src;
        return sfxPool[0]; // fallback: reusar el primero
    }

    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null) return;
        AudioSource src = GetAvailableSource();
        src.clip = clip;
        src.volume = sfxVolume * masterVolume * volumeScale;
        src.pitch = Random.Range(0.95f, 1.05f); // variación leve de pitch
        src.Play();
    }

    // Elige un clip al azar de un arreglo (uso de Arrays + Random)
    public void PlayRandomSFX(AudioClip[] clips, float volumeScale = 1f)
    {
        if (clips == null || clips.Length == 0) return;
        int index = Random.Range(0, clips.Length);
        PlaySFX(clips[index], volumeScale);
    }

    // ── Métodos públicos para cada tipo de sonido ─────────────────────────────
    public void PlayShoot()        => PlayRandomSFX(shootSounds);
    public void PlayJump()         => PlayRandomSFX(jumpSounds);
    public void PlayPlayerHurt()   => PlayRandomSFX(hurtSounds);
    public void PlayPlayerDeath()  => PlaySFX(playerDeathSound);
    public void PlayEnemyHurt()    => PlayRandomSFX(enemyHurtSounds, 0.8f);
    public void PlayEnemyDeath()   => PlayRandomSFX(enemyDeathSounds);
    public void PlayEnemyAttack()  => PlayRandomSFX(enemyAttackSounds);
    public void PlayCoinPickup()   => PlaySFX(coinPickupSound);
    public void PlayHealthPickup() => PlaySFX(healthPickupSound);
    public void PlayItemPickup()   => PlaySFX(itemPickupSound);

    // ── Música ────────────────────────────────────────────────────────────────
    public void PlayMusic(AudioClip clip)
    {
        if (clip == null || musicSource.clip == clip) return;

        if (musicFadeCoroutine != null)
            StopCoroutine(musicFadeCoroutine);

        musicFadeCoroutine = StartCoroutine(CrossfadeMusic(clip));
    }

    private IEnumerator CrossfadeMusic(AudioClip newClip)
    {
        float fadeTime = 0.8f;
        float elapsed = 0f;
        float startVol = musicSource.volume;

        // Fade out
        while (elapsed < fadeTime)
        {
            elapsed += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(startVol, 0f, elapsed / fadeTime);
            yield return null;
        }

        musicSource.clip = newClip;
        musicSource.Play();
        elapsed = 0f;

        // Fade in
        while (elapsed < fadeTime)
        {
            elapsed += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(0f, musicVolume * masterVolume, elapsed / fadeTime);
            yield return null;
        }
    }

    private void OnGameStateChanged(GameManager.GameState state)
    {
        switch (state)
        {
            case GameManager.GameState.Playing:  PlayMusic(gameMusic);    break;
            case GameManager.GameState.GameOver: PlayMusic(gameOverMusic); break;
            case GameManager.GameState.Victory:  PlayMusic(victoryMusic);  break;
            case GameManager.GameState.Menu:     PlayMusic(menuMusic);     break;
        }
    }

    // ── Control de volumen ────────────────────────────────────────────────────
    public void SetMasterVolume(float vol)
    {
        masterVolume = Mathf.Clamp01(vol);
        musicSource.volume = musicVolume * masterVolume;
    }

    public void SetSFXVolume(float vol) => sfxVolume = Mathf.Clamp01(vol);
    public void SetMusicVolume(float vol)
    {
        musicVolume = Mathf.Clamp01(vol);
        musicSource.volume = musicVolume * masterVolume;
    }
}
