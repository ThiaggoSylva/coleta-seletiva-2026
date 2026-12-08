import { expect, test, type Page } from '@playwright/test';
import { join } from 'node:path';
import {
  cadastrarOrganizacao,
  dadosDaOrganizacao,
  entrar,
  sair,
  sufixoUnico,
} from './apoio';

// Foto real (PNG 320x240) usada no upload: o backend valida assinatura e
// decodificação de verdade e exige ao menos 200 pixels em cada lado (DT-48).
const CAMINHO_DA_FOTO = join(__dirname, '..', 'fixtures', 'foto-de-ponto.png');

// A galeria pública é filha da rota do módulo público: /pontos + pontos/:id.
const URL_PUBLICA = (pontoId: string) => `/pontos/pontos/${pontoId}`;

async function habilitarMunicipioETipo(page: Page): Promise<void> {
  await page.goto('/organizacao/perfil');
  await expect(page.getByRole('heading', { name: 'Perfil da organização' })).toBeVisible();

  // O <label> do select contém as 27 opções, então getByLabel não casa o nome
  // acessível; o seletor por papel usa o nome calculado pelo navegador.
  await page.getByRole('combobox', { name: 'UF', exact: true }).selectOption('GO');
  await page.getByRole('textbox', { name: 'Nome do município' }).fill('Goiânia');
  await page.getByRole('button', { name: 'Buscar', exact: true }).click();

  const resultado = page.getByRole('listitem').filter({ hasText: 'Goiânia — GO' });
  await expect(resultado.first()).toBeVisible();
  await resultado.first().getByRole('button', { name: 'Adicionar' }).click();

  await page.getByRole('button', { name: 'Salvar municípios' }).click();
  await expect(page.getByText('Municípios atualizados.')).toBeVisible();

  const tipos = page.getByRole('checkbox');
  await expect(tipos.first()).toBeVisible();
  await tipos.first().check();
  await page.getByRole('button', { name: 'Salvar tipos' }).click();
  await expect(page.getByText('Tipos de resíduo atualizados.')).toBeVisible();

  await page.getByRole('button', { name: 'Publicar organização' }).click();
  await expect(page.getByText('Organização publicada.')).toBeVisible();
}

async function criarPonto(page: Page): Promise<string> {
  const nome = `Ecoponto ${sufixoUnico()}`;

  await page.goto('/organizacao/pontos/novo');
  await page.getByRole('textbox', { name: 'Nome do ponto' }).fill(nome);
  await page.getByRole('textbox', { name: 'Bairro', exact: true }).fill('Setor Central');
  await page.getByRole('textbox', { name: 'Rua', exact: true }).fill('Rua 7');
  await page.getByRole('textbox', { name: 'Número', exact: true }).fill('123');
  await page.getByRole('textbox', { name: 'CEP', exact: true }).fill('74000-000');

  const tipo = page.getByRole('checkbox').first();
  await expect(tipo).toBeVisible();
  await tipo.check();

  await page.getByRole('button', { name: 'Salvar ponto' }).click();
  await expect(page).toHaveURL(/\/organizacao\/pontos(\?criado=1)?$/);
  await expect(page.getByText('Ponto cadastrado.')).toBeVisible();
  await expect(page.getByRole('cell', { name: nome, exact: true })).toBeVisible();

  // O identificador do ponto só aparece no endereço das ações da tabela.
  const href = await page
    .getByRole('row', { name: new RegExp(nome) })
    .getByRole('link', { name: 'Editar', exact: true })
    .getAttribute('href');
  const identificador = href?.match(/pontos\/([0-9a-f-]{36})\/editar/)?.[1];
  expect(identificador, 'o link de edição deve expor o identificador do ponto').toBeTruthy();

  return identificador as string;
}

test('equipe envia foto, aprova e a galeria pública passa a exibi-la (J-03)', async ({ page }) => {
  const organizacao = dadosDaOrganizacao('fotos');
  await cadastrarOrganizacao(page, organizacao);
  await entrar(page, organizacao.usuario);

  await habilitarMunicipioETipo(page);
  const pontoId = await criarPonto(page);

  await page.goto(`/organizacao/pontos/${pontoId}/fotos`);
  await expect(page.getByRole('heading', { name: 'Fotos do ponto' })).toBeVisible();
  await expect(page.getByText('Nenhuma foto enviada ainda.')).toBeVisible();

  // Upload: a foto entra como Pendente e nada aparece no público antes da aprovação.
  await page.locator('input[type="file"]').setInputFiles(CAMINHO_DA_FOTO);
  await expect(page.getByText('Foto enviada.')).toBeVisible();

  const fotoPendente = page.getByRole('article').filter({ hasText: 'Pendente' });
  await expect(fotoPendente).toHaveCount(1);
  await expect(fotoPendente.getByText(/KB · image\/png/)).toBeVisible();

  await sair(page);
  await page.goto(URL_PUBLICA(pontoId));
  await expect(page.getByText('Nenhuma foto disponível para este ponto.')).toBeVisible();

  // Aprovação: somente o Administrador decide e a foto passa a ser pública.
  await entrar(page, organizacao.usuario);
  await page.goto(`/organizacao/pontos/${pontoId}/fotos`);
  await page.getByRole('button', { name: 'Aprovar', exact: true }).click();
  await expect(page.getByText('Foto aprovada.')).toBeVisible();
  await expect(page.getByRole('article').filter({ hasText: 'Aprovada' })).toHaveCount(1);
  await expect(page.getByRole('button', { name: 'Aprovar', exact: true })).toHaveCount(0);

  // Galeria pública: visitante anônimo vê a imagem servida pelo endpoint público.
  await sair(page);
  await page.goto(URL_PUBLICA(pontoId));
  await expect(page.getByRole('heading', { name: 'Fotos do ponto' })).toBeVisible();

  const imagem = page.getByRole('img', { name: 'Foto do ponto', exact: true });
  await expect(imagem).toHaveCount(1);
  await expect(imagem).toBeVisible();
  await expect(imagem).toHaveAttribute(
    'src',
    new RegExp(`/api/v1/publico/pontos/${pontoId}/fotos/[0-9a-f-]{36}$`),
  );

  // A imagem só conta como exibida se o binário foi realmente carregado.
  await expect
    .poll(async () => imagem.evaluate((elemento: HTMLImageElement) => elemento.naturalWidth))
    .toBeGreaterThan(0);

  const larguraNaTela = await imagem.evaluate(
    (elemento: HTMLImageElement) => elemento.getBoundingClientRect().width,
  );
  expect(larguraNaTela).toBeGreaterThan(0);
});
