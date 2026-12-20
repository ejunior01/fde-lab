# 09 · Observabilidade de agentes com OpenTelemetry

O agente da Loja Aurora, em MAF, emitindo traces nas convenções `gen_ai` do OpenTelemetry. Roda com um modelo falso (`ModeloFalso.cs`), então funciona sem chave e sem rede.

## Rodar

```bash
dotnet run            # mostra a árvore de spans e 6 checagens; deve terminar com "Tudo certo."
```

Para ver os traces num painel, suba o Aspire Dashboard e exporte por OTLP:

```bash
docker run --rm -p 18888:18888 -p 4317:18889 mcr.microsoft.com/dotnet/aspire-dashboard
OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317 dotnet run -- otlp
# abra http://localhost:18888 (o token de acesso aparece no log do container)
```

## O que aparece

```
atendimento
  invoke_agent atendente          tokens somados do agente inteiro
    chat modelo-falso             1ª chamada: pede a ferramenta (finish_reasons=tool_calls)
    execute_tool consultar_pedido
    chat modelo-falso             2ª chamada: responde (finish_reasons=stop)
```

## Dados sensíveis

Prompts, argumentos de ferramentas e respostas **não** vão para os spans por padrão. `LOJA_TELEMETRIA_SENSIVEL=1` liga a captura (só em desenvolvimento), e a última checagem passa a falhar de propósito.
