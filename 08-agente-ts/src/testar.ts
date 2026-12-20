// Testes offline: um modelo falso pede ferramentas e responde. Sem chave, sem rede.
import { type ModelMessage, type ToolApprovalResponse } from 'ai';
import { MockLanguageModelV4 } from 'ai/test';
import { criarAgente } from './loja.js';

let falhas = 0;
function checar(nome: string, ok: boolean, detalhe = '') {
  console.log(`${ok ? 'OK   ' : 'FALHA'} ${nome}${ok || !detalhe ? '' : ' -> ' + detalhe}`);
  if (!ok) falhas++;
}

const uso = (entrada: number, saida: number) => ({
  inputTokens: { total: entrada, noCache: entrada, cacheRead: undefined, cacheWrite: undefined },
  outputTokens: { total: saida, text: saida, reasoning: undefined },
});
const texto = (t: string) => ({
  content: [{ type: 'text' as const, text: t }],
  finishReason: { unified: 'stop' as const, raw: undefined },
  usage: uso(100, 20), warnings: [],
});
const pedeFerramenta = (nome: string, input: object) => ({
  content: [{ type: 'tool-call' as const, toolCallId: 'call-1', toolName: nome, input: JSON.stringify(input) }],
  finishReason: { unified: 'tool-calls' as const, raw: undefined },
  usage: uso(80, 15), warnings: [],
});

/** Devolve as respostas em ordem e guarda o que o SDK mandou ao modelo em cada chamada. */
function modeloFalso(...respostas: object[]) {
  const recebidos: unknown[] = [];
  const model = new MockLanguageModelV4({
    doGenerate: async (opcoes) => {
      recebidos.push(opcoes.prompt);
      const r = respostas[recebidos.length - 1];
      if (!r) throw new Error('chamada a mais ao modelo');
      return r as never;
    },
  });
  return { model, recebidos };
}

// 1. O loop: ferramenta pedida, executada, resultado devolvido ao modelo, resposta final.
{
  const { model, recebidos } = modeloFalso(pedeFerramenta('consultarPedido', { numero: '1001' }), texto('Seu fone está em transporte.'));
  const r = await criarAgente(model, 'C-01').generate({ prompt: 'Cadê meu pedido 1001?' });
  checar('loop: duas chamadas ao modelo', recebidos.length === 2, String(recebidos.length));
  checar('loop: resultado da ferramenta volta ao modelo', JSON.stringify(recebidos[1]).includes('em transporte'));
  checar('loop: texto final', r.text === 'Seu fone está em transporte.', r.text);
  checar('loop: uso somado dos passos', r.totalUsage.inputTokens === 180 && r.totalUsage.outputTokens === 35,
    JSON.stringify(r.totalUsage));
}

// 2. Autorização no código: o pedido 2001 é de outro cliente.
{
  const { model, recebidos } = modeloFalso(pedeFerramenta('consultarPedido', { numero: '2001' }), texto('Não encontrei.'));
  await criarAgente(model, 'C-01').generate({ prompt: 'E o 2001?' });
  const enviado = JSON.stringify(recebidos[1]);
  checar('autorização: pedido de outro cliente não vaza', enviado.includes('não encontrado') && !enviado.includes('Notebook'));
}

// 3. Aprovação humana: abrirChamado para e espera, sem executar.
{
  const chamados: string[] = [];
  const { model, recebidos } = modeloFalso(pedeFerramenta('abrirChamado', { resumo: 'Cliente quer trocar a cafeteira' }));
  const r = await criarAgente(model, 'C-01', chamados).generate({ prompt: 'Quero falar com alguém' });
  const pedidosDeAprovacao = r.content.filter(p => p.type === 'tool-approval-request');
  checar('aprovação: pede aprovação', pedidosDeAprovacao.length === 1, JSON.stringify(r.content.map(p => p.type)));
  checar('aprovação: não executa antes de aprovar', chamados.length === 0);
  checar('aprovação: não chama o modelo de novo', recebidos.length === 1, String(recebidos.length));
}

// 4. Aprovado pela pessoa: a ferramenta roda na chamada seguinte.
{
  const chamados: string[] = [];
  const { model, recebidos } = modeloFalso(pedeFerramenta('abrirChamado', { resumo: 'Cliente quer trocar a cafeteira' }),
                                          texto('Chamado CH-0001 aberto.'));
  const agente = criarAgente(model, 'C-01', chamados);
  const mensagens: ModelMessage[] = [{ role: 'user', content: 'Quero falar com alguém' }];
  const r1 = await agente.generate({ messages: mensagens });
  mensagens.push(...r1.responseMessages);
  const respostas: ToolApprovalResponse[] = r1.content
    .filter(p => p.type === 'tool-approval-request')
    .map(p => ({ type: 'tool-approval-response', approvalId: p.approvalId, approved: true }));
  mensagens.push({ role: 'tool', content: respostas });
  const r2 = await agente.generate({ messages: mensagens });
  checar('aprovado: executa a ferramenta', chamados.length === 1, String(chamados.length));
  checar('aprovado: protocolo volta ao modelo', JSON.stringify(recebidos[1]).includes('CH-0001'));
  checar('aprovado: resposta final', r2.text === 'Chamado CH-0001 aberto.', r2.text);
}

// 5. Entrada inválida: o schema barra antes do execute.
{
  const { model, recebidos } = modeloFalso(pedeFerramenta('consultarPedido', { numero: '10; DROP' }), texto('Pode confirmar o número?'));
  await criarAgente(model, 'C-01').generate({ prompt: 'pedido 10; DROP' });
  checar('validação: erro de schema volta ao modelo', recebidos.length === 2 && /error|erro|invalid/i.test(JSON.stringify(recebidos[1])));
}

console.log(falhas === 0 ? 'Tudo certo.' : `${falhas} falha(s).`);
process.exit(falhas === 0 ? 0 : 1);
