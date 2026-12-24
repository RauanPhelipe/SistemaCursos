# SistemaCursos | Web II

Web API REST em ASP.NET Core 10 para gerenciar cursos e matrículas. A solução mantém as operações da aplicação de console, com acesso ao SQLite pelo Entity Framework Core e quatro projetos organizados segundo a Onion Architecture.

- **[Guia da API em PDF](docs/Guia_API.pdf)** — 12 operações, exemplos de cURL, formatos de entrada e saída e códigos de erro.
- **[Referência de endpoints](#referencia)** — exemplos para copiar no terminal e mensagens de erro.
- **[Swagger UI](http://localhost:5080/swagger)** — interface interativa depois de iniciar a aplicação.

## 1. Executar

Instale o **SDK do .NET 10** e confira com `dotnet --list-sdks`. Na primeira compilação, o NuGet precisa de acesso à internet para baixar os pacotes. O provedor SQLite já vem como dependência do projeto.

Extraia todo o ZIP antes de executar. No Windows, abra **Iniciar.cmd** na pasta da solução. Pelo terminal, em qualquer sistema, entre na pasta que contém `SistemaCursos.slnx` e rode os comandos abaixo em sequência.

```sh
dotnet build SistemaCursos.slnx
dotnet run --project Presentation --no-build
```

O primeiro comando restaura os pacotes, compila os **quatro** projetos e copia o módulo de persistência. Aguarde a mensagem `Now listening on` e abra [http://localhost:5080/swagger](http://localhost:5080/swagger). O endereço raiz também redireciona para o Swagger. Use Ctrl+C para encerrar. A API é local e dispensa autenticação.

No Rider ou Visual Studio com suporte a .NET 10, abra a solução, compile **a solução inteira** e execute o perfil SistemaCursos do projeto Presentation. Repita a compilação da solução depois de alterar a Infrastructure. Iniciar somente a Presentation em uma pasta recém-extraída deixa o módulo ausente.

Se a porta 5080 estiver ocupada, execute `dotnet run --project Presentation --no-build --no-launch-profile -- --urls http://localhost:5090` após o build e troque a porta nos exemplos. Para a especificação OpenAPI, acesse [swagger/v1/swagger.json](http://localhost:5080/swagger/v1/swagger.json).

## 2. Primeira demonstração

1. No Swagger, expanda `POST /api/cursos`, escolha **Try it out**, cole o primeiro JSON abaixo e clique em **Execute**. Anote o `id` do retorno.
2. Em `POST /api/matriculas`, use o segundo JSON. Substitua `cursoId` pelo identificador recebido.
3. Consulte `GET /api/cursos/{id}` e observe `totalMatriculas`. Consulte também `GET /api/matriculas/relatorio`.
4. Tente excluir o curso. O retorno esperado é 409 porque ainda há um vínculo. Exclua a matrícula pelo ID dela e depois exclua o curso. Cada exclusão bem-sucedida retorna 204.

**Curso**

```json
{"nome":"Web II","cargaHoraria":60,"descricao":"APIs REST"}
```

**Matrícula**

```json
{"nomeAluno":"Ana Lima","dataMatricula":"2025-03-10","cursoId":1}
```

## 3. Regras de negócio

| Operação | Condição e comportamento |
| --- | --- |
| Cadastrar curso | Nome e descrição obrigatórios. Carga horária e vagas devem ser inteiros positivos. O padrão é 30 vagas. A API rejeita nomes repetidos, mesmo com diferenças de maiúsculas e minúsculas. |
| Editar curso | Omitir `vagas` ou enviar `null` mantém a capacidade atual. Na criação, ambos usam o padrão. A capacidade pode ser igual ao total de matrículas, nunca inferior. |
| Consultar curso | `vagas` é a capacidade total. `totalMatriculas` conta os vínculos e `vagasDisponiveis` é a diferença entre os dois campos. |
| Cadastrar matrícula | Exige nome, data válida não posterior à data local do servidor e curso existente com vaga. Um aluno pode ter no máximo três cursos e uma matrícula por curso. |
| Editar matrícula | Valida o novo aluno e o curso de destino. A própria matrícula é excluída das contagens. Assim é possível corrigir uma data em turma lotada ou transferir um aluno com três vínculos. |
| Excluir | Um curso com matrículas não pode ser excluído. Cancelar uma matrícula libera a vaga e mantém o curso. |

O modelo original identifica o aluno por `nomeAluno`. O sistema remove espaços nas pontas, preserva a grafia para exibição e compara nomes normalizados em Unicode e em maiúsculas. Por exemplo, “ João ” e “JOÃO” contam como o mesmo aluno. Homônimos compartilham o limite, pois o modelo não tem um identificador individual de aluno.

**Roteiro para conferir as regras.** Crie dois cursos com uma vaga cada. Matricule Ana no primeiro e Rui no segundo. Tente transferir Ana para o segundo curso e confira o retorno 409. Consulte a matrícula de Ana para confirmar que continua no primeiro curso. Cancele a matrícula de Rui, repita a transferência e confira a vaga liberada na origem.

## 4. Arquitetura e dependências

| Projeto | Referências de projeto | Responsabilidade |
| --- | --- | --- |
| Domain | Nenhuma | Curso, Matricula, ICalendario, CursoService, MatriculaService, interfaces dos serviços e RegraDeNegocioException. |
| Application | Domain | CasosDeUsoCurso, CasosDeUsoMatricula, DTOs e interfaces dos repositórios e da unidade de trabalho. |
| Infrastructure | Application e Domain | CursosDbContext, mapeamentos, migration, repositórios EF Core, transações, calendário e inicialização do banco. |
| Presentation | Application | Controllers, configuração do ASP.NET Core, injeção de dependências, Swagger e tratamento de erros HTTP. |

**Composição da aplicação.** Só Presentation é executável. O alvo CopiarModulo em `Directory.Build.targets` coloca a saída compilada de Infrastructure em `modulos` junto à API. A chave `ModuloPersistencia` indica o arquivo a carregar. O carregador usa o contrato IHostingStartup do ASP.NET Core para registrar contexto, unidade de trabalho e repositórios. Com isso, Presentation não precisa de uma referência de projeto a Infrastructure. O método AdicionarAplicacao registra os serviços de domínio e casos de uso. Os controllers recebem os casos de uso pelo construtor.

**Fluxo de matrícula.** O controller recebe um DTO. O caso de uso abre uma transação, constrói ou atualiza a entidade, busca o curso e consulta os vínculos. MatriculaService aplica as regras de duplicidade, quantidade de cursos e lotação. O repositório grava pelo EF Core e devolve os dados por projeção. A transação protege a verificação da última vaga até a gravação. O controlador entrega o DTO da resposta. As projeções para curso e matrícula são reutilizadas nas consultas, listagens e respostas de gravação.

**Erros.** A classe ErrosApi centraliza as respostas HTTP. Dados inválidos retornam 400, registros ausentes retornam 404 e conflitos de negócio retornam 409. O arquivo Program.cs configura a aplicação. As rotas ficam nos controllers.

## 5. Banco de dados

A conexão `ConnectionStrings:Cursos` em `Presentation/appsettings.json` usa `Data Source=cursos-api.db;Foreign Keys=True`. Com os comandos da seção 1, o banco fica em `Presentation/cursos-api.db`. Você pode definir outro caminho pela variável de ambiente `ConnectionStrings__Cursos`. O arquivo de entrega não contém credenciais nem registros de teste.

Na inicialização, `Database.MigrateAsync` aplica a migration `CriacaoInicial` de `Infrastructure/Persistencia/Migrations`. O EF Core registra as versões em `__EFMigrationsHistory`. Não é necessário executar scripts SQL ou instalar a ferramenta dotnet-ef para iniciar o sistema.

- O esquema define uma chave estrangeira de Matriculas para Cursos, com exclusão restrita. Há um índice por CursoId e índices únicos para o nome normalizado do curso e para o par aluno normalizado e curso.
- As restrições do banco exigem carga horária e vagas positivas. O valor padrão de vagas é 30 também no banco.
- A versão anterior usava `cursos.db` sem histórico de migrations. Este projeto cria um banco separado e vazio. Preserve o arquivo anterior. A migration inicial não importa os dados antigos nem deve ser executada sobre aquele esquema.

## 6. Testes automatizados

Depois de compilar a solução em Debug, rode este comando na raiz do projeto.

```sh
dotnet run --file Testes/Verificar.cs
```

O SDK .NET 10 executa o arquivo C# sem criar um quinto projeto na solução. O teste inicia a API em porta livre, utiliza um SQLite temporário e o remove no final. As **79 requisições** verificam o documento OpenAPI, os dois CRUDs, filtro, relatório, persistência após reinício, normalização, erros, lotação, duplicidade, limite de cursos, transferências e duas solicitações simultâneas para a última vaga. O teste espera tanto respostas de sucesso quanto rejeições previstas.

<a id="referencia"></a>

## 7. Referência de endpoints

Os exemplos usam Bash ou Git Bash e um banco de testes vazio. Execute na ordem apresentada. Se já houver registros, use os IDs recebidos em cada POST. Nos métodos POST e PUT, envie um objeto JSON com os campos indicados, sem o ID do próprio registro. Os IDs na rota são inteiros positivos. A data segue o formato AAAA-MM-DD.

Todos os endpoints podem retornar 500 em falhas internas. Veja a tabela de erros no final.

### 01. Cadastrar curso

`POST /api/cursos`

Cria o curso. Sem vagas no JSON, a capacidade é 30. Location indica a URL do curso.

**Entrada** — JSON com nome, descricao, cargaHoraria positiva e vagas opcionais (inteiro positivo).

```bash
curl -i -X POST http://localhost:5080/api/cursos \
  -H 'Accept: application/json' \
  -H 'Content-Type: application/json' \
  --data '{"nome":"Web II","cargaHoraria":60,"descricao":"APIs REST"}'
```

**Resposta 201**

```json
{
  "id": 1,
  "nome": "Web II",
  "cargaHoraria": 60,
  "descricao": "APIs REST",
  "vagas": 30,
  "totalMatriculas": 0,
  "vagasDisponiveis": 30
}
```

**Situações previstas** — 400 para texto vazio, horas ou vagas inválidas. 409 para nome repetido, mesmo variando maiúsculas e minúsculas. 415 para mídia incompatível.

### 02. Listar cursos

`GET /api/cursos`

Lista os cursos por nome e inclui a quantidade de matrículas de cada curso.

**Entrada** — Sem parâmetros ou corpo.

```bash
curl -i -X GET http://localhost:5080/api/cursos \
  -H 'Accept: application/json'
```

**Resposta 200**

```json
[
  {
    "id": 1,
    "nome": "Web II",
    "cargaHoraria": 60,
    "descricao": "APIs REST",
    "vagas": 30,
    "totalMatriculas": 0,
    "vagasDisponiveis": 30
  }
]
```

**Situações previstas** — Um catálogo vazio retorna 200 com []. Em caso de falha interna, a API retorna 500.

### 03. Consultar curso

`GET /api/cursos/{id}`

Retorna os dados do curso e o total atual de matrículas.

**Entrada** — ID do curso na rota. Sem corpo.

```bash
curl -i -X GET http://localhost:5080/api/cursos/1 \
  -H 'Accept: application/json'
```

**Resposta 200**

```json
{
  "id": 1,
  "nome": "Web II",
  "cargaHoraria": 60,
  "descricao": "APIs REST",
  "vagas": 30,
  "totalMatriculas": 0,
  "vagasDisponiveis": 30
}
```

**Situações previstas** — 400 para ID menor que 1. 404 com “Curso não encontrado.” se o registro não existir.

### 04. Atualizar curso

`PUT /api/cursos/{id}`

Atualiza o curso. Se você omitir vagas, a capacidade atual será mantida.

**Entrada** — ID do curso na rota. JSON com nome, descricao, cargaHoraria positiva e vagas opcionais (inteiro positivo).

```bash
curl -i -X PUT http://localhost:5080/api/cursos/1 \
  -H 'Accept: application/json' \
  -H 'Content-Type: application/json' \
  --data '{"nome":"Web II","cargaHoraria":80,"descricao":"ASP.NET Core","vagas":20}'
```

**Resposta 200**

```json
{
  "id": 1,
  "nome": "Web II",
  "cargaHoraria": 80,
  "descricao": "ASP.NET Core",
  "vagas": 20,
  "totalMatriculas": 0,
  "vagasDisponiveis": 20
}
```

**Situações previstas** — 400 para ID ou dados inválidos. 404 se o curso não existir. 409 para nome repetido, menos vagas que matrículas ou conflito de gravação. 415 para mídia incompatível.

### 05. Cadastrar matrícula

`POST /api/matriculas`

Vincula um aluno a um curso existente. Location aponta para a nova matrícula.

**Entrada** — JSON com nomeAluno, dataMatricula (AAAA-MM-DD) e cursoId positivo.

```bash
curl -i -X POST http://localhost:5080/api/matriculas \
  -H 'Accept: application/json' \
  -H 'Content-Type: application/json' \
  --data '{"nomeAluno":"Ana Lima","dataMatricula":"2025-03-10","cursoId":1}'
```

**Resposta 201**

```json
{
  "id": 1,
  "nomeAluno": "Ana Lima",
  "dataMatricula": "2025-03-10",
  "cursoId": 1,
  "nomeCurso": "Web II",
  "cargaHorariaCurso": 80
}
```

**Situações previstas** — 400 para nome, data ou ID inválidos. 404 se o curso não existir. 409 para matrícula repetida, quarto curso, turma lotada ou conflito de gravação. 415 para mídia incompatível.

### 06. Listar matrículas

`GET /api/matriculas`

Lista as matrículas por ID crescente, com o nome e a carga horária do curso.

**Entrada** — Sem parâmetros ou corpo.

```bash
curl -i -X GET http://localhost:5080/api/matriculas \
  -H 'Accept: application/json'
```

**Resposta 200**

```json
[
  {
    "id": 1,
    "nomeAluno": "Ana Lima",
    "dataMatricula": "2025-03-10",
    "cursoId": 1,
    "nomeCurso": "Web II",
    "cargaHorariaCurso": 80
  }
]
```

**Situações previstas** — Sem matrículas, retorna 200 com []. Uma falha interna retorna 500.

### 07. Consultar matrícula

`GET /api/matriculas/{id}`

Mostra uma matrícula com os dados do curso associado.

**Entrada** — ID da matrícula na rota. Sem corpo.

```bash
curl -i -X GET http://localhost:5080/api/matriculas/1 \
  -H 'Accept: application/json'
```

**Resposta 200**

```json
{
  "id": 1,
  "nomeAluno": "Ana Lima",
  "dataMatricula": "2025-03-10",
  "cursoId": 1,
  "nomeCurso": "Web II",
  "cargaHorariaCurso": 80
}
```

**Situações previstas** — 400 para ID menor que 1. 404 com “Matrícula não encontrada.” se o registro não existir.

### 08. Atualizar ou transferir matrícula

`PUT /api/matriculas/{id}`

Altera os dados do aluno e a data. Para transferir, use o ID de outro curso existente.

**Entrada** — ID da matrícula na rota. JSON com nomeAluno, dataMatricula (AAAA-MM-DD) e cursoId positivo.

```bash
curl -i -X PUT http://localhost:5080/api/matriculas/1 \
  -H 'Accept: application/json' \
  -H 'Content-Type: application/json' \
  --data '{"nomeAluno":"Ana Silva","dataMatricula":"2025-03-12","cursoId":1}'
```

**Resposta 200**

```json
{
  "id": 1,
  "nomeAluno": "Ana Silva",
  "dataMatricula": "2025-03-12",
  "cursoId": 1,
  "nomeCurso": "Web II",
  "cargaHorariaCurso": 80
}
```

**Situações previstas** — 400 para ID, nome, data ou cursoId inválidos. 404 se faltar a matrícula ou o curso. 409 para duplicidade, quarto curso, falta de vaga ou conflito de gravação. 415 para mídia incompatível.

### 09. Filtrar matrículas por curso

`GET /api/cursos/{id}/matriculas`

Retorna somente as matrículas do curso, ordenadas pelo nome do aluno e depois pelo ID.

**Entrada** — ID do curso na rota. Sem corpo.

```bash
curl -i -X GET http://localhost:5080/api/cursos/1/matriculas \
  -H 'Accept: application/json'
```

**Resposta 200**

```json
[
  {
    "id": 1,
    "nomeAluno": "Ana Silva",
    "dataMatricula": "2025-03-12",
    "cursoId": 1,
    "nomeCurso": "Web II",
    "cargaHorariaCurso": 80
  }
]
```

**Situações previstas** — 400 para ID menor que 1. 404 se o curso não existir. Um curso existente sem alunos retorna 200 com [].

### 10. Gerar relatório

`GET /api/matriculas/relatorio`

Mostra uma linha por matrícula, em ordem de curso, aluno e ID da matrícula.

**Entrada** — Sem parâmetros ou corpo.

```bash
curl -i -X GET http://localhost:5080/api/matriculas/relatorio \
  -H 'Accept: application/json'
```

**Resposta 200**

```json
[
  {
    "matriculaId": 1,
    "nomeCurso": "Web II",
    "nomeAluno": "Ana Silva",
    "dataMatricula": "2025-03-12"
  }
]
```

**Situações previstas** — Sem matrículas, retorna 200 com []. Uma falha interna retorna 500.

### 11. Excluir matrícula

`DELETE /api/matriculas/{id}`

Cancela a matrícula. O curso continua cadastrado e a contagem diminui.

**Entrada** — ID da matrícula na rota. Sem corpo.

```bash
curl -i -X DELETE http://localhost:5080/api/matriculas/1 \
  -H 'Accept: application/json'
```

**Resposta 204**

Sem corpo.

**Situações previstas** — 400 para ID menor que 1. 404 se a matrícula não existir ou já tiver sido excluída. 409 para conflito de gravação.

### 12. Excluir curso

`DELETE /api/cursos/{id}`

Remove um curso sem vínculos. Transfira ou exclua as matrículas antes de fazer o pedido.

**Entrada** — ID do curso na rota. Sem corpo.

```bash
curl -i -X DELETE http://localhost:5080/api/cursos/1 \
  -H 'Accept: application/json'
```

**Resposta 204**

Sem corpo.

**Situações previstas** — 400 para ID menor que 1. 404 se o curso não existir. 409 se houver matrículas ou conflito de gravação. A exclusão não apaga alunos em cascata.

### Erros HTTP

As respostas de erro seguem ProblemDetails (application/problem+json). O campo detail descreve a causa. Exemplo ao repetir o cadastro de um curso.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflito",
  "status": 409,
  "detail": "Já existe um curso com este nome.",
  "instance": "/api/cursos"
}
```

| HTTP | Situação | Mensagens e orientações |
| --- | --- | --- |
| 400 | Entrada inválida | “A carga horária deve ser maior que zero.” ou “A data da matrícula não pode ser futura.” Para erros de leitura, campos indica as chaves afetadas. |
| 404 | Recurso ou rota ausente | “Curso não encontrado.” ou “Matrícula não encontrada.” Um ID não inteiro também impede o reconhecimento da rota. |
| 405 | Método incorreto | “Método HTTP não permitido para esta rota.” Confira o verbo da operação. |
| 409 | Conflito | “O aluno já está matriculado neste curso.”, “O aluno já atingiu o limite de 3 cursos.” ou “Não há vagas disponíveis neste curso.” Consulte a capacidade e os vínculos. |
| 415 | Tipo de conteúdo | “Envie o corpo com Content-Type: application/json.” |
| 500 | Erro interno | “Não foi possível concluir a operação.” Verifique o log do servidor e o acesso ao banco. |
