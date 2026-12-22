using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using SistemaCursos.Application.CasosDeUso;
using SistemaCursos.Application.DTOs;

namespace SistemaCursos.Presentation.Controllers;

[ApiController]
[Route("api/matriculas")]
[ProducesResponseType<ProblemDetails>(500)]
public sealed class MatriculasController(CasosDeUsoMatricula matriculas) : ControllerBase
{
    /// <summary>Lista as matrículas por ID, com os dados do curso.</summary>
    [HttpGet]
    [ProducesResponseType<List<MatriculaDto>>(200)]
    public async Task<ActionResult<List<MatriculaDto>>> Listar(CancellationToken ct)
        => Ok(await matriculas.ListarAsync(ct));

    /// <summary>Consulta uma matrícula e o curso associado.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<MatriculaDto>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<MatriculaDto>> Consultar([Range(1, int.MaxValue)] int id, CancellationToken ct)
        => Ok(await matriculas.ConsultarAsync(id, ct));

    /// <summary>Matricula um aluno se houver vaga. Limite de três cursos distintos por aluno.</summary>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<MatriculaDto>(201)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    [ProducesResponseType<ProblemDetails>(415)]
    public async Task<ActionResult<MatriculaDto>> Cadastrar([FromBody] DadosMatricula dados, CancellationToken ct)
    {
        var matricula = await matriculas.CadastrarAsync(dados, ct);
        return CreatedAtAction(nameof(Consultar), new { id = matricula.Id }, matricula);
    }

    /// <summary>Altera a matrícula. Para transferir o aluno, informe o novo cursoId.</summary>
    [HttpPut("{id:int}")]
    [Consumes("application/json")]
    [ProducesResponseType<MatriculaDto>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    [ProducesResponseType<ProblemDetails>(415)]
    public async Task<ActionResult<MatriculaDto>> Atualizar([Range(1, int.MaxValue)] int id,
        [FromBody] DadosMatricula dados, CancellationToken ct)
        => Ok(await matriculas.AtualizarAsync(id, dados, ct));

    /// <summary>Cancela a matrícula sem excluir o curso.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Excluir([Range(1, int.MaxValue)] int id, CancellationToken ct)
    {
        await matriculas.ExcluirAsync(id, ct);
        return NoContent();
    }

    /// <summary>Gera o relatório de matrículas ordenado por curso e aluno.</summary>
    [HttpGet("relatorio")]
    [ProducesResponseType<List<LinhaRelatorio>>(200)]
    public async Task<ActionResult<List<LinhaRelatorio>>> Relatorio(CancellationToken ct)
        => Ok(await matriculas.RelatorioAsync(ct));
}
