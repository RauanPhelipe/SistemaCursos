using SistemaCursos.Application.DTOs;
using SistemaCursos.Application.Repositorios;
using SistemaCursos.Domain;
using SistemaCursos.Domain.Servicos;

namespace SistemaCursos.Application.CasosDeUso;

public sealed class CasosDeUsoMatricula(IMatriculaRepository matriculas, ICursoRepository cursos,
    ICalendario calendario, IMatriculaService regras, IUnidadeDeTrabalho unidade)
{
    public Task<List<MatriculaDto>> ListarAsync(CancellationToken ct) => matriculas.ListarAsync(ct);

    public Task<List<LinhaRelatorio>> RelatorioAsync(CancellationToken ct) => matriculas.RelatorioAsync(ct);

    public async Task<List<MatriculaDto>> ListarPorCursoAsync(int cursoId, CancellationToken ct)
    {
        await ObterCursoAsync(cursoId, ct);
        return await matriculas.ListarPorCursoAsync(cursoId, ct);
    }

    public async Task<MatriculaDto> ConsultarAsync(int id, CancellationToken ct)
        => await matriculas.ConsultarAsync(id, ct) ?? throw new NaoEncontradoException("Matrícula não encontrada.");

    public Task<MatriculaDto> CadastrarAsync(DadosMatricula dados, CancellationToken ct)
        => unidade.ExecutarAsync(async () =>
        {
            var matricula = new Matricula(dados.NomeAluno, dados.DataMatricula, dados.CursoId, calendario);
            await ValidarVinculoAsync(matricula, ct);
            await matriculas.InserirAsync(matricula, ct);
            return await ConsultarAsync(matricula.Id, ct);
        }, ct);

    public Task<MatriculaDto> AtualizarAsync(int id, DadosMatricula dados, CancellationToken ct)
        => unidade.ExecutarAsync(async () =>
        {
            var matricula = await ObterMatriculaAsync(id, ct);
            matricula.Atualizar(dados.NomeAluno, dados.DataMatricula, dados.CursoId, calendario);
            await ValidarVinculoAsync(matricula, ct);
            await matriculas.AtualizarAsync(matricula, ct);
            return await ConsultarAsync(id, ct);
        }, ct);

    public async Task ExcluirAsync(int id, CancellationToken ct)
        => await matriculas.ExcluirAsync(await ObterMatriculaAsync(id, ct), ct);

    private async Task ValidarVinculoAsync(Matricula matricula, CancellationToken ct)
    {
        // Uma edição substitui a matrícula atual. Ela não entra nas duas contagens.
        var curso = await ObterCursoAsync(matricula.CursoId, ct);
        var outrosCursos = await matriculas.CursosDoAlunoAsync(matricula.AlunoNormalizado, matricula.Id, ct);
        int ocupadas = await matriculas.ContarPorCursoAsync(curso.Id, ct, matricula.Id);
        regras.ValidarVinculo(curso, outrosCursos, ocupadas);
    }

    private async Task<Matricula> ObterMatriculaAsync(int id, CancellationToken ct)
        => await matriculas.BuscarAsync(id, ct) ?? throw new NaoEncontradoException("Matrícula não encontrada.");

    private async Task<Curso> ObterCursoAsync(int id, CancellationToken ct)
        => await cursos.BuscarAsync(id, ct) ?? throw new NaoEncontradoException("Curso não encontrado.");
}
