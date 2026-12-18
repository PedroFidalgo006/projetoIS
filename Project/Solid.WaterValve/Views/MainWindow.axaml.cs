using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using System.Xml;
using System.Xml.Schema;

namespace Solid.WaterValve.Views;

public partial class MainWindow : Window
{
    private const int OpenBelow = 35;
    private const int CloseAbove = 60;

    private const string SolidBaseUrl = "http://localhost:8765/api/solid";
    private const string SensorApp = "app1";
    private const string SensorChannel = "channel1";
    private const string SubscriptionName = "water-valve-sub";
    private const string ListenerUrl = "http://localhost:9050/notifications/";

    private bool _isOpen;
    private DateTime _since = DateTime.Now;
    private readonly List<string> _log = new();
    private readonly CancellationTokenSource _cts = new();
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(5) };
    private readonly HttpListener _listener = new();

    public MainWindow()
    {
        InitializeComponent();

        // O slider fica só para testar a válvula sem o sensor aberto.
        

        Closed += (_, _) =>
        {
            _cts.Cancel();
            if (_listener.IsListening) _listener.Stop();
            _listener.Close();
            _http.Dispose();
        };

        LastHumidityText.Text = "— %";
        SetState(false, "à espera de notificações do SOLID");
        _ = StartAsync();
    }

    private async Task StartAsync()
    {
        await RegisterSubscriptionAsync();
        await ListenNotificationsAsync();
    }

    // Regista a subscrição no middleware SOLID (evt = 1 -> criação de data-record).
    private async Task RegisterSubscriptionAsync()
    {
        try
        {
            var payload = new Dictionary<string, object>
            {
                ["res-type"] = "subscription",
                ["resource-name"] = SubscriptionName,
                ["evt"] = 1,
                ["endpoint"] = ListenerUrl
            };

            using var content = new StringContent(
                JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            var response = await _http.PostAsync($"{SolidBaseUrl}/{SensorApp}/{SensorChannel}", content);
            AddLog(response.IsSuccessStatusCode
                ? $"subscrição registada ({(int)response.StatusCode})"
                : $"erro ao subscrever (HTTP {(int)response.StatusCode})");
        }
        catch (Exception ex)
        {
            AddLog($"erro ao ligar ao SOLID: {ex.Message}");
        }
    }

    // Recebe notificações HTTP POST enviadas pelo middleware SOLID.
    private async Task ListenNotificationsAsync()
    {
        try
        {
            _listener.Prefixes.Add(ListenerUrl);
            _listener.Start();
            AddLog($"a escutar notificações em {ListenerUrl}");

            while (!_cts.IsCancellationRequested)
            {
                var context = await _listener.GetContextAsync().WaitAsync(_cts.Token);
                _ = HandleNotificationAsync(context);
            }
        }
        catch (OperationCanceledException) { }
        catch (HttpListenerException) { }
        catch (ObjectDisposedException) { }
        catch (Exception ex)
        {
            Dispatcher.UIThread.Post(() => AddLog($"erro a escutar: {ex.Message}"));
        }
    }

    private async Task HandleNotificationAsync(HttpListenerContext context)
    {
        try
        {
            using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            var body = await reader.ReadToEndAsync();
            SaveAndValidateNotificationXml(body);

            if (TryExtractHumidity(body, out var humidity))
            {
                Dispatcher.UIThread.Post(() => OnReading(humidity));
                context.Response.StatusCode = 200;
            }
            else
            {
                Dispatcher.UIThread.Post(() => AddLog("notificação inválida"));
                context.Response.StatusCode = 400;
            }
        }
        catch (Exception ex)
        {
            Dispatcher.UIThread.Post(() => AddLog($"erro notificação: {ex.Message}"));
            context.Response.StatusCode = 500;
        }
        finally
        {
            context.Response.Close();
        }
    }

    private void SaveAndValidateNotificationXml(string json)
    {
        try
        {
            using var jsonDoc = JsonDocument.Parse(json);
            var root = jsonDoc.RootElement;

            var xmlDoc = new XmlDocument();
            xmlDoc.AppendChild(xmlDoc.CreateXmlDeclaration("1.0", "utf-8", null));

            var notificationEl = xmlDoc.CreateElement("notification");
            xmlDoc.AppendChild(notificationEl);

            AppendTextElement(xmlDoc, notificationEl, "event", GetJsonString(root, "event"));
            AppendTextElement(xmlDoc, notificationEl, "resource-path", GetJsonString(root, "resource-path"));
            AppendTextElement(
                xmlDoc,
                notificationEl,
                "received-at",
                DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture));

            var dataRecordEl = xmlDoc.CreateElement("data-record");
            notificationEl.AppendChild(dataRecordEl);

            if (root.TryGetProperty("data-record", out var dr) && dr.ValueKind == JsonValueKind.Object)
            {
                AppendTextElement(xmlDoc, dataRecordEl, "res-type", GetJsonString(dr, "res-type"));
                AppendTextElement(xmlDoc, dataRecordEl, "resource-name", GetJsonString(dr, "resource-name"));
                AppendTextElement(xmlDoc, dataRecordEl, "content-type", GetJsonString(dr, "content-type"));
                AppendTextElement(xmlDoc, dataRecordEl, "content", GetJsonString(dr, "content"));
                AppendTextElement(xmlDoc, dataRecordEl, "dt-creation", GetJsonString(dr, "dt-creation"));

                string dtExpiration = GetJsonString(dr, "dt-expiration");
                if (!string.IsNullOrWhiteSpace(dtExpiration))
                    AppendTextElement(xmlDoc, dataRecordEl, "dt-expiration", dtExpiration);
            }

            string xsdPath = Path.Combine(AppContext.BaseDirectory, "notification.xsd");
            if (!File.Exists(xsdPath))
            {
                Dispatcher.UIThread.Post(() => AddLog("XSD não encontrado: notification.xsd"));
                return;
            }

            xmlDoc.Schemas.Add(null, xsdPath);

            bool isValid = true;
            string? validationError = null;
            ValidationEventHandler validationHandler = (_, args) =>
            {
                isValid = false;
                validationError ??= args.Message;
            };

            xmlDoc.Validate(validationHandler);

            string notificationsDir = Path.Combine(AppContext.BaseDirectory, "Notifications");
            Directory.CreateDirectory(notificationsDir);

            string fileName = $"notification_{DateTime.Now:yyyyMMdd_HHmmss_fff}.xml";
            string filePath = Path.Combine(notificationsDir, fileName);
            xmlDoc.Save(filePath);

            Dispatcher.UIThread.Post(() => AddLog(isValid
                ? $"XML válido gravado ({fileName})"
                : $"XML inválido ({validationError})"));
        }
        catch (Exception ex)
        {
            Dispatcher.UIThread.Post(() => AddLog($"erro XML: {ex.Message}"));
        }
    }

    private static void AppendTextElement(XmlDocument doc, XmlElement parent, string name, string value)
    {
        var el = doc.CreateElement(name);
        el.InnerText = value;
        parent.AppendChild(el);
    }

    private static string GetJsonString(JsonElement obj, string propertyName)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) || prop.ValueKind == JsonValueKind.Null)
            return string.Empty;

        return prop.ValueKind == JsonValueKind.String
            ? prop.GetString() ?? string.Empty
            : prop.ToString();
    }

    private static bool TryExtractHumidity(string json, out int humidity)
    {
        humidity = -1;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            JsonElement contentEl = default;
            bool hasContent =
                (root.TryGetProperty("data-record", out var dr) && dr.TryGetProperty("content", out contentEl))
                || root.TryGetProperty("content", out contentEl);

            if (!hasContent) return false;

            var raw = contentEl.ValueKind == JsonValueKind.String
                ? contentEl.GetString()
                : contentEl.ToString();

            return int.TryParse(raw?.Trim(), out humidity);
        }
        catch
        {
            return false;
        }
    }

    // Decisão da válvula com base na humidade.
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
