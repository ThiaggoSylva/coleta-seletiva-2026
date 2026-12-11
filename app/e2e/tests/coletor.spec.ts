import { APIRequestContext, expect, test } from '@playwright/test';
import {
  SENHA_INICIAL,
  SENHA_NOVA,
  alterarSenhaNoPrimeiroAcesso,
  dadosDaOrganizacao,
  entrar,
  sufixoUnico,
} from './apoio';

interface Sessao {
  token: string;
  organizacaoId: string;
}

function diaDaSemanaEmSaoPaulo(deslocamentoEmDias: number): string {
  return new Intl.DateTimeFormat('en-US', {
    timeZone: 'America/Sao_Paulo',
    weekday: 'long',
  }).format(new Date(Date.now() + deslocamentoEmDias * 86_400_000));
}

function dataEmSaoPaulo(deslocamentoEmDias: number): string {
  return new Intl.DateTimeFormat('sv-SE', { timeZone: 'America/Sao_Paulo' }).format(
    new Date(Date.now() + deslocamentoEmDias * 86_400_000),
  );
}

async function exigirOk(resposta: { ok(): boolean; status(): number; text(): Promise<string> }) {
  if (!resposta.ok()) {
    throw new Error(`API respondeu ${resposta.status()}: ${await resposta.text()}`);
  }
}

async function chamar(
  request: APIRequestContext,
  metodo: 'get' | 'post' | 'put',
  caminho: string,
  token?: string,
  corpo?: unknown,
) {
  const resposta = await request[metodo](caminho, {
    headers: token === undefined ? undefined : { Authorization: `Bearer ${token}` },
    data: corpo,
  });
  await exigirOk(resposta);
  return resposta;
}

async function autenticar(
  request: APIRequestContext,
  identificador: string,
  senha = SENHA_INICIAL,
): Promise<Sessao> {
  const resposta = await chamar(request, 'post', '/api/v1/auth/login', undefined, {
    identificador,
    senha,
  });
  const sessao = await resposta.json();

  return {
    token: sessao.tokenDeAcesso as string,
    organizacaoId: sessao.usuario.organizacaoId as string,
  };
}

/**
 * Prepara organização publicada, coletor, cidadão e rota atribuída pela API.
 * A tela do coletor é exercitada de verdade a partir do login.
 */
async function prepararRota(
  request: APIRequestContext,
): Promise<{ emailColetor: string; solicitacaoId: string; tokenAdmin: string }> {
  const organizacao = dadosDaOrganizacao('rota');
  const sufixo = sufixoUnico();

  await chamar(request, 'post', '/api/v1/auth/registro-organizacao', undefined, {
    nomeOrganizacao: organizacao.nome,
    tipo: 'Cooperativa',
    usuario: organizacao.usuario,
    email: organizacao.email,
    senha: organizacao.senha,
  });

  const admin = await autenticar(request, organizacao.usuario);

  const municipios = await (
    await chamar(request, 'get', '/api/v1/publico/municipios?uf=GO&texto=Goi%C3%A2nia')
  ).json();
  const tipos = await (await chamar(request, 'get', '/api/v1/publico/tipos')).json();
  const municipioId = municipios[0].id as number;
  const tipoResiduoId = tipos[0].id as string;

  await chamar(request, 'put', '/api/v1/organizacao/municipios', admin.token, {
    municipioIds: [municipioId],
  });
  await chamar(request, 'put', '/api/v1/organizacao/tipos', admin.token, {
    tipos: [{ tipoResiduoId, aceitaRetiradaDomiciliar: true }],
  });
  await chamar(request, 'put', '/api/v1/organizacao/periodos', admin.token, {
    periodos: [{ periodo: 'Manha', horaInicio: '08:00', horaFim: '12:00' }],
  });
  await chamar(request, 'put', '/api/v1/disponibilidade-retirada', admin.token, {
    dias: [1, 2].map((deslocamento) => ({
      diaDaSemana: diaDaSemanaEmSaoPaulo(deslocamento),
      periodo: 'Manha',
      capacidade: 10,
    })),
  });
  await chamar(request, 'put', '/api/v1/organizacao/publicacao', admin.token, {
    publicada: true,
  });

  const coletor = {
    nome: `Coletor ${sufixo}`,
    usuario: `coletor${sufixo}`,
    email: `coletor${sufixo}@example.org`,
    senha: SENHA_INICIAL,
  };
  const contaDoColetor = await (
    await chamar(request, 'post', '/api/v1/coletores', admin.token, coletor)
  ).json();

  const cidadao = {
    nome: `Ana Teste ${sufixo}`,
    email: `cidadao${sufixo}@example.org`,
    telefone: '(62) 99999-0000',
    senha: SENHA_INICIAL,
  };
  await chamar(request, 'post', '/api/v1/auth/registro-cidadao', undefined, cidadao);

  const sessaoDoCidadao = await autenticar(request, cidadao.email);
  const data = dataEmSaoPaulo(1);

  const retirada = await (
    await chamar(request, 'post', '/api/v1/retiradas', sessaoDoCidadao.token, {
      organizacaoId: admin.organizacaoId,
      municipioId,
      bairro: 'Setor Bueno',
      rua: 'Rua das Flores',
      numero: '123',
      complemento: null,
      cep: '74000000',
      pontoReferencia: null,
      observacoes: null,
      data,
      periodo: 'Manha',
      itens: [{ tipoResiduoId, quantidadeEstimada: 2 }],
    })
  ).json();

  await chamar(request, 'post', `/api/v1/retiradas/${retirada.id}/agendar`, admin.token, {
    data,
    periodo: 'Manha',
  });

  const rota = await (
    await chamar(request, 'post', '/api/v1/rotas', admin.token, {
      data,
      periodo: 'Manha',
    })
  ).json();

  await chamar(request, 'put', `/api/v1/rotas/${rota.id}/coletor`, admin.token, {
    coletorUsuarioId: contaDoColetor.id,
    versao: rota.versao,
  });

  return {
    emailColetor: coletor.email,
    solicitacaoId: retirada.id as string,
    tokenAdmin: admin.token,
  };
}

test('coletor baixa a rota, executa offline, sincroniza e vê o conflito', async ({
  page,
  request,
  context,
}) => {
  const preparo = await prepararRota(request);

  await entrar(page, preparo.emailColetor);
  await expect(page).toHaveURL(/\/acesso\/trocar-senha$/);
  await alterarSenhaNoPrimeiroAcesso(page, SENHA_INICIAL, SENHA_NOVA);

  await entrar(page, preparo.emailColetor, SENHA_NOVA);
  await expect(page).toHaveURL(/\/coletor$/);
  await expect(page.getByRole('heading', { name: 'Rota do coletor' })).toBeVisible();

  // Download: a rota atribuída fica no dispositivo com os tipos de resíduo.
  await page.getByRole('button', { name: 'Baixar rota' }).click();
  await expect(page.getByText('Rota baixada para uso offline.')).toBeVisible();
  await expect(page.getByText(/Ana Teste/)).toBeVisible();

  // Execução sem rede: a fila local cresce e nada é enviado ainda.
  await context.setOffline(true);
  await page.getByLabel(/Quantidade de Ana Teste/).fill('2');
  await page.getByRole('button', { name: 'Registrar execução' }).click();
  await expect(page.getByText('Execução registrada no dispositivo.')).toBeVisible();
  await expect(page.getByText('Pendências de sincronização: 1')).toBeVisible();
  await context.setOffline(false);

  // A retirada muda no servidor antes da sincronização.
  await chamar(request, 'post', `/api/v1/retiradas/${preparo.solicitacaoId}/reagendar`, preparo.tokenAdmin, {
    data: dataEmSaoPaulo(2),
    periodo: 'Manha',
  });

  await page.getByRole('button', { name: 'Sincronizar pendências' }).click();
  await expect(page.getByRole('heading', { name: 'Revisar conflitos' })).toBeVisible();
  await expect(page.getByText('pendente(s) de revisão')).toBeVisible();
});
