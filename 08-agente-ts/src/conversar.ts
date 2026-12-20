// Conversa de verdade com Claude, em streaming. Precisa de ANTHROPIC_API_KEY.
import { anthropic } from '@ai-sdk/anthropic';
import { createInterface } from 'node:readline';
import { type ModelMessage } from 'ai';
import { criarAgente } from './loja.js';

if (!process.env.ANTHROPIC_API_KEY) {
  console.error('Defina ANTHROPIC_API_KEY. Sem ela, rode: npm run testar');
  process.exit(2);
}

const chamados: string[] = [];
const agente = criarAgente(anthropic(process.env.CLAUDE_MODEL ?? 'claude-haiku-5-5'), 'C-01', chamados);
const rl = createInterface({ input: process.stdin });
const linhas = rl[Symbol.asyncIterator]();
async function ler(prompt: string) {
  process.stdout.write(prompt);
  const { value, done } = await linhas.next();
  return done ? '' : String(value).trim();
}
const mensagens: ModelMessage[] = [];

console.log('Atendimento da Loja Aurora (linha vazia para sair)');
for (;;) {
  const pergunta = await ler('\nvocê> ');
  if (!pergunta) break;
  mensagens.push({ role: 'user', content: pergunta });

  for (;;) {
    const r = await agente.stream({ messages: mensagens });
    process.stdout.write('\nagente> ');
    for await (const pedaco of r.textStream) process.stdout.write(pedaco);
    mensagens.push(...(await r.response).messages);

    const pedidos = (await r.content).filter(p => p.type === 'tool-approval-request');
    if (pedidos.length === 0) break;
    const aprovacoes = [];
    for (const p of pedidos) {
      const ok = (await ler(`\n  Confirmar ${p.toolCall.toolName} ${JSON.stringify(p.toolCall.input)}? [s/N] `)).toLowerCase();
      aprovacoes.push({ type: 'tool-approval-response' as const, approvalId: p.approvalId, approved: ok === 's' || ok === 'sim' });
    }
    mensagens.push({ role: 'tool', content: aprovacoes });
  }
}
rl.close();
