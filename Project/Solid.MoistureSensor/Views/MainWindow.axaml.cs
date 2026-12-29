using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;

namespace Solid.MoistureSensor.Views;

public partial class MainWindow : Window
{
    private const string BaseUrl = "http://localhost:8765/api/solid";
    private const string AppName = "app1";
    private const string ChannelName = "channel1";

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Random _random = new();
    private int _humidity = 50;
    private readonly List<string> _log = new();
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(5) };

    private bool _resourcesEnsured;
    private bool _isSending;

    public MainWindow()
    {
        InitializeComponent();

        // Ligações feitas aqui (depois do InitializeComponent) para evitar nulls durante o load do XAML
        _timer.Tick += async (_, _) =>
        {
            ReadHumidity();
            if (AutoSendCheck.IsChecked == true)
                await SendReadingAsync();
        };

        // R13: ao arrancar regista logo a application e o channel (se faltarem) e envia a primeira leitura
        Loaded += async (_, _) =>
        {
            ReadHumidity();
            await SendReadingAsync();
        };

        Closed += (_, _) =>
        {
            _timer.Stop();
            _http.Dispose();
        };

        _timer.Start();
    }

    private async void OnSendClick(object? sender, RoutedEventArgs e) => await SendReadingAsync();

    // R13: só cria a application e o channel se ainda não existirem (GET devolve 404)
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

    // R14: gera a humidade (0 a 100 %) e mostra-a
    private async Task ReadHumidity()
    {
        _humidity = Math.Clamp(_humidity + _random.Next(-2, 3), 0, 100);
        HumidityText.Text = $"{_humidity} %";
        HumidityBar.Value = _humidity;
    }

    // R14: envia a última leitura como data-record
    private async Task SendReadingAsync()
    {
        int humidity = _humidity;    

        // Se o envio anterior ainda não acabou, esta leitura só é mostrada
        if (_isSending) return;
        _isSending = true;

        bool enviado = false;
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

            // O channel foi apagado entretanto: volta a ser criado no próximo envio
            if (response.StatusCode == HttpStatusCode.NotFound) _resourcesEnsured = false;

            enviado = response.IsSuccessStatusCode;
            estado = enviado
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

        StatusText.Text = enviado ? "Ligado ao middleware SOLID" : "Sem ligação ao middleware SOLID";
        StatusDot.Fill = enviado ? Brushes.SeaGreen : Brushes.Firebrick;

        _log.Add($"{DateTime.Now:HH:mm:ss}  {estado}  {humidity} %");
        LogText.Text = string.Join(Environment.NewLine, _log.TakeLast(5).Reverse());
    }

    private static StringContent ToJsonContent(object payload) =>
        new(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
}
