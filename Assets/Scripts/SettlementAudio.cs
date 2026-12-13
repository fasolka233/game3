using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class SettlementAudio : MonoBehaviour
{
    [SerializeField] private SettlementGame _game;
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _clickClip;
    [SerializeField] private AudioClip _harvestClip;
    [SerializeField] private AudioClip _raidClip;
    [SerializeField] private AudioClip _peasantHireClip;
    [SerializeField] private AudioClip _warriorHireClip;
    [SerializeField] private AudioClip _rationsClip;

    private const double EFFECT_GAP = 0.035;
    private readonly Queue<AudioClip> _queuedClips = new Queue<AudioClip>();
    private double _nextEffectAt;

    public bool Muted { get; private set; }

    private void OnEnable() => _game.SoundPlayed += Enqueue;

    private void OnDisable()
    {
        _game.SoundPlayed -= Enqueue;
        Clear();
    }

    public void Toggle()
    {
        Muted = !Muted;
        if (Muted)
            Clear();
        else
            Click();
    }

    public void Clear()
    {
        _queuedClips.Clear();
        _audioSource.Stop();
        _nextEffectAt = 0;
    }

    public void Click()
    {
        if (!Muted)
            _audioSource.PlayOneShot(_clickClip, 0.64f);
    }

    private void Enqueue(SettlementSound sound)
    {
        if (Muted)
            return;

        switch (sound)
        {
            case SettlementSound.Harvest: _queuedClips.Enqueue(_harvestClip); break;
            case SettlementSound.Raid: _queuedClips.Enqueue(_raidClip); break;
            case SettlementSound.Peasant: _queuedClips.Enqueue(_peasantHireClip); break;
            case SettlementSound.Warrior: _queuedClips.Enqueue(_warriorHireClip); break;
            case SettlementSound.Rations: _queuedClips.Enqueue(_rationsClip); break;
        }
    }

    private void Update()
    {
        if (_queuedClips.Count == 0 || AudioSettings.dspTime < _nextEffectAt)
            return;

        AudioClip clip = _queuedClips.Dequeue();
        _audioSource.PlayOneShot(clip);
        _nextEffectAt = AudioSettings.dspTime + clip.length + EFFECT_GAP;
    }
}
