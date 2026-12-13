using System;
using UnityEngine;

public enum SessionState { Ready, Running, Paused, Won, Lost }
public enum Recruit { None, Peasant, Warrior }
public enum HireBlock { None, Ready, Paused, Busy, InsufficientGrain, Finished }
public enum SettlementSound { Harvest, Raid, Peasant, Warrior, Rations }

public sealed class SettlementGame : MonoBehaviour
{
    [Header("Starting resources")]
    [SerializeField, Min(0)] private int _startingGrain = 24;
    [SerializeField, Min(0)] private int _startingPeasants = 4;
    [SerializeField, Min(0)] private int _startingWarriors = 3;

    [Header("Daily economy")]
    [SerializeField, Min(0.1f)] private float _dayDurationSeconds = 30f;
    [SerializeField, Min(0)] private int _grainPerPeasant = 7;
    [SerializeField, Min(0)] private int _grainPerResident = 1;

    [Header("Recruitment")]
    [SerializeField, Min(0)] private int _peasantCost = 6;
    [SerializeField, Min(0.1f)] private float _peasantHireSeconds = 3f;
    [SerializeField, Min(0)] private int _warriorCost = 6;
    [SerializeField, Min(0.1f)] private float _warriorHireSeconds = 2.5f;

    [Header("Raids")]
    [SerializeField, Min(0)] private int _peacefulCycles = 3;
    [SerializeField, Min(1)] private int _raidIntervalDays = 1;
    [SerializeField, Min(1)] private int _firstRaidEnemies = 1;
    [SerializeField, Min(0)] private int _extraEnemiesPerRaid = 1;
    [SerializeField, Min(1)] private int _raidsToWin = 10;

    private double _elapsedSeconds;
    private double _dayEndsAt;
    private double _recruitmentEndsAt;
    private long _raidChecks;
    private int _raidsFought;

    public event Action Changed;
    public event Action<SettlementSound> SoundPlayed;

    public SessionState State { get; private set; }
    public Recruit PendingRecruit { get; private set; }
    public int Speed { get; private set; }
    public long Day { get; private set; }
    public long Grain { get; private set; }
    public long Peasants { get; private set; }
    public long Warriors { get; private set; }
    public int RaidsRepelled { get; private set; }
    public long GrainProduced { get; private set; }
    public long GrainConsumed { get; private set; }
    public long PeasantsHired { get; private set; }
    public long WarriorsHired { get; private set; }
    public long WarriorsFallen { get; private set; }
    public long LastHarvest { get; private set; }
    public long LastRations { get; private set; }
    public bool RationsShort { get; private set; }
    public long LastRaidEnemies { get; private set; }
    public long LastRaidLosses { get; private set; }

    public int RaidsToWin => _raidsToWin;
    public bool IsFinished => State == SessionState.Won || State == SessionState.Lost;
    public int RaidsFought => _raidsFought;
    public long PeacefulChecksRemaining => Math.Max(0, _peacefulCycles - _raidChecks);
    public long NextRaidEnemies => _firstRaidEnemies + (long)_raidsFought * _extraEnemiesPerRaid;
    public double DayRemaining => Math.Max(0, _dayEndsAt - _elapsedSeconds);
    public double RaidCheckRemaining => DayRemaining + (_raidIntervalDays - 1L - (Day - 1) % _raidIntervalDays) * (double)_dayDurationSeconds;
    public float DayProgress => (float)(1 - DayRemaining / _dayDurationSeconds);
    public float HireProgress => PendingRecruit == Recruit.None
        ? 0f
        : (float)(1 - (_recruitmentEndsAt - _elapsedSeconds) / HireDuration(PendingRecruit));

    private void OnValidate()
    {
        _dayDurationSeconds = Mathf.Max(0.1f, _dayDurationSeconds);
        _peasantHireSeconds = Mathf.Max(0.1f, _peasantHireSeconds);
        _warriorHireSeconds = Mathf.Max(0.1f, _warriorHireSeconds);
        _peacefulCycles = Mathf.Max(0, _peacefulCycles);
        _raidIntervalDays = Mathf.Max(1, _raidIntervalDays);
        _firstRaidEnemies = Mathf.Max(1, _firstRaidEnemies);
        _raidsToWin = Mathf.Max(1, _raidsToWin);
    }

    private void Awake()
    {
        OnValidate();
        Restart();
    }

    private void Update() => Advance(Time.unscaledDeltaTime);

    public void Restart()
    {
        State = SessionState.Ready;
        PendingRecruit = Recruit.None;
        Speed = 1;
        Day = 1;
        Grain = _startingGrain;
        Peasants = _startingPeasants;
        Warriors = _startingWarriors;
        RaidsRepelled = 0;
        GrainProduced = 0;
        GrainConsumed = 0;
        PeasantsHired = 0;
        WarriorsHired = 0;
        WarriorsFallen = 0;
        LastHarvest = 0;
        LastRations = 0;
        RationsShort = false;
        LastRaidEnemies = 0;
        LastRaidLosses = 0;
        _elapsedSeconds = 0;
        _dayEndsAt = _dayDurationSeconds;
        _recruitmentEndsAt = double.PositiveInfinity;
        _raidChecks = 0;
        _raidsFought = 0;
        Changed?.Invoke();
    }

    public bool StartGame()
    {
        if (State != SessionState.Ready)
            return false;

        State = SessionState.Running;
        Changed?.Invoke();
        return true;
    }

    public bool TogglePause()
    {
        switch (State)
        {
            case SessionState.Running:
                State = SessionState.Paused;
                break;
            case SessionState.Paused:
                State = SessionState.Running;
                break;
            default:
                return false;
        }

        Changed?.Invoke();
        return true;
    }

    public bool ToggleSpeed()
    {
        if (State != SessionState.Running && State != SessionState.Paused)
            return false;

        Speed = Speed == 1 ? 3 : 1;
        Changed?.Invoke();
        return true;
    }

    public int HireCost(Recruit recruit) => recruit == Recruit.Peasant ? _peasantCost : _warriorCost;

    public float HireDuration(Recruit recruit) => recruit == Recruit.Peasant ? _peasantHireSeconds : _warriorHireSeconds;

    public HireBlock GetHireBlock(Recruit recruit)
    {
        if (State == SessionState.Ready)
            return HireBlock.Ready;
        if (State == SessionState.Paused)
            return HireBlock.Paused;
        if (IsFinished)
            return HireBlock.Finished;
        if (PendingRecruit != Recruit.None)
            return HireBlock.Busy;

        return Grain < HireCost(recruit) ? HireBlock.InsufficientGrain : HireBlock.None;
    }

    public bool TryHire(Recruit recruit)
    {
        if ((recruit != Recruit.Peasant && recruit != Recruit.Warrior) || GetHireBlock(recruit) != HireBlock.None)
            return false;

        Grain -= HireCost(recruit);
        PendingRecruit = recruit;
        _recruitmentEndsAt = _elapsedSeconds + HireDuration(recruit);
        Changed?.Invoke();
        return true;
    }

    public void Advance(double realSeconds)
    {
        if (State != SessionState.Running || realSeconds <= 0 || double.IsNaN(realSeconds))
            return;

        double frameEnd = _elapsedSeconds + realSeconds * Speed;
        while (State == SessionState.Running)
        {
            // Recruitment takes precedence when both deadlines coincide.
            double nextEvent = Math.Min(_recruitmentEndsAt, _dayEndsAt);
            if (nextEvent > frameEnd)
            {
                _elapsedSeconds = frameEnd;
                break;
            }

            _elapsedSeconds = nextEvent;
            if (_recruitmentEndsAt <= _dayEndsAt)
                CompleteHire();
            else
                CloseDay();

            Changed?.Invoke();
        }
    }

    private void CompleteHire()
    {
        Recruit finished = PendingRecruit;
        _recruitmentEndsAt = double.PositiveInfinity;
        PendingRecruit = Recruit.None;

        if (finished == Recruit.Peasant)
        {
            Peasants++;
            PeasantsHired++;
            SoundPlayed?.Invoke(SettlementSound.Peasant);
            return;
        }

        Warriors++;
        WarriorsHired++;
        SoundPlayed?.Invoke(SettlementSound.Warrior);
    }

    private void CloseDay()
    {
        LastHarvest = Peasants * _grainPerPeasant;
        Grain += LastHarvest;
        GrainProduced += LastHarvest;
        if (LastHarvest > 0)
            SoundPlayed?.Invoke(SettlementSound.Harvest);

        long needed = (Peasants + Warriors) * _grainPerResident;
        LastRations = Math.Min(needed, Grain);
        RationsShort = LastRations < needed;
        Grain -= LastRations;
        GrainConsumed += LastRations;
        if (LastRations > 0)
            SoundPlayed?.Invoke(SettlementSound.Rations);

        if (Day % _raidIntervalDays == 0)
        {
            _raidChecks++;
            if (_raidChecks > _peacefulCycles)
                FightRaid();
        }

        if (IsFinished)
            return;

        Day++;
        _dayEndsAt += _dayDurationSeconds;
    }

    private void FightRaid()
    {
        LastRaidEnemies = NextRaidEnemies;
        _raidsFought++;
        LastRaidLosses = Math.Min(Warriors, LastRaidEnemies);
        Warriors -= LastRaidLosses;
        WarriorsFallen += LastRaidLosses;
        SoundPlayed?.Invoke(SettlementSound.Raid);

        // A tie repels the raid even though no warriors survive.
        if (LastRaidLosses < LastRaidEnemies)
        {
            State = SessionState.Lost;
            return;
        }

        RaidsRepelled++;
        if (RaidsRepelled >= _raidsToWin)
            State = SessionState.Won;
    }
}
