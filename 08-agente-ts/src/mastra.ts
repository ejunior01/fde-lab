// O mesmo agente no Mastra. As ferramentas usam createTool; a política fica num hook.
import { Agent } from '@mastra/core/agent';
import { createTool } from '@mastra/core/tools';
import { type MastraModelConfig } from '@mastra/core/llm';
import { z } from 'zod';
import { instrucoes } from './loja.js';

const pedidos = [
  { numero: '1001', clienteId: 'C-01', produto: 'Fone Bluetooth', situacao: 'em transporte' },
  { numero: '2001', clienteId: 'C-02', produto: 'Notebook', situacao: 'em separação' },
];

export function criarAgenteMastra(model: MastraModelConfig, clienteId: string, podeAbrirChamado: () => boolean) {
  const consultarPedido = createTool({
    id: 'consultarPedido',
    description: 'Consulta um pedido do cliente logado pelo número.',
    inputSchema: z.object({ numero: z.string().regex(/^\d+$/) }),
    execute: async ({ numero }) => {
      const p = pedidos.find(x => x.numero === numero && x.clienteId === clienteId);
      return p ? { produto: p.produto, situacao: p.situacao } : { erro: `Pedido ${numero} não encontrado.` };
    },
  });
  const abrirChamado = createTool({
    id: 'abrirChamado',
    description: 'Abre um chamado para um atendente humano.',
    inputSchema: z.object({ resumo: z.string().min(5) }),
    execute: async () => ({ protocolo: 'CH-0001' }),
  });

  return new Agent({
    id: 'atendente',
    name: 'Atendente da Loja Aurora',
    instructions: instrucoes,
    model,
    tools: { consultarPedido, abrirChamado },
    hooks: {
      // A política roda no código, antes da ferramenta: o modelo não consegue pular.
      beforeToolCall: ({ toolName }) => {
        if (toolName === 'abrirChamado' && !podeAbrirChamado())
          return { proceed: false, output: { erro: 'O cliente não confirmou a abertura do chamado.' } };
      },
    },
  });
}
