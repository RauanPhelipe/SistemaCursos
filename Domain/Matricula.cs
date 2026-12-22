using System.ComponentModel.DataAnnotations;

namespace SistemaCursos.Domain;

public sealed class Matricula
{
    public int Id { get; private set; }
    public string NomeAluno { get; private set; } = "";
    public string AlunoNormalizado { get; private set; } = "";
    public DateOnly DataMatricula { get; private set; }
    public int CursoId { get; private set; }
    public Curso Curso { get; private set; } = null!;

    private Matricula() { }

    public Matricula(string nomeAluno, DateOnly data, int cursoId, ICalendario calendario)
        => Atualizar(nomeAluno, data, cursoId, calendario);

    public void Atualizar(string nomeAluno, DateOnly data, int cursoId, ICalendario calendario)
    {
        if (string.IsNullOrWhiteSpace(nomeAluno))
            throw new ValidationException("Informe o nome do aluno.");
        if (data > calendario.Hoje)
            throw new ValidationException("A data da matrícula não pode ser futura.");
        if (cursoId <= 0)
            throw new ValidationException("O ID do curso deve ser maior que zero.");

        NomeAluno = nomeAluno.Trim();
        AlunoNormalizado = NomeAluno.Normalize().ToUpperInvariant();
        DataMatricula = data;
        CursoId = cursoId;
    }
}
