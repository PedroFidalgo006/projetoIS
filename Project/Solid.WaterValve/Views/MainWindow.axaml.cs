using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Solid.WaterValve.Views;

public partial class MainWindow : Window
{
    private const int OpenBelow = 35;
    private const int CloseAbove = 60;

    private bool _isOpen;
    private DateTime _since = DateTime.Now;
    private readonly List<string> _log = new();

    public MainWindow()
    {
        InitializeComponent();

        SimSlider.PropertyChanged += (_, e) =>
        {
            if (e.Property == RangeBase.ValueProperty) OnReading((int)Math.Round(SimSlider.Value));
        };

        // estado inicial coerente com a leitura inicial (31 % -> abre)
        OnReading((int)Math.Round(SimSlider.Value));
    }

    // Chamado quando "chega" uma leitura de humidade.
    // Mais tarde, em vez do slider, isto é chamado pela notificação do middleware/MQTT.
    private void OnReading(int humidity)
    {
        LastHumidityText.Text = $"{humidity} %";

        if (humidity < OpenBelow && !_isOpen)
            SetState(true, $"humidade {humidity} % -> ABRIR");
        else if (humidity > CloseAbove && _isOpen)
            SetState(false, $"humidade {humidity} % -> FECHAR");
        else
            AddLog($"humidade {humidity} %");
    }

    private void OnOpenClick(object? sender, RoutedEventArgs e) => SetState(true, "manual -> ABRIR");
    private void OnCloseClick(object? sender, RoutedEventArgs e) => SetState(false, "manual -> FECHAR");

    private void SetState(bool open, string reason)
    {
        if (open != _isOpen || _log.Count == 0) _since = DateTime.Now;
        _isOpen = open;

        StateText.Text = open ? "ABERTA" : "FECHADA";
        StateText.Foreground = new SolidColorBrush(Color.Parse(open ? "#0B5C50" : "#8A1F1F"));
        StateIcon.Fill = new SolidColorBrush(Color.Parse(open ? "#0F7B6C" : "#B3261E"));
        SinceText.Text = open ? $"A regar desde as {_since:HH:mm:ss}" : $"Fechada desde as {_since:HH:mm:ss}";

        AddLog(reason);
    }

    private void AddLog(string text)
    {
        _log.Add($"{DateTime.Now:HH:mm:ss}  {text}");
        LogText.Text = string.Join(Environment.NewLine, _log.TakeLast(5).Reverse());
    }
}