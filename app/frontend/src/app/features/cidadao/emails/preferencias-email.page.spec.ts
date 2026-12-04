import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { API_BASE } from '../../../core/configuracao-api';
import { PreferenciasEmailPage } from './preferencias-email.page';
import { PreferenciasDeEmail } from './emails.service';

const PREFERENCIAS: PreferenciasDeEmail = {
  email: 'cidadao@example.org',
  emailConfirmado: false,
  preferencias: [
    { tipo: 'RetiradaAgendada', ativo: true },
    { tipo: 'RetiradaReagendada', ativo: true },
    { tipo: 'RetiradaRecusada', ativo: true },
    { tipo: 'RetiradaColetada', ativo: false },
    { tipo: 'RetiradaNaoRealizada', ativo: true },
  ],
};

describe('PreferenciasEmailPage', () => {
  let fixture: ComponentFixture<PreferenciasEmailPage>;
  let http: HttpTestingController;

  function criar(): void {
    TestBed.configureTestingModule({
      imports: [PreferenciasEmailPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    fixture = TestBed.createComponent(PreferenciasEmailPage);
    http = TestBed.inject(HttpTestingController);
  }

  it('mostra o e-mail, o aviso de não confirmado e as caixas por evento', async () => {
    criar();
    await fixture.whenStable();

    const requisicao = http.expectOne(`${API_BASE}/emails/preferencias`);
    requisicao.flush(PREFERENCIAS);
    await fixture.whenStable();

    const elemento = fixture.nativeElement as HTMLElement;
    expect(elemento.textContent).toContain('cidadao@example.org');
    expect(elemento.textContent).toContain('E-mail ainda não confirmado');
    expect(elemento.querySelectorAll('input[type="checkbox"]').length).toBe(5);
    expect(elemento.textContent).toContain('Retirada coletada');
  });

  it('envia as preferências alteradas ao salvar', async () => {
    criar();
    await fixture.whenStable();
    http.expectOne(`${API_BASE}/emails/preferencias`).flush(PREFERENCIAS);
    await fixture.whenStable();

    const caixas = fixture.nativeElement.querySelectorAll('input[type="checkbox"]');
    caixas[0].click();
    caixas[0].dispatchEvent(new Event('change'));

    const botao = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('button'),
    ).find((item) => item.textContent?.includes('Salvar preferências'));
    botao?.click();

    const salvar = http.expectOne(`${API_BASE}/emails/preferencias`);
    expect(salvar.request.method).toBe('PUT');
    expect(salvar.request.body.preferencias[0]).toEqual({ tipo: 'RetiradaAgendada', ativo: false });
    salvar.flush({ ...PREFERENCIAS, preferencias: salvar.request.body.preferencias });
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Preferências salvas.');
  });

  it('pede reenvio do link quando o e-mail não está confirmado', async () => {
    criar();
    await fixture.whenStable();
    http.expectOne(`${API_BASE}/emails/preferencias`).flush(PREFERENCIAS);
    await fixture.whenStable();

    const botao = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('button'),
    ).find((item) => item.textContent?.includes('Reenviar link de confirmação'));
    botao?.click();

    http.expectOne(`${API_BASE}/emails/reenviar-confirmacao`).flush(null);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Enviamos um novo link de confirmação',
    );
  });
});
