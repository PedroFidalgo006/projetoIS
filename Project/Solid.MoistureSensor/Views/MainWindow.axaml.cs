using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Solid.MoistureSensor.Views;

public partial class MainWindow : Window
{
    private const string BaseUrl = "http://localhost:8765/api/solid";
    private const string AppName = "app1";
    private const string ChannelName = "channel1";

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly List<string> _log = new();
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(5) };

    private bool _resourcesEnsured;
    private bool _isSending;

    public MainWindow()
    {
        InitializeComponent();

        // Ligações feitas aqui (depois do InitializeComponent) para evitar nulls durante o load do XAML
        HumiditySlider.PropertyChanged += (_, e) =>
        {
            if (e.Property == RangeBase.ValueProperty) UpdateDisplay();
        };
        AutoSendCheck.IsCheckedChanged += (_, _) => ApplyAutoSend();
        _timer.Tick += async (_, _) => await SendReadingAsync();
        Closed += (_, _) =>
        {
            _timer.Stop();
            _http.Dispose();
        };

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

    private async void OnSendClick(object? sender, RoutedEventArgs e) => await SendReadingAsync();

    private async Task EnsureResourcesAsync()
    {
        if (_resourcesEnsured) return;

        var appResp = await _http.GetAsync($"{BaseUrl}/{AppName}");
        if (appResp.StatusCode == HttpStatusCode.NotFound)
        {
            var appBody = new Dictionary<string, string>
            {
                ["res-type"] = "application",
                ["resource-name"] = AppName,
                ["resource-desc"] = "Moisture Sensor Application"
            };
            using var content = ToJsonContent(appBody);
            (await _http.PostAsync(BaseUrl, content)).EnsureSuccessStatusCode();
        }

        var chResp = await _http.GetAsync($"{BaseUrl}/{AppName}/{ChannelName}");
        if (chResp.StatusCode == HttpStatusCode.NotFound)
        {
            var chBody = new Dictionary<string, string>
            {
                ["res-type"] = "channel",
                ["resource-name"] = ChannelName,
                ["resource-desc"] = "Soil moisture readings"
            };
            using var content = ToJsonContent(chBody);
            (await _http.PostAsync($"{BaseUrl}/{AppName}", content)).EnsureSuccessStatusCode();
        }

        _resourcesEnsured = true;
    }

    private async Task SendReadingAsync()
    {
        if (_isSending) return;
        _isSending = true;

        var humidity = CurrentHumidity;
        string estado;
        try
        {
            await EnsureResourcesAsync();

            var recordBody = new Dictionary<string, string>
            {
                ["res-type"] = "data-record",
                ["content-type"] = "text/plain",
                ["content"] = humidity.ToString()
            };

            using var content = ToJsonContent(recordBody);
            var response = await _http.PostAsync($"{BaseUrl}/{AppName}/{ChannelName}", content);

            estado = response.IsSuccessStatusCode
                ? $"enviado ({(int)response.StatusCode})"
                : $"erro HTTP {(int)response.StatusCode}";
        }
        catch (Exception ex)
        {
            estado = $"erro: {ex.Message}";
        }
        finally
        {
            _isSending = false;
        }

        _log.Add($"{DateTime.Now:HH:mm:ss}  {estado}  {humidity} %");
        LogText.Text = string.Join(Environment.NewLine, _log.TakeLast(5).Reverse());
    }

    private static StringContent ToJsonContent(object payload) =>
        new(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
}
