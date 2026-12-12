import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { EmBrevePage } from './em-breve.page';

async function criarPagina(moduloId: string) {
  TestBed.resetTestingModule();
  await TestBed.configureTestingModule({
    imports: [EmBrevePage],
    providers: [
      provideRouter([]),
      { provide: ActivatedRoute, useValue: { snapshot: { data: { modulo: moduloId } } } },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(EmBrevePage);
  await fixture.whenStable();
  return fixture;
}

describe('EmBrevePage', () => {
  it('mostra aviso genérico quando não há módulo em breve', async () => {
    const fixture = await criarPagina('transparencia-impacto');
    const elemento = fixture.nativeElement as HTMLElement;

    expect(elemento.querySelector('h1')?.textContent).toContain('Em breve');
    expect(elemento.textContent).toContain('Este conteúdo ainda não está disponível.');
    expect(elemento.querySelector('form')).toBeNull();
    expect(elemento.querySelector('button')).toBeNull();
  });
});
