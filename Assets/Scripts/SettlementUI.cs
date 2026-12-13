using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public sealed class SettlementUI : MonoBehaviour
{
    private static readonly CultureInfo _russianCulture = CultureInfo.GetCultureInfo("ru-RU");

    [SerializeField] private SettlementGame _game;
    [SerializeField] private SettlementAudio _settlementAudio;

    [Header("Controls")]
    [SerializeField] private Button _startButton;
    [SerializeField] private Button _pauseButton;
    [SerializeField] private Button _speedButton;
    [SerializeField] private Text _pauseLabel;
    [SerializeField] private Text _speedLabel;
    [SerializeField] private Text _soundLabel;
    [SerializeField] private Text _finalSoundLabel;

    [Header("Settlement")]
    [SerializeField] private Text _grainLabel;
    [SerializeField] private Text _peasantCountLabel;
    [SerializeField] private Text _warriorCountLabel;
    [SerializeField] private Text _dayNumberLabel;
    [SerializeField] private Text _dayTimerLabel;
    [SerializeField] private Image _dayProgress;
    [SerializeField] private Text _repelledRaidsLabel;
    [SerializeField] private Text _raidForecastLabel;
    [SerializeField] private Text _raidTimerLabel;
    [SerializeField] private Text _raidResultLabel;
    [SerializeField] private Image _raidResultBackground;
    [SerializeField] private Text _dailyEconomyLabel;
    [SerializeField] private Color _raidHighlightColor;

    [Header("Recruitment")]
    [SerializeField] private Button _hirePeasantButton;
    [SerializeField] private Button _hireWarriorButton;
    [SerializeField] private Text _peasantHireCostLabel;
    [SerializeField] private Text _warriorHireCostLabel;
    [SerializeField] private Text _peasantHireBlockLabel;
    [SerializeField] private Text _warriorHireBlockLabel;
    [SerializeField] private Text _hireStatusLabel;
    [SerializeField] private Image _hireProgress;

    [Header("Results")]
    [SerializeField] private CanvasGroup _gameplayControls;
    [SerializeField] private GameObject _finalOverlay;
    [SerializeField] private Text _finalTitleLabel;
    [SerializeField] private Text _finalSubtitleLabel;
    [SerializeField] private Text _finalDayLabel;
    [SerializeField] private Text _finalRaidsLabel;
    [SerializeField] private Text _finalHarvestLabel;
    [SerializeField] private Text _finalRationsLabel;
    [SerializeField] private Text _finalPeasantsHiredLabel;
    [SerializeField] private Text _finalWarriorsHiredLabel;
    [SerializeField] private Text _finalWarriorsFallenLabel;

    private Color _raidResultDefaultColor;
    private float _raidHighlightEndsAt;
    private int _displayedRaids;

    private void Awake() => _raidResultDefaultColor = _raidResultBackground.color;

    private void OnEnable() => _game.Changed += Render;

    private void OnDisable() => _game.Changed -= Render;

    private void Start()
    {
        Render();
        RenderSound();
    }

    private void LateUpdate()
    {
        _dayProgress.fillAmount = _game.DayProgress;
        _dayTimerLabel.text = Clock(_game.DayRemaining);
        string countdown = _game.PeacefulChecksRemaining > 0 ? "До проверки" : "До набега";
        _raidTimerLabel.text = _game.IsFinished ? "Партия окончена" : countdown + "  ·  " + Clock(_game.RaidCheckRemaining);
        _hireProgress.fillAmount = _game.HireProgress;
        _raidResultBackground.color = Color.Lerp(
            _raidResultDefaultColor, _raidHighlightColor, Mathf.Clamp01((_raidHighlightEndsAt - Time.unscaledTime) / 0.6f));
    }

    public void StartGame()
    {
        if (_game.StartGame())
            _settlementAudio.Click();
    }

    public void TogglePause()
    {
        if (_game.TogglePause())
            _settlementAudio.Click();
    }

    public void ToggleSpeed()
    {
        if (_game.ToggleSpeed())
            _settlementAudio.Click();
    }

    public void Restart()
    {
        _settlementAudio.Clear();
        _game.Restart();
        _settlementAudio.Click();
    }

    public void ToggleSound()
    {
        _settlementAudio.Toggle();
        RenderSound();
    }

    public void HirePeasant()
    {
        if (_game.TryHire(Recruit.Peasant))
            _settlementAudio.Click();
    }

    public void HireWarrior()
    {
        if (_game.TryHire(Recruit.Warrior))
            _settlementAudio.Click();
    }

    private void Render()
    {
        _startButton.interactable = _game.State == SessionState.Ready;
        _pauseButton.interactable = _game.State == SessionState.Running || _game.State == SessionState.Paused;
        _speedButton.interactable = _pauseButton.interactable;
        _pauseLabel.text = _game.State == SessionState.Paused ? "Продолжить" : "Пауза";
        _speedLabel.text = "×" + _game.Speed;
        _grainLabel.text = Number(_game.Grain);
        _peasantCountLabel.text = Number(_game.Peasants);
        _warriorCountLabel.text = Number(_game.Warriors);
        _dayNumberLabel.text = "Сутки " + _game.Day;
        _repelledRaidsLabel.text = _game.RaidsRepelled + " из " + _game.RaidsToWin;
        _dailyEconomyLabel.text = _game.RationsShort
            ? "Зерна на питание не хватило"
            : _game.Day == 1 && !_game.IsFinished
                ? "Урожай и питание учитываются в конце суток"
                : "Урожай  +" + Number(_game.LastHarvest) + "     ·     Питание  −" + Number(_game.LastRations);

        RenderRaid();
        RenderHire();
        _gameplayControls.interactable = !_game.IsFinished;
        _finalOverlay.SetActive(_game.IsFinished);
        if (_game.IsFinished)
            RenderFinal();
    }

    private void RenderRaid()
    {
        if (_game.PeacefulChecksRemaining > 0)
        {
            _raidForecastLabel.text = "Первый набег через " + _game.PeacefulChecksRemaining + " " +
                Plural(_game.PeacefulChecksRemaining, "цикл", "цикла", "циклов");
        }
        else
        {
            string ordinal = _game.RaidsFought == 0 ? "Первый" : "Следующий";
            _raidForecastLabel.text = _game.IsFinished
                ? "Последний набег  ·  " + Enemies(_game.LastRaidEnemies)
                : ordinal + " набег  ·  " + Enemies(_game.NextRaidEnemies);
        }

        _raidResultLabel.text = _game.RaidsFought == 0
            ? "Поселение готовится к первому набегу"
            : (_game.State == SessionState.Lost ? "Оборона прорвана" : "Набег отбит") +
                "  ·  " + Enemies(_game.LastRaidEnemies) + "  ·  потери " + Number(_game.LastRaidLosses);

        if (_displayedRaids != _game.RaidsFought)
        {
            _displayedRaids = _game.RaidsFought;
            _raidHighlightEndsAt = _displayedRaids > 0 ? Time.unscaledTime + 0.6f : 0;
        }
    }

    private void RenderHire()
    {
        RenderHireButton(Recruit.Peasant, _hirePeasantButton, _peasantHireCostLabel, _peasantHireBlockLabel);
        RenderHireButton(Recruit.Warrior, _hireWarriorButton, _warriorHireCostLabel, _warriorHireBlockLabel);

        switch (_game.PendingRecruit)
        {
            case Recruit.Peasant: _hireStatusLabel.text = "Крестьянин в пути"; break;
            case Recruit.Warrior: _hireStatusLabel.text = "Воин в пути"; break;
            default: _hireStatusLabel.text = "Место для найма свободно"; break;
        }
    }

    private void RenderHireButton(Recruit recruit, Button button, Text terms, Text block)
    {
        HireBlock reason = _game.GetHireBlock(recruit);
        button.interactable = reason == HireBlock.None;
        terms.text = _game.HireCost(recruit) + " зерна  ·  " +
            _game.HireDuration(recruit).ToString("0.##", _russianCulture) + " с";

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
        _soundLabel.text = _settlementAudio.Muted ? "Звук выкл" : "Звук вкл";
        _finalSoundLabel.text = _soundLabel.text;
    }

    private void RenderFinal()
    {
        bool won = _game.State == SessionState.Won;
        _finalTitleLabel.text = won ? "Поселение устояло" : "Поселение пало";
        _finalSubtitleLabel.text = won ? "Удержана последняя волна" : "Последняя волна прорвала оборону";
        _finalDayLabel.text = Number(_game.Day);
        _finalRaidsLabel.text = _game.RaidsRepelled + " из " + _game.RaidsToWin;
        _finalHarvestLabel.text = Number(_game.GrainProduced);
        _finalRationsLabel.text = Number(_game.GrainConsumed);
        _finalPeasantsHiredLabel.text = Number(_game.PeasantsHired);
        _finalWarriorsHiredLabel.text = Number(_game.WarriorsHired);
        _finalWarriorsFallenLabel.text = Number(_game.WarriorsFallen);
    }

    private static string Number(long value) => value.ToString("N0", _russianCulture);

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
