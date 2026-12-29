using System.Reflection;
using Microsoft.OpenApi;
using Solid.Api.Controllers;
using Solid.Api.utils;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSingleton<SolidDatabase>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SOLID API",
        Version = "v1",
        Description = "Middleware SOLID: gestão de applications, channels, data-records e subscriptions, " +
                      "com discovery pelo header 'solid-discovery' e notificações por HTTP ou MQTT."        
    });

    string xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
});


var app = builder.Build();

// Cria a BD (tabelas, índices e dados de exemplo) logo no arranque, e não só no primeiro pedido
var db = app.Services.GetRequiredService<SolidDatabase>();

// Swagger ativo para o stor abrir a documentação da API
app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

// R10 e R11: enquanto a API está ligada, apaga a cada segundo o que já passou a dt-expiration
_ = Task.Run(async () =>
{
    while (true)
    {
        try
        {
            // As subscriptions primeiro, para uma já expirada não receber mais notificações
            db.DeleteExpiredSubscriptions();

            foreach (var record in db.GetExpiredDataRecords())
                SolidController.DeleteAndNotify(db, record.App, record.Channel, record.Name);
        }
        catch (Exception ex)
        {
            app.Logger.LogError(ex, "Erro na remoção automática; volta a tentar no próximo segundo.");
        }

        await Task.Delay(1000);
    }
});

app.Run();