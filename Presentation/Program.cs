using System.Text.Json.Serialization;
using Microsoft.OpenApi;
using SistemaCursos.Application;
using SistemaCursos.Presentation.Configuracao;

var builder = WebApplication.CreateBuilder(args);
builder.CarregarModulo();
builder.Services.AdicionarAplicacao();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
        options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    })
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = ErrosApi.EntradaInvalida);

builder.Services.AddSwaggerGen(options =>
{
    options.SupportNonNullableReferenceTypes();
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Sistema de Cursos e Matrículas",
        Version = "v1",
        Description = "Cadastre um curso antes de matricular alunos. Use as datas no formato AAAA-MM-DD."
    });
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "Presentation.xml"));
});

var app = builder.Build();
app.Use(ErrosApi.TratarAsync);
app.UseStatusCodePages(ErrosApi.ResponderStatusAsync);
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();
