using Microsoft.Extensions.DependencyInjection;
using SistemaCursos.Application.CasosDeUso;
using SistemaCursos.Domain.Servicos;

namespace SistemaCursos.Application;

public static class RegistroDeServicos
{
    public static IServiceCollection AdicionarAplicacao(this IServiceCollection services)
    {
        services.AddScoped<ICursoService, CursoService>();
        services.AddScoped<IMatriculaService, MatriculaService>();
        services.AddScoped<CasosDeUsoCurso>();
        services.AddScoped<CasosDeUsoMatricula>();
        return services;
    }
}
