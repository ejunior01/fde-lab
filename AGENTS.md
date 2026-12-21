# AGENTS.md

Repositório de estudo para Forward Deployed Engineer: exemplos de código numerados (`01-` a `13-`), specs em `specs/` e um site de estudo em `docs/` (Jekyll, GitHub Pages).

## Comandos

- Build de um exemplo .NET: `cd <pasta> && dotnet build`
- Testes que rodam sem chave de API:
  - `cd 03-agente-dotnet && dotnet run -- eval-busca` (deve dar 20/20)
  - `cd 03-agente-dotnet && dotnet run -- testar-orcamento` (deve terminar com "Orçamento: tudo certo.")
  - `cd 03-agente-dotnet && dotnet run -- testar-voltas` (deve terminar com "Voltas: tudo certo.")
  - `cd 05-workflow-maf && dotnet run -- grafo`
  - `cd 07-mcp-servidor && dotnet run -- testar` (deve terminar com "Tudo certo.")
  - `cd 08-agente-ts && npm install && npm run tipos && npm run testar` (deve terminar com "Mastra: tudo certo.")
  - `cd 09-observabilidade && dotnet run` (deve terminar com "Tudo certo.")
  - `cd 10-segundo-cerebro && dotnet run -- testar` (deve terminar com "Tudo certo.")
  - `cd 11-rag-dotnet && dotnet run -- testar` (precisa de PostgreSQL com pgvector em `RAG_CONEXAO`; deve terminar com "Tudo certo.")
  - `cd 12-agente-voz && dotnet run -- testar` (deve terminar com "Tudo certo."); `testar-audio` usa Whisper e Piper de verdade
  - `cd 13-seguranca && dotnet run -- testar` (deve terminar com "Tudo certo."). Mudou `Ferramentas.cs` do 03? Rode este também
- Site: `cd docs && jekyll build --baseurl /fde-lab -d /tmp/site/fde-lab`

## Estrutura

- `01` e `02`: mini-GPT do zero (C# e Python, sem dependências).
- `03`: agente em HTTP puro. `BuscaBm25.cs`, `Avaliacao.cs`, `dados/` e `evals/` são **compartilhados** pelos exemplos 04 a 07 via `<Compile Include>` e `<None Include>` nos `.csproj`. Mudou algo ali, recompile 03 a 07.
- `04` a `06`: Microsoft Agent Framework (.NET 10, pacotes `Microsoft.Agents.AI*` 1.29.0).
- `08`: o agente em TypeScript (`ai` 7, `@mastra/core` 1.91, Zod 4), testado com `MockLanguageModelV4`.
- `09`: observabilidade com OpenTelemetry 1.22 e MAF, com um `IChatClient` falso.
- `10`: segundo cérebro (notas em Markdown, BM25 do 03, servidor MCP com curadoria).
- `11`: RAG em .NET (embeddings locais multilingual-e5-small em ONNX, PostgreSQL full-text + pgvector, RRF).
- `12`: agente de voz (Whisper.net, Piper por processo, normalização de números, frases em streaming, DTMF).
- `13`: testes de segurança do agente 03 com um modelo comprometido simulado (compila os arquivos do 03).
- `.github/workflows/testes.yml`: CI com os testes offline acima.
- `07`: servidor MCP (`ModelContextProtocol` 2.5.0, protocolo 2026-07-28).
- `specs/`: especificações (requisitos, design e tarefas) de funcionalidades feitas com spec-driven development.
- `docs/`: uma pasta por módulo da trilha (`modulo-NN/`), navegação em `docs/_data/nav.yml`.

## Convenções

- Código, comentários, mensagens e documentação em **português do Brasil**. Identificadores de API externa ficam como são.
- C#: `Nullable` e `ImplicitUsings` ligados, primary constructors, records para dados.
- Nunca escrever no stdout de um servidor MCP stdio: logs vão para o stderr.
- Identidade do cliente atendido vem de configuração ou sessão, nunca de argumento que o modelo preenche.
- Nunca commitar chaves. A chave vem de `ANTHROPIC_API_KEY`.

## Verificação antes de concluir

- Todo exemplo alterado compila sem erros e sem avisos novos.
- Os testes offline acima continuam passando.
- Páginas novas em `docs/` geram o site sem links quebrados (veja a skill `nova-aula`).
