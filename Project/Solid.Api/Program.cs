using Solid.Api.utils;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSingleton<SolidDatabase>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();


var app = builder.Build();

// Cria a BD (tabelas, índices e dados de exemplo) logo no arranque, e não só no primeiro pedido
app.Services.GetRequiredService<SolidDatabase>();

// Swagger ativo para o stor abrir a documentação da API
app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();