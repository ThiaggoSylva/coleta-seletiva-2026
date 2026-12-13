/**
 * Espelho estável do catálogo da Application (DT-38). Os identificadores, fases
 * e rotas são verificados por teste de paridade; textos e rotas mudam junto com
 * a API, na mesma entrega. Nenhum item contém dado pessoal ou de organização.
 */
export interface ModuloEmBreve {
  readonly id: string;
  readonly titulo: string;
  readonly descricao: string;
  readonly fase: string;
  readonly rota: string;
  readonly situacao: 'em_breve';
}

// A F10 entregou a transparência de impacto, último módulo anunciado.
export const CATALOGO_DE_PLACEHOLDERS: readonly ModuloEmBreve[] = [];
