using System;
using UnityEngine;

public enum SessionState { Ready, Running, Paused, Won, Lost }
public enum Recruit { None, Peasant, Warrior }
public enum HireBlock { None, Ready, Paused, Busy, InsufficientGrain, Finished }
public enum SettlementSound { Harvest, Raid, Peasant, Warrior, Rations }

public sealed class SettlementGame : MonoBehaviour
{
    [Header("Starting resources")]
    [SerializeField, Min(0)] private int startingGrain = 24;
    [SerializeField, Min(0)] private int startingPeasants = 4;
    [SerializeField, Min(0)] private int startingWarriors = 3;

    [Header("Daily economy")]
    [SerializeField, Min(0.1f)] private float daySeconds = 30f;
    [SerializeField, Min(0)] private int grainPerPeasant = 7;
    [SerializeField, Min(0)] private int grainPerResident = 1;

    [Header("Recruitment")]
    [SerializeField, Min(0)] private int peasantCost = 6;
    [SerializeField, Min(0.1f)] private float peasantSeconds = 3f;
    [SerializeField, Min(0)] private int warriorCost = 6;
    [SerializeField, Min(0.1f)] private float warriorSeconds = 2.5f;

    [Header("Raids")]
    [SerializeField, Min(0)] private int peacefulCycles = 3;
    [SerializeField, Min(1)] private int raidIntervalDays = 1;
    [SerializeField, Min(1)] private int firstRaidEnemies = 1;
    [SerializeField, Min(0)] private int enemyGrowth = 1;
    [SerializeField, Min(1)] private int raidsToWin = 10;

    private double elapsed;
    private double nextDayAt;
    private double recruitmentEndsAt;
    private long checks;
    private int raidsFought;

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

    public int RaidsToWin => raidsToWin;
    public bool IsFinished => State == SessionState.Won || State == SessionState.Lost;
    public int RaidsFought => raidsFought;
    public long PeacefulChecksRemaining => Math.Max(0, peacefulCycles - checks);
    public long NextRaidEnemies => firstRaidEnemies + (long)raidsFought * enemyGrowth;
    public double DayRemaining => Math.Max(0, nextDayAt - elapsed);
    public double RaidCheckRemaining => DayRemaining + (raidIntervalDays - 1L - (Day - 1) % raidIntervalDays) * (double)daySeconds;
    public float DayProgress => (float)(1 - DayRemaining / daySeconds);
    public float HireProgress => PendingRecruit == Recruit.None
        ? 0f
        : (float)(1 - (recruitmentEndsAt - elapsed) / HireDuration(PendingRecruit));

    private void OnValidate()
    {
        daySeconds = Mathf.Max(0.1f, daySeconds);
        peasantSeconds = Mathf.Max(0.1f, peasantSeconds);
        warriorSeconds = Mathf.Max(0.1f, warriorSeconds);
        peacefulCycles = Mathf.Max(0, peacefulCycles);
        raidIntervalDays = Mathf.Max(1, raidIntervalDays);
        firstRaidEnemies = Mathf.Max(1, firstRaidEnemies);
        raidsToWin = Mathf.Max(1, raidsToWin);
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
        Grain = startingGrain;
        Peasants = startingPeasants;
        Warriors = startingWarriors;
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
        elapsed = 0;
        nextDayAt = daySeconds;
        recruitmentEndsAt = double.PositiveInfinity;
        checks = 0;
        raidsFought = 0;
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

    public int HireCost(Recruit recruit) => recruit == Recruit.Peasant ? peasantCost : warriorCost;

    public float HireDuration(Recruit recruit) => recruit == Recruit.Peasant ? peasantSeconds : warriorSeconds;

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
        recruitmentEndsAt = elapsed + HireDuration(recruit);
        Changed?.Invoke();
        return true;
    }

    public void Advance(double realSeconds)
    {
        if (State != SessionState.Running || realSeconds <= 0 || double.IsNaN(realSeconds))
            return;

        double frameEnd = elapsed + realSeconds * Speed;
        while (State == SessionState.Running)
        {
            // Recruitment takes precedence when both deadlines coincide.
            double nextEvent = Math.Min(recruitmentEndsAt, nextDayAt);
            if (nextEvent > frameEnd)
            {
                elapsed = frameEnd;
                break;
            }

            elapsed = nextEvent;
            if (recruitmentEndsAt <= nextDayAt)
                CompleteHire();
            else
                CloseDay();

            Changed?.Invoke();
        }
    }

    private void CompleteHire()
    {
        Recruit finished = PendingRecruit;
        recruitmentEndsAt = double.PositiveInfinity;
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
        LastHarvest = Peasants * grainPerPeasant;
        Grain += LastHarvest;
        GrainProduced += LastHarvest;
        if (LastHarvest > 0)
            SoundPlayed?.Invoke(SettlementSound.Harvest);

        long needed = (Peasants + Warriors) * grainPerResident;
        LastRations = Math.Min(needed, Grain);
        RationsShort = LastRations < needed;
        Grain -= LastRations;
        GrainConsumed += LastRations;
        if (LastRations > 0)
            SoundPlayed?.Invoke(SettlementSound.Rations);

        if (Day % raidIntervalDays == 0)
        {
            checks++;
            if (checks > peacefulCycles)
                FightRaid();
        }

        if (IsFinished)
            return;

        Day++;
        nextDayAt += daySeconds;
    }

    private void FightRaid()
    {
        LastRaidEnemies = NextRaidEnemies;
        raidsFought++;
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
        if (RaidsRepelled >= raidsToWin)
            State = SessionState.Won;
    }
}
