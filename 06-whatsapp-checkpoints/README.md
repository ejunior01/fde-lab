# 06 · Conversa que sobrevive entre mensagens (checkpoints)

A equipe do [exemplo 05](../05-workflow-maf), agora como o backend de um bot de WhatsApp. Cada mensagem é tratada do zero, como um webhook: monta o workflow, retoma a conversa do disco, responde e termina. Nada fica em memória entre uma mensagem e outra, então a conversa sobrevive a reinício, deploy e várias instâncias.

Requer .NET 10 ou mais novo, a chave de API e as pastas 03, 04 e 05 ao lado.

```bash
export ANTHROPIC_API_KEY="sua-chave"

dotnet run -- 5511999990000 "quero trocar a camiseta"   # uma mensagem, um processo
dotnet run -- 5511999990000 "abre um chamado"           # pausa e pergunta "sim ou não"
dotnet run -- 5511999990000 "sim"                       # outro processo retoma e abre o chamado
dotnet run -- 5511999990000                             # modo interativo: cada linha é um webhook novo
dotnet run -- apagar 5511999990000                      # pedido de exclusão (LGPD)
```

As conversas ficam em `.conversas/<telefone>/`, que está no `.gitignore`.

## O fluxo de uma mensagem

```
webhook chega
  -> monta a equipe (Equipe.cs do 05)
  -> lê estado.json: { CheckpointId, AguardandoAprovacao }
  -> retoma desse checkpoint (ou abre conversa nova)
  -> esperava aprovação? a mensagem vira sim ou não
     senão? a mensagem entra na conversa
  -> lê eventos até o workflow parar
  -> deu certo: grava o último checkpoint em estado.json
     deu erro: estado.json fica como estava
```

## O que aprendi montando isto

Cada item abaixo foi um bug real que apareceu nos testes:

1. **Os IDs dos agentes precisam ser fixos.** Por padrão, são GUIDs novos a cada execução, e um checkpoint de ontem não casa com o workflow de hoje. Por isso o `Equipe.cs` define `Id = nome`.
2. **O checkpoint é gravado no fim do superstep**, e o superstep fecha depois do `WorkflowOutputEvent`. Encerrar logo na saída faz o próximo webhook retomar do meio do turno. A solução é ler o stream até o fim com `blockOnPendingRequest: false`.
3. **Retomar do checkpoint mais recente é uma armadilha.** Um turno que falha também grava checkpoints, e retomar dele repete o erro para sempre. A solução é guardar um ponteiro para o último checkpoint bom e só avançá-lo quando o turno dá certo, como um commit.
4. **Logo depois de retomar, o status não mostra a pendência**, e esperar por um evento que não vem trava o stream. Por isso o próprio estado guarda `AguardandoAprovacao`.

## Para produção

- **Armazenamento:** troque o `FileSystemJsonCheckpointStore` por um `ICheckpointStore` em banco, e o `estado.json` por uma tabela de conversas.
- **Concorrência:** o cliente pode mandar duas mensagens seguidas. Processe uma conversa por vez, com fila por telefone ou trava no banco.
- **Idempotência:** a Meta reenvia o webhook quando não recebe 200. Guarde o ID da mensagem e ignore repetições.
- **Ferramentas com efeito:** a contagem de chamados daqui fica em memória e recomeça a cada processo. Em produção, ela grava no seu sistema.
- **Retenção:** apague checkpoints antigos. Eles guardam a conversa inteira, com dados pessoais.
