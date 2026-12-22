using SistemaCursos.Domain;

namespace SistemaCursos.Application;

public sealed class NaoEncontradoException(string mensagem) : Exception(mensagem);
public sealed class ConflitoException(string mensagem) : Exception(mensagem);

// A camada HTTP reconhece os conflitos sem conhecer tipos do domínio.
public static class ErrosAplicacao
{
    public static bool EhConflito(Exception erro) => erro is RegraDeNegocioException or ConflitoException;
}
