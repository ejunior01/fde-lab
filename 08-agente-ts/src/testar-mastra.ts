import { MockLanguageModelV4 } from 'ai/test';
import { criarAgenteMastra } from './mastra.js';
import { elegibilidadeDeTroca } from './workflow-mastra.js';

let falhas = 0;
const checar = (nome: string, ok: boolean, d = '') => { console.log(`${ok ? 'OK   ' : 'FALHA'} ${nome}${ok || !d ? '' : ' -> ' + d}`); if (!ok) falhas++; };
const uso = { inputTokens: { total: 50, noCache: 50, cacheRead: undefined, cacheWrite: undefined }, outputTokens: { total: 10, text: 10, reasoning: undefined } };
const texto = (t: string) => ({ content: [{ type: 'text', text: t }], finishReason: { unified: 'stop', raw: undefined }, usage: uso, warnings: [] });
const pede = (nome: string, input: object) => ({
  content: [{ type: 'tool-call', toolCallId: 'c1', toolName: nome, input: JSON.stringify(input) }],
  finishReason: { unified: 'tool-calls', raw: undefined }, usage: uso, warnings: [],
});
function modeloFalso(...respostas: object[]) {
  const recebidos: unknown[] = [];
  const model = new MockLanguageModelV4({
    doGenerate: async (o) => { recebidos.push(o.prompt); const r = respostas[recebidos.length - 1]; if (!r) throw new Error('chamada a mais'); return r as never; },
  });
  return { model, recebidos };
}

{
  const { model, recebidos } = modeloFalso(pede('consultarPedido', { numero: '1001' }), texto('Está em transporte.'));
  const r = await criarAgenteMastra(model, 'C-01', () => false).generate('Cadê o 1001?');
  checar('mastra: loop com ferramenta', recebidos.length === 2 && JSON.stringify(recebidos[1]).includes('em transporte'));
  checar('mastra: texto final', r.text === 'Está em transporte.', r.text);
}
{
  const { model, recebidos } = modeloFalso(pede('consultarPedido', { numero: '2001' }), texto('Não encontrei.'));
  await criarAgenteMastra(model, 'C-01', () => false).generate('E o 2001?');
  checar('mastra: pedido de outro cliente não vaza', !JSON.stringify(recebidos[1]).includes('Notebook'));
}
{
  const { model, recebidos } = modeloFalso(pede('abrirChamado', { resumo: 'Quer um atendente' }), texto('Preciso da sua confirmação.'));
  await criarAgenteMastra(model, 'C-01', () => false).generate('Quero um humano');
  const enviado = JSON.stringify(recebidos[1]);
  checar('mastra: hook bloqueia sem confirmação', enviado.includes('não confirmou') && !enviado.includes('CH-0001'), enviado.slice(-300));
}
{
  const { model, recebidos } = modeloFalso(pede('abrirChamado', { resumo: 'Quer um atendente' }), texto('Aberto.'));
  await criarAgenteMastra(model, 'C-01', () => true).generate('Quero um humano, confirmo');
  checar('mastra: com confirmação, executa', JSON.stringify(recebidos[1]).includes('CH-0001'));
}
for (const [entrada, esperado] of [
  [{ numero: '1002', diasDesdeEntrega: 5, defeito: false }, true],
  [{ numero: '1003', diasDesdeEntrega: 40, defeito: false }, false],
  [{ numero: '1003', diasDesdeEntrega: 40, defeito: true }, true],
] as const) {
  const run = await elegibilidadeDeTroca.createRun();
  const r = await run.start({ inputData: entrada });
  checar(`workflow: ${entrada.diasDesdeEntrega} dias, defeito=${entrada.defeito}`,
    r.status === 'success' && r.result.elegivel === esperado, JSON.stringify(r));
}
console.log(falhas === 0 ? 'Mastra: tudo certo.' : `Mastra: ${falhas} falha(s).`);
process.exit(falhas === 0 ? 0 : 1);
