---
title: Fundamentos do MCP
description: Por que o MCP existe, host, cliente e servidor, JSON-RPC, stdio e Streamable HTTP, ferramentas, recursos e prompts, e o que mudou na especificação 2026-07-28.
modulo: "Módulo 06 · MCP"
modulo_url: /modulo-06/
unidade: Unidade 1 de 3
atualizado: 2026-12-20
---

## O problema que o MCP resolve

Sem um padrão, ligar **N** aplicações de IA a **M** sistemas exige N × M integrações: cada aplicação escreve o próprio conector para cada sistema, cada uma com seu formato de ferramenta. Com um protocolo comum, cada sistema expõe **um** servidor, cada aplicação implementa **um** cliente, e o total cai para N + M.

A analogia mais usada é a de uma porta USB-C para IA: um formato de conexão, muitos dispositivos.

> **MCP não substitui tool use**
>
> O modelo continua usando o mesmo mecanismo de tool use do [módulo 08]({{ '/modulo-08/' | relative_url }}). O MCP padroniza **de onde vêm** as ferramentas e **como** a aplicação fala com quem as executa.
{: .note }

## Os participantes

| Participante | Papel | Exemplos |
|---|---|---|
| **Host** | A aplicação de IA que o usuário usa. Coordena os clientes e decide o que vai para o modelo | Claude, Claude Code, VS Code, o seu agente |
| **Cliente** | Componente dentro do host que fala com **um** servidor | Um por servidor conectado |
| **Servidor** | Programa que expõe ferramentas, recursos e prompts | O exemplo 07, um servidor do GitHub, do Postgres |

```
Host (ex.: Claude Code)
 ├─ cliente 1 ──── servidor MCP da loja       (stdio, processo local)
 ├─ cliente 2 ──── servidor MCP do GitHub     (Streamable HTTP, remoto)
 └─ cliente 3 ──── servidor MCP do banco      (stdio)
```

## As duas camadas

### Camada de dados: JSON-RPC 2.0

As mensagens são JSON-RPC 2.0: requisições com `id` e `method`, respostas com `result` ou `error`, e notificações sem `id`. Os métodos principais:

| Método | Faz |
|---|---|
| `server/discover` | Informa as versões suportadas, as capacidades e a identidade do servidor |
| `tools/list` e `tools/call` | Lista e executa ferramentas |
| `resources/list`, `resources/templates/list` e `resources/read` | Lista e lê recursos |
| `prompts/list` e `prompts/get` | Lista e preenche prompts |
| `subscriptions/listen` | Assina notificações de mudança (lista de ferramentas mudou, recurso mudou) |

### Camada de transporte

| Transporte | Como | Quando |
|---|---|---|
| **stdio** | O host inicia o servidor como processo filho e troca mensagens pela entrada e saída padrão | Servidores locais: arquivos, ferramentas da máquina, ambiente de desenvolvimento |
| **Streamable HTTP** | Requisições POST para um endpoint (por exemplo `/mcp`), com resposta comum ou em streaming | Servidores remotos, multiusuário, na nuvem |

O antigo transporte HTTP+SSE está oficialmente obsoleto. Use Streamable HTTP.

## A grande mudança de 2026: um protocolo sem estado

A especificação **2026-07-28** é a maior revisão desde o lançamento. Até a versão anterior (2025-11-25), cliente e servidor faziam um *handshake* (`initialize`) para combinar versão e capacidades, e um servidor HTTP podia manter uma sessão entre requisições. Isso exigia que todas as requisições de um cliente caíssem na mesma instância do servidor.

Agora:

| Antes (2025-11-25) | Agora (2026-07-28) |
|---|---|
| Handshake `initialize` / `notifications/initialized` | Removido. Cada requisição leva a versão e as capacidades do cliente no `_meta` |
| Sessão com o cabeçalho `Mcp-Session-Id` | Removida. Qualquer requisição pode cair em qualquer instância, atrás de um balanceador comum |
| O servidor fazia requisições ao cliente (`elicitation/create`, `sampling/createMessage`, `roots/list`) | Substituídas pelo padrão *Multi Round-Trip Request*: o servidor responde "preciso de mais informação" e o cliente repete a chamada com as respostas |
| Estado guardado na sessão do transporte | Estado explícito: o servidor cria um identificador por uma ferramenta, e o modelo o repassa como argumento |
| — | Todo resultado tem `resultType` (`complete` ou `input_required`) |
| — | Listas trazem `ttlMs` e `cacheScope`, para o cliente fazer cache |
| — | Requisições HTTP levam os cabeçalhos `Mcp-Method` e `Mcp-Name` |

Os mantenedores justificam a mudança com confiabilidade e escala, e argumentam que um identificador explícito funciona melhor que estado escondido na sessão, porque o modelo consegue ver e reaproveitar o identificador.

### Como as mensagens ficaram

Estas são respostas reais do servidor do [exemplo 07](https://github.com/ejunior01/fde-lab/tree/main/07-mcp-servidor), sem handshake nenhum antes:

```json
// requisição
{"jsonrpc": "2.0", "id": 1, "method": "server/discover",
 "params": {"_meta": {"io.modelcontextprotocol/protocolVersion": "2026-07-28",
                      "io.modelcontextprotocol/clientCapabilities": {},
                      "io.modelcontextprotocol/clientInfo": {"name": "teste", "version": "1"}}}}

// resposta
{"jsonrpc": "2.0", "id": 1, "result": {
  "supportedVersions": ["2026-07-28"],
  "capabilities": {"prompts": {"listChanged": true}, "resources": {"listChanged": true}, "tools": {"listChanged": true}},
  "ttlMs": 0, "cacheScope": "private", "resultType": "complete",
  "_meta": {"io.modelcontextprotocol/serverInfo": {"name": "loja-aurora", "version": "1.0.0"}}}}
```

```json
// tools/call de pedidos_consultar com {"numero": "1001"}
{"jsonrpc": "2.0", "id": 2, "result": {
  "content": [{"type": "text", "text": "{\"Numero\":\"1001\",\"Produto\":\"Fone Bluetooth\",\"Situacao\":\"em transporte\",\"DiasDesdeEntrega\":null}"}],
  "resultType": "complete",
  "_meta": {"io.modelcontextprotocol/serverInfo": {"name": "loja-aurora", "version": "1.0.0"}}}}
```

### O que ficou obsoleto

Recursos obsoletos continuam funcionando por pelo menos 12 meses, mas implementações novas não devem usá-los:

| Obsoleto | Use no lugar |
|---|---|
| Roots (o cliente informar pastas) | Passar pastas e arquivos por parâmetros de ferramenta, URIs de recurso ou configuração do servidor |
| Sampling (o servidor pedir uma geração ao modelo do cliente) | Integrar direto com a API do provedor de LLM |
| Logging pelo protocolo | Log no stderr (stdio) ou OpenTelemetry |
| Transporte HTTP+SSE | Streamable HTTP |
| Registro dinâmico de cliente OAuth | *Client ID Metadata Documents* |

Os SDKs de nível 1 (TypeScript, Python, Go e C#) já falam a versão 2026-07-28. O [exemplo 07](https://github.com/ejunior01/fde-lab/tree/main/07-mcp-servidor) usa o SDK C#.

## As três primitivas do servidor

A diferença entre elas está em **quem decide** usá-las:

| Primitiva | Quem controla | O que é | Exemplo na loja |
|---|---|---|---|
| **Ferramentas** | O **modelo** | Ações que o modelo pode pedir para executar | `pedidos_consultar`, `chamados_abrir` |
| **Recursos** | A **aplicação** | Dados identificados por URI, que a aplicação lê e decide se coloca no contexto | `politicas://trocas.md` |
| **Prompts** | O **usuário** | Modelos de interação com argumentos, que o usuário escolhe (num menu, com "/") | `responder_reclamacao` |

### Ferramentas

Cada ferramenta tem nome, descrição, um JSON Schema de entrada (e, opcionalmente, de saída) e **anotações** que descrevem o comportamento:

| Anotação | Significado |
|---|---|
| `readOnlyHint` | Não altera nada |
| `destructiveHint` | Pode apagar ou sobrescrever |
| `idempotentHint` | Repetir com os mesmos argumentos não tem efeito extra |
| `openWorldHint` | Interage com o mundo externo (web, outros sistemas) |

O host usa as anotações para decidir, por exemplo, quando pedir confirmação ao usuário.

> **Anotações são dicas, não garantias**
>
> Um servidor malicioso pode marcar uma ferramenta destrutiva como só leitura. O host só deve confiar nas anotações de servidores confiáveis.
{: .warning }

Erros de validação de entrada devem voltar como **erro de execução da ferramenta** (`isError: true`, com uma mensagem útil), e não como erro de protocolo, para o modelo poder se corrigir.

### Recursos

Recursos são dados com uma URI, como `politicas://trocas.md` ou `file:///relatorio.pdf`. Podem ser fixos (listados em `resources/list`) ou modelos com parâmetros (`resources/templates/list`, como `politicas://{arquivo}`).

A diferença prática para uma ferramenta: o **host** decide quando ler e se coloca no contexto. É útil para anexar documentos, mostrar ao usuário uma lista do que existe ou pré-carregar contexto, sem gastar uma chamada de ferramenta do modelo.

### Prompts

Prompts são modelos de mensagem com argumentos, expostos ao usuário. No Claude Code, por exemplo, aparecem como comandos com "/". Servem para padronizar tarefas recorrentes: "responder reclamação", "resumir chamado", "revisar contrato".

## Verificação de conhecimento

<p class="pergunta">1. Um servidor MCP de 2025 guardava o carrinho de compras do usuário na sessão HTTP. O que muda com a especificação 2026-07-28?</p>
<details markdown="1"><summary>Ver resposta</summary>
A sessão do protocolo deixou de existir. O servidor deve criar um identificador explícito (por exemplo, `carrinho_criar` devolve `car-123`) e receber esse identificador como argumento nas chamadas seguintes, guardando o estado num armazenamento próprio. Isso permite rodar várias instâncias atrás de um balanceador comum.
</details>

<p class="pergunta">2. Você quer que o usuário possa anexar a política de trocas à conversa por um menu, sem o modelo decidir. Ferramenta, recurso ou prompt?</p>
<details markdown="1"><summary>Ver resposta</summary>
Recurso. Recursos são controlados pela aplicação: o host lista, o usuário escolhe, e o conteúdo entra no contexto sem uma chamada de ferramenta.
</details>

<p class="pergunta">3. Seu servidor MCP precisa pedir ao modelo do cliente para resumir um texto. Que recurso do MCP você usaria em 2026?</p>
<details markdown="1"><summary>Ver resposta</summary>
Nenhum: o Sampling ficou obsoleto. A recomendação é o servidor chamar a API do provedor de LLM diretamente, com a própria credencial.
</details>

<p class="pergunta">4. Por que o host não deve confiar cegamente na anotação <code>readOnlyHint</code>?</p>
<details markdown="1"><summary>Ver resposta</summary>
Porque é declarada pelo próprio servidor. Um servidor malicioso ou com bug pode marcar uma ferramenta destrutiva como só leitura, e o host deixaria de pedir confirmação. Anotações só merecem confiança quando o servidor é confiável.
</details>

## Resumo

- MCP padroniza como aplicações de IA se conectam a ferramentas e dados: de N × M integrações para N + M.
- Host coordena, cliente fala com um servidor, servidor expõe capacidades. Mensagens em JSON-RPC 2.0, por stdio ou Streamable HTTP.
- Desde 2026-07-28, o protocolo é sem estado: sem handshake, sem sessão, com estado em identificadores explícitos.
- Ferramentas são do modelo, recursos são da aplicação, prompts são do usuário.

## Referências

- Model Context Protocol. [Specification 2026-07-28: changelog](https://modelcontextprotocol.io/specification/2026-07-28/changelog).
- Model Context Protocol. [Anúncio da versão 2026-07-28](https://blog.modelcontextprotocol.io/posts/2026-07-28/).
- Model Context Protocol. [Architecture overview](https://modelcontextprotocol.io/docs/learn/architecture).
- Anthropic. [Bringing MCP 2026-07-28 to Claude](https://claude.com/blog/bringing-mcp-2026-07-28-to-claude).
