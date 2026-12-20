// Mini-GPT do zero em C#. Sem NuGet, sem ML.NET, sem TorchSharp.
// Rodar: dotnet run -c Release
//
// Roteiro:  1) dados  2) tokenizer  3) tensor + autograd  4) modelo  5) treino  6) geração

using System.Diagnostics;
using System.Globalization;

Console.OutputEncoding = System.Text.Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var rng = new Random(42);

// ---------------------------------------------------------------- 1) DADOS
// Uma "língua" minúscula. 20% das frases ficam fora do treino: se o modelo
// gerar alguma delas, aprendeu o padrão em vez de só decorar.
string[] sujeitos = ["o gato", "a gata", "o menino", "a menina", "o pato", "a vaca", "o rato", "a ana", "o pedro", "a maria"];
string[] acoes = ["come pão", "come peixe", "come queijo", "bebe água", "bebe leite", "bebe suco",
                  "vê a lua", "vê o sol", "vê o mar", "pula o muro", "pula a pedra", "pula a corda"];

var frases = sujeitos.SelectMany(s => acoes.Select(a => $"{s} {a}.\n")).ToArray();
rng.Shuffle(frases);
int corte = frases.Length * 8 / 10;
var treino = frases[..corte];
var ineditas = frases[corte..].Select(f => f.Trim()).ToHashSet();
var conhecidas = treino.Select(f => f.Trim()).ToHashSet();

// ------------------------------------------------------------ 2) TOKENIZER
// Aqui cada caractere é um token. LLMs reais usam pedaços de palavras (BPE).
char[] vocab = string.Concat(frases).Distinct().Order().ToArray();
int[] Codificar(string s) => s.Select(c => Array.IndexOf(vocab, c)).ToArray();

// --------------------------------------------------------------- 5) TREINO
const int Contexto = 24, Dim = 24, Camadas = 2, Passos = 2000;
const double TaxaMax = 0.01;

var modelo = new MiniGpt(vocab.Length, Contexto, Dim, Camadas, rng);
var adam = new Adam(modelo.Parametros);
Console.WriteLine($"Vocabulário: {vocab.Length} | Parâmetros: {modelo.Parametros.Sum(p => p.Dados.Length)}");

var relogio = Stopwatch.StartNew();
double media = 0;
for (int passo = 1; passo <= Passos; passo++)
{
    // Junta frases sorteadas até encher a janela. O alvo é o mesmo texto
    // deslocado em 1: em cada posição, a resposta certa é o próximo token.
    string texto = "\n";
    while (texto.Length <= Contexto) texto += treino[rng.Next(treino.Length)];
    int[] ids = Codificar(texto);

    var logits = modelo.Forward(ids[..Contexto]);
    var perda = Tensor.CrossEntropy(logits, ids[1..(Contexto + 1)]);
    perda.Backward();
    adam.Passo(TaxaMax * (1 - (double)(passo - 1) / Passos));

    media = passo == 1 ? perda.Dados[0] : 0.98 * media + 0.02 * perda.Dados[0];
    if (passo == 1 || passo % 200 == 0)
        Console.WriteLine($"passo {passo,5} | perda {media:F3} | {relogio.Elapsed.TotalSeconds:F1}s");
}

// -------------------------------------------------------------- 6) GERAÇÃO
string Gerar(string prompt, double temperatura)
{
    var ids = Codificar("\n" + prompt).ToList();
    for (int i = 0; i < 40; i++)
    {
        int[] janela = ids.TakeLast(Contexto).ToArray();
        var logits = modelo.Forward(janela);

        // Só a última linha interessa: ela prevê o próximo token.
        double[] ultima = logits.Dados[^vocab.Length..].Select(x => x / temperatura).ToArray();
        double max = ultima.Max();
        double[] pesos = ultima.Select(x => Math.Exp(x - max)).ToArray();

        double sorteio = rng.NextDouble() * pesos.Sum();
        int proximo = 0;
        while (proximo < pesos.Length - 1 && (sorteio -= pesos[proximo]) > 0) proximo++;

        if (vocab[proximo] == '\n') break;
        ids.Add(proximo);
    }
    return string.Concat(ids.Skip(1).Select(i => vocab[i]));
}

Console.WriteLine("\nFrases geradas:");
foreach (string prompt in new[] { "", "", "", "", "", "", "o gato ", "a maria bebe ", "o pedro pula " })
{
    string f = Gerar(prompt, 0.8);
    string tipo = ineditas.Contains(f) ? "INÉDITA (fora do treino)" : conhecidas.Contains(f) ? "vista no treino" : "fora do padrão";
    Console.WriteLine($"  [{prompt}] -> {f}   <- {tipo}");
}

// ================================================== 3) TENSOR COM AUTOGRAD
// Matriz que lembra como foi calculada. Cada operação guarda uma função que
// devolve o gradiente aos pais (regra da cadeia). Backward() roda tudo ao contrário.
class Tensor(int linhas, int colunas, params Tensor[] pais)
{
    public readonly int L = linhas, C = colunas;
    public readonly double[] Dados = new double[linhas * colunas];
    public readonly double[] Grad = new double[linhas * colunas];
    Action? _voltar;

    public static Tensor Aleatorio(int l, int c, double escala, Random rng)
    {
        var t = new Tensor(l, c);
        for (int i = 0; i < t.Dados.Length; i++) // Box-Muller: distribuição normal
            t.Dados[i] = escala * Math.Sqrt(-2 * Math.Log(1 - rng.NextDouble())) * Math.Cos(2 * Math.PI * rng.NextDouble());
        return t;
    }

    public void Backward()
    {
        var ordem = new List<Tensor>();
        var vistos = new HashSet<Tensor>();
        void Visitar(Tensor t)
        {
            if (!vistos.Add(t)) return;
            foreach (var p in t.Pais) Visitar(p);
            ordem.Add(t);
        }
        Visitar(this);
        Grad[0] = 1;
        for (int i = ordem.Count - 1; i >= 0; i--) ordem[i]._voltar?.Invoke();
    }
    Tensor[] Pais => pais;

    // Multiplicação de matrizes: (n x k) * (k x m) = (n x m)
    public static Tensor operator *(Tensor a, Tensor b)
    {
        var s = new Tensor(a.L, b.C, a, b);
        for (int i = 0; i < a.L; i++)
            for (int k = 0; k < a.C; k++)
                for (int j = 0; j < b.C; j++)
                    s.Dados[i * s.C + j] += a.Dados[i * a.C + k] * b.Dados[k * b.C + j];
        s._voltar = () =>
        {
            for (int i = 0; i < a.L; i++)
                for (int k = 0; k < a.C; k++)
                    for (int j = 0; j < b.C; j++)
                    {
                        double g = s.Grad[i * s.C + j];
                        a.Grad[i * a.C + k] += g * b.Dados[k * b.C + j];
                        b.Grad[k * b.C + j] += g * a.Dados[i * a.C + k];
                    }
        };
        return s;
    }

    public static Tensor operator +(Tensor a, Tensor b)
    {
        var s = new Tensor(a.L, a.C, a, b);
        for (int i = 0; i < s.Dados.Length; i++) s.Dados[i] = a.Dados[i] + b.Dados[i];
        s._voltar = () =>
        {
            for (int i = 0; i < s.Grad.Length; i++) { a.Grad[i] += s.Grad[i]; b.Grad[i] += s.Grad[i]; }
        };
        return s;
    }

    public Tensor Transposta()
    {
        var s = new Tensor(C, L, this);
        for (int i = 0; i < L; i++) for (int j = 0; j < C; j++) s.Dados[j * L + i] = Dados[i * C + j];
        s._voltar = () =>
        {
            for (int i = 0; i < L; i++) for (int j = 0; j < C; j++) Grad[i * C + j] += s.Grad[j * L + i];
        };
        return s;
    }

    public Tensor Relu()
    {
        var s = new Tensor(L, C, this);
        for (int i = 0; i < Dados.Length; i++) s.Dados[i] = Math.Max(0, Dados[i]);
        s._voltar = () => { for (int i = 0; i < Dados.Length; i++) if (Dados[i] > 0) Grad[i] += s.Grad[i]; };
        return s;
    }

    // Embedding: pega a linha da tabela correspondente a cada ID.
    public Tensor Buscar(int[] ids)
    {
        var s = new Tensor(ids.Length, C, this);
        for (int i = 0; i < ids.Length; i++) Array.Copy(Dados, ids[i] * C, s.Dados, i * C, C);
        s._voltar = () =>
        {
            for (int i = 0; i < ids.Length; i++) for (int j = 0; j < C; j++) Grad[ids[i] * C + j] += s.Grad[i * C + j];
        };
        return s;
    }

    // RMSNorm: mantém cada linha numa escala estável, senão o treino explode.
    public Tensor Normalizar()
    {
        var s = new Tensor(L, C, this);
        var rms = new double[L];
        for (int i = 0; i < L; i++)
        {
            double soma = 0;
            for (int j = 0; j < C; j++) soma += Dados[i * C + j] * Dados[i * C + j];
            rms[i] = Math.Sqrt(soma / C + 1e-8);
            for (int j = 0; j < C; j++) s.Dados[i * C + j] = Dados[i * C + j] / rms[i];
        }
        s._voltar = () =>
        {
            for (int i = 0; i < L; i++)
            {
                double proj = 0;
                for (int j = 0; j < C; j++) proj += s.Dados[i * C + j] * s.Grad[i * C + j];
                for (int j = 0; j < C; j++) Grad[i * C + j] += (s.Grad[i * C + j] - s.Dados[i * C + j] * proj / C) / rms[i];
            }
        };
        return s;
    }

    // Softmax causal: vira probabilidades, e a posição i só enxerga de 0 até i.
    public Tensor SoftmaxCausal(double escala)
    {
        var s = new Tensor(L, C, this);
        for (int i = 0; i < L; i++)
        {
            double max = double.NegativeInfinity, soma = 0;
            for (int j = 0; j <= i; j++) max = Math.Max(max, Dados[i * C + j] * escala);
            for (int j = 0; j <= i; j++) soma += s.Dados[i * C + j] = Math.Exp(Dados[i * C + j] * escala - max);
            for (int j = 0; j <= i; j++) s.Dados[i * C + j] /= soma;
        }
        s._voltar = () =>
        {
            for (int i = 0; i < L; i++)
            {
                double proj = 0;
                for (int j = 0; j <= i; j++) proj += s.Dados[i * C + j] * s.Grad[i * C + j];
                for (int j = 0; j <= i; j++) Grad[i * C + j] += escala * s.Dados[i * C + j] * (s.Grad[i * C + j] - proj);
            }
        };
        return s;
    }

    // Perda: -log(probabilidade dada ao token certo), na média das posições.
    public static Tensor CrossEntropy(Tensor logits, int[] alvos)
    {
        int n = logits.L, v = logits.C;
        var s = new Tensor(1, 1, logits);
        var probs = new double[n * v];
        for (int i = 0; i < n; i++)
        {
            double max = double.NegativeInfinity, soma = 0;
            for (int j = 0; j < v; j++) max = Math.Max(max, logits.Dados[i * v + j]);
            for (int j = 0; j < v; j++) soma += probs[i * v + j] = Math.Exp(logits.Dados[i * v + j] - max);
            for (int j = 0; j < v; j++) probs[i * v + j] /= soma;
            s.Dados[0] -= Math.Log(probs[i * v + alvos[i]] + 1e-12) / n;
        }
        s._voltar = () =>
        {
            for (int i = 0; i < n; i++)
                for (int j = 0; j < v; j++)
                    logits.Grad[i * v + j] += s.Grad[0] * (probs[i * v + j] - (j == alvos[i] ? 1 : 0)) / n;
        };
        return s;
    }
}

// =============================================================== 4) MODELO
class Bloco(int dim, Random rng)
{
    readonly Tensor _q = Tensor.Aleatorio(dim, dim, 0.1, rng), _k = Tensor.Aleatorio(dim, dim, 0.1, rng),
                    _v = Tensor.Aleatorio(dim, dim, 0.1, rng), _o = Tensor.Aleatorio(dim, dim, 0.1, rng),
                    _sobe = Tensor.Aleatorio(dim, 4 * dim, 0.1, rng), _desce = Tensor.Aleatorio(4 * dim, dim, 0.1, rng);

    public Tensor[] Parametros => [_q, _k, _v, _o, _sobe, _desce];

    public Tensor Forward(Tensor x)
    {
        // Attention: Q = o que procuro, K = o que ofereço, V = o que entrego.
        var n = x.Normalizar();
        Tensor q = n * _q, k = n * _k, v = n * _v;
        var pesos = (q * k.Transposta()).SoftmaxCausal(1 / Math.Sqrt(dim));
        x = x + pesos * v * _o;                            // "x +" é a conexão residual

        // Feed-forward: cada posição processa sozinha o que acabou de coletar.
        return x + (x.Normalizar() * _sobe).Relu() * _desce;
    }
}

class MiniGpt
{
    readonly Tensor _tokens, _posicoes, _saida;
    readonly Bloco[] _blocos;
    public Tensor[] Parametros { get; }

    public MiniGpt(int vocab, int contexto, int dim, int camadas, Random rng)
    {
        _tokens = Tensor.Aleatorio(vocab, dim, 0.1, rng);
        _posicoes = Tensor.Aleatorio(contexto, dim, 0.1, rng);
        _blocos = Enumerable.Range(0, camadas).Select(_ => new Bloco(dim, rng)).ToArray();
        _saida = Tensor.Aleatorio(dim, vocab, 0.1, rng);
        Parametros = [_tokens, _posicoes, .. _blocos.SelectMany(b => b.Parametros), _saida];
    }

    // Entram T ids, saem T linhas de logits (uma nota para cada token do vocabulário).
    public Tensor Forward(int[] ids)
    {
        var x = _tokens.Buscar(ids) + _posicoes.Buscar(Enumerable.Range(0, ids.Length).ToArray());
        foreach (var bloco in _blocos) x = bloco.Forward(x);
        return x.Normalizar() * _saida;
    }
}

// Adam: gradiente descendente com passo adaptado para cada parâmetro.
class Adam(Tensor[] parametros)
{
    readonly double[][] _m = parametros.Select(p => new double[p.Dados.Length]).ToArray();
    readonly double[][] _v = parametros.Select(p => new double[p.Dados.Length]).ToArray();
    int _t;

    public void Passo(double taxa)
    {
        _t++;
        double cm = 1 - Math.Pow(0.9, _t), cv = 1 - Math.Pow(0.99, _t);
        for (int p = 0; p < parametros.Length; p++)
        {
            double[] d = parametros[p].Dados, g = parametros[p].Grad, m = _m[p], v = _v[p];
            for (int i = 0; i < d.Length; i++)
            {
                m[i] = 0.9 * m[i] + 0.1 * g[i];
                v[i] = 0.99 * v[i] + 0.01 * g[i] * g[i];
                d[i] -= taxa * (m[i] / cm) / (Math.Sqrt(v[i] / cv) + 1e-8);
                g[i] = 0; // zera para o próximo passo
            }
        }
    }
}
