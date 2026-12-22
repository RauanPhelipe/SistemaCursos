using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SistemaCursos.Application;

namespace SistemaCursos.Presentation.Configuracao;

internal static class ErrosApi
{
    public static IActionResult EntradaInvalida(ActionContext context)
    {
        var problema = new ProblemDetails
        {
            Status = 400,
            Title = "Entrada inválida",
            Detail = "Verifique os IDs positivos, os campos obrigatórios, os tipos e o formato da data (AAAA-MM-DD).",
            Instance = context.HttpContext.Request.Path
        };
        problema.Extensions["campos"] = context.ModelState
            .Where(item => item.Value?.Errors.Count > 0)
            .Select(item => string.IsNullOrEmpty(item.Key) ? "corpo" : item.Key)
            .ToArray();

        return new BadRequestObjectResult(problema) { ContentTypes = { "application/problem+json" } };
    }

    public static Task ResponderStatusAsync(StatusCodeContext status)
    {
        var contexto = status.HttpContext;
        int codigo = contexto.Response.StatusCode;
        var detalhe = codigo switch
        {
            404 => "Rota não encontrada. Confira o caminho e o formato do ID.",
            405 => "Método HTTP não permitido para esta rota.",
            415 => "Envie o corpo com Content-Type: application/json.",
            _ => "Verifique os dados da requisição."
        };
        return Results.Problem(statusCode: codigo, detail: detalhe,
            instance: contexto.Request.Path).ExecuteAsync(contexto);
    }

    public static async Task TratarAsync(HttpContext contexto, RequestDelegate proximo)
    {
        try
        {
            await proximo(contexto);
        }
        catch (OperationCanceledException) when (contexto.RequestAborted.IsCancellationRequested)
        {
            // O cliente encerrou a conexão.
        }
        catch (Exception ex) when (!contexto.Response.HasStarted)
        {
            var (status, titulo, detalhe) = ex switch
            {
                ValidationException => (400, "Entrada inválida", ex.Message),
                NaoEncontradoException => (404, "Recurso não encontrado", ex.Message),
                _ when ErrosAplicacao.EhConflito(ex) => (409, "Conflito", ex.Message),
                _ => (500, "Erro interno", "Não foi possível concluir a operação.")
            };
            if (status == 500)
                contexto.RequestServices.GetRequiredService<ILogger<Program>>()
                    .LogError(ex, "Falha ao processar {Caminho}", contexto.Request.Path);

            await Results.Problem(statusCode: status, title: titulo, detail: detalhe,
                instance: contexto.Request.Path).ExecuteAsync(contexto);
        }
    }
}
