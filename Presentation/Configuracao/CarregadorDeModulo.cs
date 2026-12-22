using System.Runtime.InteropServices;
using System.Runtime.Loader;

namespace SistemaCursos.Presentation.Configuracao;

internal static class CarregadorDeModulo
{
    // IHostingStartup é o contrato de inicialização do ASP.NET Core.
    // O contexto padrão compartilha os tipos de Application com o módulo.
    public static void CarregarModulo(this WebApplicationBuilder builder)
    {
        var arquivo = builder.Configuration["ModuloPersistencia"]
            ?? throw new InvalidOperationException("Informe o módulo de persistência.");
        var caminho = Path.Combine(AppContext.BaseDirectory, "modulos", arquivo);
        if (!File.Exists(caminho))
            throw new FileNotFoundException("Compile a solução completa com dotnet build antes de iniciar a API.", caminho);

        var resolver = new AssemblyDependencyResolver(caminho);
        var contexto = AssemblyLoadContext.Default;
        contexto.Resolving += (ctx, nome) => resolver.ResolveAssemblyToPath(nome) is { } dll
            ? ctx.LoadFromAssemblyPath(dll) : null;
        contexto.ResolvingUnmanagedDll += (_, nome) => resolver.ResolveUnmanagedDllToPath(nome) is { } dll
            ? NativeLibrary.Load(dll) : IntPtr.Zero;

        var assembly = contexto.LoadFromAssemblyPath(caminho);
        var tipo = assembly.ExportedTypes.Single(t => typeof(IHostingStartup).IsAssignableFrom(t) && !t.IsAbstract);
        var modulo = (IHostingStartup)Activator.CreateInstance(tipo)!;
        modulo.Configure(builder.WebHost);
    }
}
