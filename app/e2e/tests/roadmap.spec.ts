import { expect, test } from '@playwright/test';
import { cadastrarCidadao, cadastrarOrganizacao, dadosDaOrganizacao, dadosDoCidadao, entrar, sair } from './apoio';

test('visitante vê a página pública de transparência pelo rodapé', async ({ page }) => {
  await page.goto('/');
  const link = page.getByRole('link', { name: 'Transparência e impacto', exact: true });
  await expect(link).toBeVisible();
  await link.click();

  await expect(page).toHaveURL(/\/transparencia$/);
  await expect(page.getByRole('heading', { name: 'Transparência e impacto' })).toBeVisible();
});

test('cidadão abre preferências de e-mail, extrato de pontos e código', async ({ page }) => {
  const cidadao = dadosDoCidadao();
  await cadastrarCidadao(page, cidadao);
  await entrar(page, cidadao.email);
  await expect(page).toHaveURL(/\/cidadao\/perfil$/);

  await page.getByRole('link', { name: 'Preferências de e-mail' }).click();
  await expect(page).toHaveURL(/\/cidadao\/preferencias-email$/);
  await expect(page.getByRole('heading', { name: 'Preferências de e-mail' })).toBeVisible();
  await expect(page.getByRole('checkbox', { name: 'Solicitação agendada' })).toBeVisible();

  await page.getByRole('link', { name: 'Extrato de pontos' }).click();
  await expect(page).toHaveURL(/\/cidadao\/pontos$/);
  await expect(page.getByRole('heading', { name: 'Meus pontos' })).toBeVisible();

  await page
    .getByRole('navigation', { name: 'Navegação principal' })
    .getByRole('link', { name: 'Meu código' })
    .click();
  await expect(page).toHaveURL(/\/cidadao\/codigo$/);
  await expect(page.getByRole('heading', { name: 'Meu código' })).toBeVisible();
  await expect(page.getByRole('img', { name: /QR do código/ })).toBeVisible();
});

test('navegação oferece apenas os módulos permitidos a cada papel', async ({ page }) => {
  const links = async () =>
    (await page
      .locator('header a')
      .evaluateAll((elementos) =>
        elementos.map((elemento) => elemento.getAttribute('href') ?? ''),
      )) as string[];

  await page.goto('/');
  expect(await links()).not.toContain('/cidadao/preferencias-email');
  await expect(page.getByRole('link', { name: 'Transparência e impacto', exact: true })).toBeVisible();

  const cidadao = dadosDoCidadao();
  await cadastrarCidadao(page, cidadao);
  await entrar(page, cidadao.email);
  const linksCidadao = await links();
  expect(linksCidadao).toContain('/cidadao/preferencias-email');
  expect(linksCidadao).toContain('/cidadao/pontos');
  expect(linksCidadao).toContain('/cidadao/codigo');

  await sair(page);

  const organizacao = dadosDaOrganizacao();
  await cadastrarOrganizacao(page, organizacao);
  await entrar(page, organizacao.usuario);
  const linksAdmin = await links();
  expect(linksAdmin).toContain('/organizacao/fatores-pontos');
  expect(linksAdmin).not.toContain('/cidadao/preferencias-email');
  expect(linksAdmin).not.toContain('/cidadao/pontos');
});
