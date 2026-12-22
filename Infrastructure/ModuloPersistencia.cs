using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SistemaCursos.Application.Repositorios;
using SistemaCursos.Domain;
using SistemaCursos.Infrastructure.Persistencia;
using SistemaCursos.Infrastructure.Repositorios;

namespace SistemaCursos.Infrastructure;

// Ponto de entrada do módulo. Apenas esta camada conhece as classes de persistência.
public sealed class ModuloPersistencia : IHostingStartup
{
    public void Configure(IWebHostBuilder builder)
    {
        builder.ConfigureServices((context, services) =>
        {
            var conexao = context.Configuration.GetConnectionString("Cursos")
                ?? throw new InvalidOperationException("Configure ConnectionStrings:Cursos.");

            services.AddDbContext<CursosDbContext>(options => options.UseSqlite(conexao));
            services.AddScoped<IUnidadeDeTrabalho, UnidadeDeTrabalho>();
            services.AddScoped<ICursoRepository, CursoRepository>();
            services.AddScoped<IMatriculaRepository, MatriculaRepository>();
            services.AddSingleton<ICalendario, CalendarioSistema>();
            services.AddHostedService<InicializadorBanco>();
        });
    }
}

internal sealed class CalendarioSistema : ICalendario
{
    public DateOnly Hoje => DateOnly.FromDateTime(DateTime.Today);
}

internal sealed class InicializadorBanco(IServiceScopeFactory escopos) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        await using var escopo = escopos.CreateAsyncScope();
        var db = escopo.ServiceProvider.GetRequiredService<CursosDbContext>();
        await db.Database.MigrateAsync(ct);
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
