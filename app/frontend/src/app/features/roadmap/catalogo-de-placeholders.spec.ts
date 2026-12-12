import { CATALOGO_DE_PLACEHOLDERS } from './catalogo-de-placeholders';

describe('Catálogo de placeholders (espelho do contrato da API)', () => {
  it('fica vazio depois da entrega da F10', () => {
    expect(CATALOGO_DE_PLACEHOLDERS).toEqual([]);
  });
});
