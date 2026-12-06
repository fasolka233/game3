using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public sealed class SettlementUI : MonoBehaviour
{
    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    [SerializeField] private SettlementGame game;
    [SerializeField] private SettlementAudio audioEffects;

    [Header("Controls")]
    [SerializeField] private Button start;
    [SerializeField] private Button pause;
    [SerializeField] private Button speed;
    [SerializeField] private Text pauseLabel;
    [SerializeField] private Text speedLabel;
    [SerializeField] private Text soundLabel;
    [SerializeField] private Text finalSoundLabel;

    [Header("Settlement")]
    [SerializeField] private Text grain;
    [SerializeField] private Text peasants;
    [SerializeField] private Text warriors;
    [SerializeField] private Text day;
    [SerializeField] private Text dayClock;
    [SerializeField] private Image dayProgress;
    [SerializeField] private Text raidCount;
    [SerializeField] private Text raidForecast;
    [SerializeField] private Text raidClock;
    [SerializeField] private Text raidResult;
    [SerializeField] private Image raidResultBackground;
    [SerializeField] private Text rations;
    [SerializeField] private Color raidHighlight;

    [Header("Recruitment")]
    [SerializeField] private Button hirePeasant;
    [SerializeField] private Button hireWarrior;
    [SerializeField] private Text peasantTerms;
    [SerializeField] private Text warriorTerms;
    [SerializeField] private Text peasantBlock;
    [SerializeField] private Text warriorBlock;
    [SerializeField] private Text hireStatus;
    [SerializeField] private Image hireProgress;

    [Header("Results")]
    [SerializeField] private CanvasGroup gameplayControls;
    [SerializeField] private GameObject finalOverlay;
    [SerializeField] private Text finalTitle;
    [SerializeField] private Text finalSubtitle;
    [SerializeField] private Text finalDay;
    [SerializeField] private Text finalRaids;
    [SerializeField] private Text finalHarvest;
    [SerializeField] private Text finalRations;
    [SerializeField] private Text finalPeasants;
    [SerializeField] private Text finalWarriors;
    [SerializeField] private Text finalLosses;

    private Color raidResultColor;
    private float flashUntil;
    private int displayedRaids;

    private void Awake() => raidResultColor = raidResultBackground.color;

    private void OnEnable() => game.Changed += Render;

    private void OnDisable() => game.Changed -= Render;

    private void Start()
    {
        Render();
        RenderSound();
    }

    private void LateUpdate()
    {
        dayProgress.fillAmount = game.DayProgress;
        dayClock.text = Clock(game.DayRemaining);
        string countdown = game.PeacefulChecksRemaining > 0 ? "До проверки" : "До набега";
        raidClock.text = game.IsFinished ? "Партия окончена" : countdown + "  ·  " + Clock(game.RaidCheckRemaining);
        hireProgress.fillAmount = game.HireProgress;
        raidResultBackground.color = Color.Lerp(
            raidResultColor, raidHighlight, Mathf.Clamp01((flashUntil - Time.unscaledTime) / 0.6f));
    }

    public void StartGame()
    {
        if (game.StartGame())
            audioEffects.Click();
    }

    public void TogglePause()
    {
        if (game.TogglePause())
            audioEffects.Click();
    }

    public void ToggleSpeed()
    {
        if (game.ToggleSpeed())
            audioEffects.Click();
    }

    public void Restart()
    {
        audioEffects.Clear();
        game.Restart();
        audioEffects.Click();
    }

    public void ToggleSound()
    {
        audioEffects.Toggle();
        RenderSound();
    }

    public void HirePeasant()
    {
        if (game.TryHire(Recruit.Peasant))
            audioEffects.Click();
    }

    public void HireWarrior()
    {
        if (game.TryHire(Recruit.Warrior))
            audioEffects.Click();
    }

    private void Render()
    {
        start.interactable = game.State == SessionState.Ready;
        pause.interactable = game.State == SessionState.Running || game.State == SessionState.Paused;
        speed.interactable = pause.interactable;
        pauseLabel.text = game.State == SessionState.Paused ? "Продолжить" : "Пауза";
        speedLabel.text = "×" + game.Speed;
        grain.text = Number(game.Grain);
        peasants.text = Number(game.Peasants);
        warriors.text = Number(game.Warriors);
        day.text = "Сутки " + game.Day;
        raidCount.text = game.RaidsRepelled + " из " + game.RaidsToWin;
        rations.text = game.RationsShort
            ? "Зерна на питание не хватило"
            : game.Day == 1 && !game.IsFinished
                ? "Урожай и питание учитываются в конце суток"
                : "Урожай  +" + Number(game.LastHarvest) + "     ·     Питание  −" + Number(game.LastRations);

        RenderRaid();
        RenderHire();
        gameplayControls.interactable = !game.IsFinished;
        finalOverlay.SetActive(game.IsFinished);
        if (game.IsFinished)
            RenderFinal();
    }

    private void RenderRaid()
    {
        if (game.PeacefulChecksRemaining > 0)
        {
            raidForecast.text = "Первый набег через " + game.PeacefulChecksRemaining + " " +
                Plural(game.PeacefulChecksRemaining, "цикл", "цикла", "циклов");
        }
        else
        {
            string ordinal = game.RaidsFought == 0 ? "Первый" : "Следующий";
            raidForecast.text = game.IsFinished
                ? "Последний набег  ·  " + Enemies(game.LastRaidEnemies)
                : ordinal + " набег  ·  " + Enemies(game.NextRaidEnemies);
        }

        raidResult.text = game.RaidsFought == 0
            ? "Поселение готовится к первому набегу"
            : (game.State == SessionState.Lost ? "Оборона прорвана" : "Набег отбит") +
                "  ·  " + Enemies(game.LastRaidEnemies) + "  ·  потери " + Number(game.LastRaidLosses);

        if (displayedRaids != game.RaidsFought)
        {
            displayedRaids = game.RaidsFought;
            flashUntil = displayedRaids > 0 ? Time.unscaledTime + 0.6f : 0;
        }
    }

    private void RenderHire()
    {
        RenderHireButton(Recruit.Peasant, hirePeasant, peasantTerms, peasantBlock);
        RenderHireButton(Recruit.Warrior, hireWarrior, warriorTerms, warriorBlock);

        switch (game.PendingRecruit)
        {
            case Recruit.Peasant: hireStatus.text = "Крестьянин в пути"; break;
            case Recruit.Warrior: hireStatus.text = "Воин в пути"; break;
            default: hireStatus.text = "Место для найма свободно"; break;
        }
    }

    private void RenderHireButton(Recruit recruit, Button button, Text terms, Text block)
    {
        HireBlock reason = game.GetHireBlock(recruit);
        button.interactable = reason == HireBlock.None;
        terms.text = game.HireCost(recruit) + " зерна  ·  " +
            game.HireDuration(recruit).ToString("0.##", Russian) + " с";

        switch (reason)
        {
            case HireBlock.Ready: block.text = "Начните игру"; break;
            case HireBlock.Paused: block.text = "Пауза"; break;
            case HireBlock.Busy: block.text = "Идёт найм"; break;
            case HireBlock.InsufficientGrain: block.text = "Не хватает зерна"; break;
            case HireBlock.Finished: block.text = "Партия окончена"; break;
            default: block.text = ""; break;
        }
    }

    private void RenderSound()
    {
        soundLabel.text = audioEffects.Muted ? "Звук выкл" : "Звук вкл";
        finalSoundLabel.text = soundLabel.text;
    }

    private void RenderFinal()
    {
        bool won = game.State == SessionState.Won;
        finalTitle.text = won ? "Поселение устояло" : "Поселение пало";
        finalSubtitle.text = won ? "Удержана последняя волна" : "Последняя волна прорвала оборону";
        finalDay.text = Number(game.Day);
        finalRaids.text = game.RaidsRepelled + " из " + game.RaidsToWin;
        finalHarvest.text = Number(game.GrainProduced);
        finalRations.text = Number(game.GrainConsumed);
        finalPeasants.text = Number(game.PeasantsHired);
        finalWarriors.text = Number(game.WarriorsHired);
        finalLosses.text = Number(game.WarriorsFallen);
    }

    private static string Number(long value) => value.ToString("N0", Russian);

    private static string Enemies(long count) => Number(count) + " " + Plural(count, "враг", "врага", "врагов");

    private static string Plural(long count, string one, string few, string many)
    {
        long tail = count % 100;
        if (tail >= 11 && tail <= 14)
            return many;

        switch (count % 10)
        {
            case 1: return one;
            case 2:
            case 3:
            case 4: return few;
            default: return many;
        }
    }

    private static string Clock(double seconds)
    {
        long total = (long)Math.Ceiling(seconds);
        return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
    }
}
