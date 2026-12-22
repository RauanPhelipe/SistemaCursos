namespace SistemaCursos.Domain.Servicos;

public interface ICursoService
{
    void ValidarGravacao(Curso curso, bool nomeEmUso, int totalMatriculas);
    void ValidarExclusao(int totalMatriculas);
}

public sealed class CursoService : ICursoService
{
    public void ValidarGravacao(Curso curso, bool nomeEmUso, int totalMatriculas)
    {
        if (nomeEmUso)
            throw new RegraDeNegocioException("Já existe um curso com este nome.");
        if (curso.Vagas < totalMatriculas)
            throw new RegraDeNegocioException(
                $"O curso já possui {totalMatriculas} matrícula(s). As vagas não podem ficar abaixo desse total.");
    }

    public void ValidarExclusao(int totalMatriculas)
    {
        if (totalMatriculas > 0)
            throw new RegraDeNegocioException(
                $"O curso possui {totalMatriculas} matrícula(s). Transfira ou exclua as matrículas primeiro.");
    }
}
