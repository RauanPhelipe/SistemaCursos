namespace SistemaCursos.Domain.Servicos;

public interface IMatriculaService
{
    void ValidarVinculo(Curso destino, IReadOnlyCollection<int> outrosCursosDoAluno, int outrasMatriculasNoDestino);
}

public sealed class MatriculaService : IMatriculaService
{
    public const int LimiteDeCursos = 3;

    public void ValidarVinculo(Curso destino, IReadOnlyCollection<int> outrosCursosDoAluno, int outrasMatriculasNoDestino)
    {
        if (outrosCursosDoAluno.Contains(destino.Id))
            throw new RegraDeNegocioException("O aluno já está matriculado neste curso.");
        if (outrosCursosDoAluno.Count >= LimiteDeCursos)
            throw new RegraDeNegocioException($"O aluno já atingiu o limite de {LimiteDeCursos} cursos.");
        if (outrasMatriculasNoDestino >= destino.Vagas)
            throw new RegraDeNegocioException("Não há vagas disponíveis neste curso.");
    }
}
