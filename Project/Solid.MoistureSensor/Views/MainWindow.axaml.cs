using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Solid.MoistureSensor.Views;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly List<string> _log = new();

    public MainWindow()
    {
        InitializeComponent();

        // Ligações feitas aqui (depois do InitializeComponent) para evitar nulls durante o load do XAML
        HumiditySlider.PropertyChanged += (_, e) =>
        {
            if (e.Property == RangeBase.ValueProperty) UpdateDisplay();
        };
        AutoSendCheck.IsCheckedChanged += (_, _) => ApplyAutoSend();
        _timer.Tick += (_, _) => SendReading();

        UpdateDisplay();
        ApplyAutoSend();
    }

    private int CurrentHumidity => (int)Math.Round(HumiditySlider.Value);

    private void UpdateDisplay()
    {
        HumidityText.Text = $"{CurrentHumidity} %";
        HumidityBar.Value = CurrentHumidity;
    }

    private void ApplyAutoSend()
    {
        if (AutoSendCheck.IsChecked == true) _timer.Start();
        else _timer.Stop();
    }

    private void OnSendClick(object? sender, RoutedEventArgs e) => SendReading();

    private void SendReading()
    {
        // Aqui, mais tarde, é onde entra o POST ao middleware.
        // Por agora só regista localmente.
        _log.Add($"{DateTime.Now:HH:mm:ss}  envio local  {CurrentHumidity} %");
        LogText.Text = string.Join(Environment.NewLine, _log.TakeLast(5).Reverse());
    }
}