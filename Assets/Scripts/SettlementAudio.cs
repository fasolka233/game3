using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class SettlementAudio : MonoBehaviour
{
    [SerializeField] private SettlementGame game;
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip click;
    [SerializeField] private AudioClip harvest;
    [SerializeField] private AudioClip raid;
    [SerializeField] private AudioClip peasant;
    [SerializeField] private AudioClip warrior;
    [SerializeField] private AudioClip rations;

    private const double EffectGap = 0.035;
    private readonly Queue<AudioClip> pending = new Queue<AudioClip>();
    private double nextEffectAt;

    public bool Muted { get; private set; }

    private void OnEnable() => game.SoundPlayed += Enqueue;

    private void OnDisable()
    {
        game.SoundPlayed -= Enqueue;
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
        pending.Clear();
        source.Stop();
        nextEffectAt = 0;
    }

    public void Click()
    {
        if (!Muted)
            source.PlayOneShot(click, 0.64f);
    }

    private void Enqueue(SettlementSound sound)
    {
        if (Muted)
            return;

        switch (sound)
        {
            case SettlementSound.Harvest: pending.Enqueue(harvest); break;
            case SettlementSound.Raid: pending.Enqueue(raid); break;
            case SettlementSound.Peasant: pending.Enqueue(peasant); break;
            case SettlementSound.Warrior: pending.Enqueue(warrior); break;
            case SettlementSound.Rations: pending.Enqueue(rations); break;
        }
    }

    private void Update()
    {
        if (pending.Count == 0 || AudioSettings.dspTime < nextEffectAt)
            return;

        AudioClip clip = pending.Dequeue();
        source.PlayOneShot(clip);
        nextEffectAt = AudioSettings.dspTime + clip.length + EffectGap;
    }
}
