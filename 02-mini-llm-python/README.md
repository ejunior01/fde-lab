# 02 · Mini-GPT em Python puro

O mesmo modelo do [exemplo em C#](../01-mini-llm-csharp), só com a biblioteca padrão. Sem NumPy nem PyTorch.

```bash
python mini_llm.py
```

O treino leva por volta de 2 minutos, contra poucos segundos em C#: aqui cada multiplicação passa pelo interpretador. É por isso que, na prática, Python delega a conta para bibliotecas em C++ e GPU.
