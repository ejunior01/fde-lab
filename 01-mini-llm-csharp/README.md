# 01 · Mini-GPT em C#

Transformer com autograd, attention, Adam e geração de texto, só com arrays.

```bash
dotnet run -c Release
```

Treina 15.648 parâmetros em poucos segundos, com frases como "o gato come peixe.". 20% das frases ficam fora do treino, e o programa marca como INÉDITA quando o modelo gera uma delas.

Ordem de leitura: `CrossEntropy`, `Bloco.Forward`, `Gerar` e, por último, `Tensor.Backward`.

Para experimentar: mude a temperatura, use `Camadas = 1` ou remova a conexão residual (`x +`).
