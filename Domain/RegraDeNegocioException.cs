namespace SistemaCursos.Domain;

public sealed class RegraDeNegocioException(string mensagem) : Exception(mensagem);
