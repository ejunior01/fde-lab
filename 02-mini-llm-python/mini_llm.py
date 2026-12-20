"""Mini-GPT do zero em Python puro. Sem NumPy, sem PyTorch: só a biblioteca padrão.
Rodar: python mini_llm.py

Roteiro:  1) dados  2) tokenizer  3) tensor + autograd  4) modelo  5) treino  6) geração
"""
import math
import random
import time


# ================================================== 3) TENSOR COM AUTOGRAD
class Tensor:
    """Matriz (lista de linhas) que lembra como foi calculada.

    Cada operação guarda uma função que devolve o gradiente aos pais
    (regra da cadeia). backward() roda tudo ao contrário.
    """

    def __init__(self, dados, pais=()):
        self.dados = dados
        self.grad = [[0.0] * len(dados[0]) for _ in dados]
        self.pais = pais
        self.voltar = None

    @staticmethod
    def aleatorio(linhas, colunas, escala=0.1):
        return Tensor([[random.gauss(0, escala) for _ in range(colunas)] for _ in range(linhas)])

    def acumular(self, g):
        for linha, lg in zip(self.grad, g):
            for j, x in enumerate(lg):
                linha[j] += x

    def backward(self):
        ordem, vistos = [], set()

        def visitar(t):
            if id(t) in vistos:
                return
            vistos.add(id(t))
            for p in t.pais:
                visitar(p)
            ordem.append(t)

        visitar(self)
        self.grad[0][0] = 1.0
        for t in reversed(ordem):
            if t.voltar:
                t.voltar()

    def __matmul__(self, b):
        """Multiplicação de matrizes: (n x k) @ (k x m) = (n x m)"""
        a = self
        s = Tensor(matmul(a.dados, b.dados), (a, b))

        def voltar():
            a.acumular(matmul(s.grad, transpor(b.dados)))
            b.acumular(matmul(transpor(a.dados), s.grad))

        s.voltar = voltar
        return s

    def __add__(self, b):
        s = Tensor([[x + y for x, y in zip(la, lb)] for la, lb in zip(self.dados, b.dados)], (self, b))

        def voltar():
            self.acumular(s.grad)
            b.acumular(s.grad)

        s.voltar = voltar
        return s

    def transposta(self):
        s = Tensor(transpor(self.dados), (self,))
        s.voltar = lambda: self.acumular(transpor(s.grad))
        return s

    def relu(self):
        s = Tensor([[max(0.0, x) for x in l] for l in self.dados], (self,))
        s.voltar = lambda: self.acumular(
            [[g if x > 0 else 0.0 for x, g in zip(l, lg)] for l, lg in zip(self.dados, s.grad)])
        return s

    def buscar(self, ids):
        """Embedding: pega a linha da tabela correspondente a cada ID."""
        s = Tensor([self.dados[i][:] for i in ids], (self,))

        def voltar():
            for i, lg in zip(ids, s.grad):
                for j, g in enumerate(lg):
                    self.grad[i][j] += g

        s.voltar = voltar
        return s

    def normalizar(self):
        """RMSNorm: mantém cada linha numa escala estável, senão o treino explode."""
        n = len(self.dados[0])
        rms = [math.sqrt(sum(x * x for x in l) / n + 1e-8) for l in self.dados]
        s = Tensor([[x / r for x in l] for l, r in zip(self.dados, rms)], (self,))

        def voltar():
            g = []
            for y, lg, r in zip(s.dados, s.grad, rms):
                proj = sum(a * b for a, b in zip(y, lg)) / n
                g.append([(b - a * proj) / r for a, b in zip(y, lg)])
            self.acumular(g)

        s.voltar = voltar
        return s

    def softmax_causal(self, escala):
        """Vira probabilidades, e a posição i só enxerga de 0 até i."""
        n = len(self.dados[0])
        s = Tensor([softmax([x * escala for x in l[:i + 1]]) + [0.0] * (n - i - 1)
                    for i, l in enumerate(self.dados)], (self,))

        def voltar():
            g = []
            for p, lg in zip(s.dados, s.grad):
                proj = sum(a * b for a, b in zip(p, lg))
                g.append([escala * a * (b - proj) for a, b in zip(p, lg)])
            self.acumular(g)

        s.voltar = voltar
        return s

    def cross_entropy(self, alvos):
        """Perda: -log(probabilidade dada ao token certo), na média das posições."""
        n = len(alvos)
        probs = [softmax(l) for l in self.dados]
        s = Tensor([[-sum(math.log(p[a] + 1e-12) for p, a in zip(probs, alvos)) / n]], (self,))
        s.voltar = lambda: self.acumular(
            [[(x - (j == a)) / n for j, x in enumerate(p)] for p, a in zip(probs, alvos)])
        return s


def transpor(m):
    return [list(c) for c in zip(*m)]


def matmul(a, b):
    colunas = list(zip(*b))
    return [[sum(map(float.__mul__, linha, col)) for col in colunas] for linha in a]


def softmax(xs):
    maior = max(xs)
    e = [math.exp(x - maior) for x in xs]
    total = sum(e)
    return [x / total for x in e]


# =============================================================== 4) MODELO
class Bloco:
    def __init__(self, dim):
        self.dim = dim
        self.q, self.k, self.v, self.o = (Tensor.aleatorio(dim, dim) for _ in range(4))
        self.sobe = Tensor.aleatorio(dim, 4 * dim)
        self.desce = Tensor.aleatorio(4 * dim, dim)
        self.parametros = [self.q, self.k, self.v, self.o, self.sobe, self.desce]

    def forward(self, x):
        # Attention: Q = o que procuro, K = o que ofereço, V = o que entrego.
        n = x.normalizar()
        q, k, v = n @ self.q, n @ self.k, n @ self.v
        pesos = (q @ k.transposta()).softmax_causal(1 / math.sqrt(self.dim))
        x = x + pesos @ v @ self.o                       # "x +" é a conexão residual

        # Feed-forward: cada posição processa sozinha o que acabou de coletar.
        return x + (x.normalizar() @ self.sobe).relu() @ self.desce


class MiniGpt:
    def __init__(self, vocab, contexto, dim, camadas):
        self.tokens = Tensor.aleatorio(vocab, dim)
        self.posicoes = Tensor.aleatorio(contexto, dim)
        self.blocos = [Bloco(dim) for _ in range(camadas)]
        self.saida = Tensor.aleatorio(dim, vocab)
        self.parametros = [self.tokens, self.posicoes, self.saida]
        for b in self.blocos:
            self.parametros += b.parametros

    def forward(self, ids):
        """Entram T ids, saem T linhas de logits (uma nota para cada token do vocabulário)."""
        x = self.tokens.buscar(ids) + self.posicoes.buscar(range(len(ids)))
        for bloco in self.blocos:
            x = bloco.forward(x)
        return x.normalizar() @ self.saida


class Adam:
    """Gradiente descendente com passo adaptado para cada parâmetro."""

    def __init__(self, parametros):
        # Uma tupla (dados, grad, m, v) por linha de cada matriz.
        self.linhas = [(d, g, [0.0] * len(d), [0.0] * len(d))
                       for p in parametros for d, g in zip(p.dados, p.grad)]
        self.t = 0

    def passo(self, taxa):
        self.t += 1
        cm, cv = 1 - 0.9 ** self.t, 1 - 0.99 ** self.t
        for d, g, m, v in self.linhas:
            for i, gi in enumerate(g):
                m[i] = 0.9 * m[i] + 0.1 * gi
                v[i] = 0.99 * v[i] + 0.01 * gi * gi
                d[i] -= taxa * (m[i] / cm) / (math.sqrt(v[i] / cv) + 1e-8)
                g[i] = 0.0  # zera para o próximo passo


def main():
    random.seed(42)

    # ------------------------------------------------------------ 1) DADOS
    # Uma "língua" minúscula. 20% das frases ficam fora do treino: se o modelo
    # gerar alguma delas, aprendeu o padrão em vez de só decorar.
    sujeitos = ["o gato", "a gata", "o menino", "a menina", "o pato",
                "a vaca", "o rato", "a ana", "o pedro", "a maria"]
    acoes = ["come pão", "come peixe", "come queijo", "bebe água", "bebe leite", "bebe suco",
             "vê a lua", "vê o sol", "vê o mar", "pula o muro", "pula a pedra", "pula a corda"]
    frases = [f"{s} {a}.\n" for s in sujeitos for a in acoes]
    random.shuffle(frases)
    corte = len(frases) * 8 // 10
    treino = frases[:corte]
    conhecidas = {f.strip() for f in treino}
    ineditas = {f.strip() for f in frases[corte:]}

    # -------------------------------------------------------- 2) TOKENIZER
    # Aqui cada caractere é um token. LLMs reais usam pedaços de palavras (BPE).
    vocab = sorted(set("".join(frases)))
    codificar = {c: i for i, c in enumerate(vocab)}

    # ----------------------------------------------------------- 5) TREINO
    contexto, dim, camadas, passos, taxa_max = 24, 24, 2, 2000, 0.01
    modelo = MiniGpt(len(vocab), contexto, dim, camadas)
    adam = Adam(modelo.parametros)
    total = sum(len(p.dados) * len(p.dados[0]) for p in modelo.parametros)
    print(f"Vocabulário: {len(vocab)} | Parâmetros: {total}")

    inicio, media = time.time(), None
    for passo in range(1, passos + 1):
        # Junta frases sorteadas até encher a janela. O alvo é o mesmo texto
        # deslocado em 1: em cada posição, a resposta certa é o próximo token.
        texto = "\n"
        while len(texto) <= contexto:
            texto += random.choice(treino)
        ids = [codificar[c] for c in texto]

        perda = modelo.forward(ids[:contexto]).cross_entropy(ids[1:contexto + 1])
        perda.backward()
        adam.passo(taxa_max * (1 - (passo - 1) / passos))

        valor = perda.dados[0][0]
        media = valor if media is None else 0.98 * media + 0.02 * valor
        if passo == 1 or passo % 200 == 0:
            print(f"passo {passo:5} | perda {media:.3f} | {time.time() - inicio:.1f}s", flush=True)

    # ---------------------------------------------------------- 6) GERAÇÃO
    def gerar(prompt, temperatura):
        ids = [codificar[c] for c in "\n" + prompt]
        for _ in range(40):
            # Só a última linha interessa: ela prevê o próximo token.
            ultima = modelo.forward(ids[-contexto:]).dados[-1]
            probs = softmax([x / temperatura for x in ultima])
            proximo = random.choices(range(len(vocab)), probs)[0]
            if vocab[proximo] == "\n":
                break
            ids.append(proximo)
        return "".join(vocab[i] for i in ids[1:])

    print("\nFrases geradas:")
    for prompt in ["", "", "", "", "", "", "o gato ", "a maria bebe ", "o pedro pula "]:
        f = gerar(prompt, 0.8)
        tipo = ("INÉDITA (fora do treino)" if f in ineditas
                else "vista no treino" if f in conhecidas else "fora do padrão")
        print(f"  [{prompt}] -> {f}   <- {tipo}")


if __name__ == "__main__":
    main()
