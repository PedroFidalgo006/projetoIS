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
using MQTTnet;
using MQTTnet.Protocol;
using System.Xml;
using System.Xml.Schema;

namespace Solid.WaterValve.Views;

public partial class MainWindow : Window
{
    // R16: limiar único. Abaixo do limiar liga a válvula; igual ou acima desliga.
    private int Threshold => (int)(ThresholdInput.Value ?? 40);

    private const string SolidBaseUrl = "http://localhost:8765/api/solid";
    private const string SensorApp = "app1";
    private const string SensorChannel = "channel1";
    private const string SubscriptionName = "water-valve-sub";

    // R15: broker MQTT e endpoint da subscription (formato mqtt://host:porta)
    private const string BrokerHost = "localhost";
    private const int BrokerPort = 1883;
    private const string SubscriptionEndpoint = "mqtt://localhost:1883";

    // O middleware publica no tópico com o caminho do channel
    private const string NotificationTopic = "api/solid/" + SensorApp + "/" + SensorChannel;

    private bool _isOpen;
    private DateTime _since = DateTime.Now;
    private readonly List<string> _log = new();
    private readonly CancellationTokenSource _cts = new();
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(5) };

    public MainWindow()
    {
        InitializeComponent();

        // O slider fica só para testar a válvula sem o sensor aberto.
        

        Closed += (_, _) =>
        {
            _cts.Cancel();
            _http.Dispose();
        };

        LastHumidityText.Text = "— %";
        SetState(false, "à espera de notificações do SOLID");
        _ = StartAsync();
    }

    private async Task StartAsync()
    {
        await EnsureRegisteredAsync();
        _ = KeepRegisteredAsync();
        await ListenMqttAsync();
    }

    // E16: se o channel for apagado, a subscription vai com ele; de 10 em 10 s volta a confirmar o registo
    private async Task KeepRegisteredAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            try { await Task.Delay(TimeSpan.FromSeconds(10), _cts.Token); }
            catch (OperationCanceledException) { return; }

            await EnsureRegisteredAsync();
        }
    }

    // E15: ao arrancar, garante que a application, o channel e a subscription MQTT existem.
    // Só cria o que ainda não existe. Se o middleware estiver offline, tenta de novo de 5 em 5 s.
    private async Task EnsureRegisteredAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            try
            {
                await EnsureApplicationAsync();
                await EnsureChannelAsync();
                await EnsureSubscriptionAsync();
                return;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                AddLog($"erro ao registar no SOLID: {ex.Message}");
            }

            try { await Task.Delay(TimeSpan.FromSeconds(5), _cts.Token); }
            catch (OperationCanceledException) { return; }
        }
    }

    private async Task EnsureApplicationAsync()
    {
        var resp = await _http.GetAsync($"{SolidBaseUrl}/{SensorApp}", _cts.Token);
        if (resp.StatusCode != HttpStatusCode.NotFound)
        {
            resp.EnsureSuccessStatusCode();
            return;
        }

        var body = new Dictionary<string, object>
        {
            ["res-type"] = "application",
            ["resource-name"] = SensorApp,
            ["resource-desc"] = "Moisture Sensor Application"
        };
        (await PostJsonAsync(SolidBaseUrl, body)).EnsureSuccessStatusCode();
        AddLog($"application '{SensorApp}' criada");
    }

    private async Task EnsureChannelAsync()
    {
        var resp = await _http.GetAsync($"{SolidBaseUrl}/{SensorApp}/{SensorChannel}", _cts.Token);
        if (resp.StatusCode != HttpStatusCode.NotFound)
        {
            resp.EnsureSuccessStatusCode();
            return;
        }

        var body = new Dictionary<string, object>
        {
            ["res-type"] = "channel",
            ["resource-name"] = SensorChannel,
            ["resource-desc"] = "Soil moisture readings"
        };
        (await PostJsonAsync($"{SolidBaseUrl}/{SensorApp}", body)).EnsureSuccessStatusCode();
        AddLog($"channel '{SensorChannel}' criado");
    }

    // Subscription MQTT com evt = 1 (criação de data-record).
    // Se já existir com outro endpoint/evento (por exemplo de uma versão HTTP antiga), é substituída.
    private async Task EnsureSubscriptionAsync()
    {
        string subUrl = $"{SolidBaseUrl}/{SensorApp}/{SensorChannel}/subs/{SubscriptionName}";

        var resp = await _http.GetAsync(subUrl, _cts.Token);
        if (resp.IsSuccessStatusCode)
        {
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(_cts.Token));
            var root = doc.RootElement;
            bool sameEndpoint = root.TryGetProperty("endpoint", out var ep)
                                && ep.GetString() == SubscriptionEndpoint;
            bool sameEvt = root.TryGetProperty("evt", out var evt)
                           && evt.ValueKind == JsonValueKind.Number && evt.GetInt32() == 1;

            if (sameEndpoint && sameEvt)
            {
                return;
            }

            (await _http.DeleteAsync(subUrl, _cts.Token)).EnsureSuccessStatusCode();
        }
        else if (resp.StatusCode != HttpStatusCode.NotFound)
        {
            resp.EnsureSuccessStatusCode();
        }

        var body = new Dictionary<string, object>
        {
            ["res-type"] = "subscription",
            ["resource-name"] = SubscriptionName,
            ["evt"] = 1,
            ["endpoint"] = SubscriptionEndpoint
        };
        var created = await PostJsonAsync($"{SolidBaseUrl}/{SensorApp}/{SensorChannel}", body);
        created.EnsureSuccessStatusCode();
        AddLog($"subscrição MQTT registada ({(int)created.StatusCode})");
    }

    private async Task<HttpResponseMessage> PostJsonAsync(string url, object payload)
    {
        using var content = new StringContent(
            JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        return await _http.PostAsync(url, content, _cts.Token);
    }

    // R16: recebe as notificações por MQTT (subscrição no broker, sem polling).
    // Se o broker estiver offline ou a ligação cair, volta a ligar de 5 em 5 s.
    private async Task ListenMqttAsync()
    {
        var factory = new MqttClientFactory();

        while (!_cts.IsCancellationRequested)
        {
            var disconnected = new TaskCompletionSource();
            using var client = factory.CreateMqttClient();

            client.ApplicationMessageReceivedAsync += e =>
            {
                HandleNotification(e.ApplicationMessage.ConvertPayloadToString());
                return Task.CompletedTask;
            };
            client.DisconnectedAsync += _ =>
            {
                disconnected.TrySetResult();
                return Task.CompletedTask;
            };

            try
            {
                var options = new MqttClientOptionsBuilder()
                    .WithTcpServer(BrokerHost, BrokerPort)
                    .Build();

                await client.ConnectAsync(options, _cts.Token);
                await client.SubscribeAsync(NotificationTopic, MqttQualityOfServiceLevel.AtLeastOnce, _cts.Token);
                AddLog($"ligado ao broker MQTT, tópico {NotificationTopic}");

                await disconnected.Task.WaitAsync(_cts.Token);
                AddLog("ligação ao broker MQTT perdida");
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                AddLog($"erro MQTT: {ex.Message}");
            }

            try { await Task.Delay(TimeSpan.FromSeconds(5), _cts.Token); }
            catch (OperationCanceledException) { return; }
        }
    }

    // Corre fora da thread da interface: tudo o que toca na UI passa pelo Dispatcher.
    private void HandleNotification(string body)
    {
        try
        {
            if (!SaveAndValidateNotificationXml(body))
                return;

            using (var doc = JsonDocument.Parse(body))
                if (doc.RootElement.GetProperty("event").GetString() != "creation")
                   return;

            if (TryExtractHumidity(body, out var humidity))
                Dispatcher.UIThread.Post(() => OnReading(humidity));
            else
                Dispatcher.UIThread.Post(() => AddLog("notificação inválida"));
        }
        catch (Exception ex)
        {
            Dispatcher.UIThread.Post(() => AddLog($"erro notificação: {ex.Message}"));
        }
    }

    private bool SaveAndValidateNotificationXml(string json)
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
                return false;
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
                : $"XML inválido — ignorado ({validationError})"));

            return isValid;
        }
        catch (Exception ex)
        {
            Dispatcher.UIThread.Post(() => AddLog($"erro XML: {ex.Message}"));
            return false;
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

            return int.TryParse(raw?.Trim(), out humidity) && humidity is >= 0 and <= 100;
        }
        catch
        {
            return false;
        }
    }

    // R16: decisão da válvula. Abaixo do limiar liga; igual ou acima desliga.
    private void OnReading(int humidity)
    {
        LastHumidityText.Text = $"{humidity} %";

        bool shouldOpen = humidity < Threshold;
        if (shouldOpen != _isOpen)
            SetState(shouldOpen, shouldOpen
                ? $"humidade {humidity} % (< {Threshold} %) -> ABRIR"
                : $"humidade {humidity} % (>= {Threshold} %) -> FECHAR");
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
