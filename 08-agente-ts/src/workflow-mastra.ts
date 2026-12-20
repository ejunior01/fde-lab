// Um workflow do Mastra: passos fixos, com schemas, sem LLM decidindo a ordem.
// Elegibilidade de troca: regra de negócio determinística, que não deve depender do modelo.
import { createStep, createWorkflow } from '@mastra/core/workflows';
import { z } from 'zod';

const pedido = z.object({ numero: z.string(), diasDesdeEntrega: z.number().int().nonnegative(), defeito: z.boolean() });

const verificarPrazo = createStep({
  id: 'verificar-prazo',
  inputSchema: pedido,
  outputSchema: pedido.extend({ dentroDoPrazo: z.boolean(), prazo: z.number() }),
  execute: async ({ inputData }) => {
    const prazo = inputData.defeito ? 90 : 7; // trocas.md: arrependimento em 7 dias; garantia.md: 90 dias (não eletrônicos)
    return { ...inputData, prazo, dentroDoPrazo: inputData.diasDesdeEntrega <= prazo };
  },
});

const decidir = createStep({
  id: 'decidir',
  inputSchema: verificarPrazo.outputSchema,
  outputSchema: z.object({ elegivel: z.boolean(), motivo: z.string() }),
  execute: async ({ inputData: d }) => ({
    elegivel: d.dentroDoPrazo,
    motivo: d.dentroDoPrazo
      ? `Pedido ${d.numero} dentro do prazo de ${d.prazo} dias.`
      : `Pedido ${d.numero} fora do prazo de ${d.prazo} dias (${d.diasDesdeEntrega} dias desde a entrega).`,
  }),
});

export const elegibilidadeDeTroca = createWorkflow({
  id: 'elegibilidade-de-troca',
  inputSchema: pedido,
  outputSchema: decidir.outputSchema,
})
  .then(verificarPrazo)
  .then(decidir)
  .commit();
