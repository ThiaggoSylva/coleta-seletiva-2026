import { Routes } from '@angular/router';
import { autenticadoGuard, papelGuard, primeiroAcessoGuard } from '../../core/auth/auth.guards';

const GUARDAS_DE_ADMINISTRADOR = [
  autenticadoGuard,
  primeiroAcessoGuard,
  papelGuard('Administrador'),
];

export const ORGANIZACAO_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'inicio',
  },
  {
    path: 'inicio',
    canActivate: [autenticadoGuard, primeiroAcessoGuard, papelGuard('Administrador', 'Operador')],
    loadComponent: () => import('./inicio/inicio.page').then((m) => m.InicioPage),
  },
  {
    path: 'equipe',
    pathMatch: 'full',
    canActivate: GUARDAS_DE_ADMINISTRADOR,
    loadComponent: () => import('./equipe/equipe.page').then((m) => m.EquipePage),
  },
  {
    path: 'perfil',
    canActivate: GUARDAS_DE_ADMINISTRADOR,
    loadComponent: () => import('./perfil/perfil.page').then((m) => m.PerfilPage),
  },
  {
    path: 'pontos',
    pathMatch: 'full',
    canActivate: GUARDAS_DE_ADMINISTRADOR,
    loadComponent: () => import('./pontos/pontos.page').then((m) => m.PontosPage),
  },
  {
    path: 'pontos/:id/fotos',
    canActivate: [autenticadoGuard, primeiroAcessoGuard, papelGuard('Administrador', 'Operador')],
    loadComponent: () => import('./pontos/fotos-ponto.page').then((m) => m.FotosDePontoPage),
  },
  {
    path: 'fatores-pontos',
    pathMatch: 'full',
    canActivate: GUARDAS_DE_ADMINISTRADOR,
    loadComponent: () => import('./pontos/fatores-pontos.page').then((m) => m.FatoresDePontosPage),
  },
  {
    path: 'pontos/novo',
    canActivate: GUARDAS_DE_ADMINISTRADOR,
    loadComponent: () => import('./pontos/ponto.page').then((m) => m.PontoPage),
  },
  {
    path: 'pontos/:id/editar',
    canActivate: GUARDAS_DE_ADMINISTRADOR,
    loadComponent: () => import('./pontos/ponto.page').then((m) => m.PontoPage),
  },
  {
    path: 'equipe/nova',
    canActivate: GUARDAS_DE_ADMINISTRADOR,
    loadComponent: () => import('./equipe/operador.page').then((m) => m.OperadorPage),
  },
  {
    path: 'equipe/:id/editar',
    canActivate: GUARDAS_DE_ADMINISTRADOR,
    loadComponent: () => import('./equipe/operador.page').then((m) => m.OperadorPage),
  },
  {
    path: 'retiradas',
    pathMatch: 'full',
    canActivate: [autenticadoGuard, primeiroAcessoGuard, papelGuard('Administrador', 'Operador')],
    loadComponent: () =>
      import('./retiradas/retiradas.page').then((m) => m.RetiradasDaOrganizacaoPage),
  },
  {
    path: 'retiradas/:id',
    canActivate: [autenticadoGuard, primeiroAcessoGuard, papelGuard('Administrador', 'Operador')],
    loadComponent: () =>
      import('./retiradas/retirada.page').then((m) => m.RetiradaDaOrganizacaoPage),
  },
  {
    path: 'disponibilidade',
    canActivate: GUARDAS_DE_ADMINISTRADOR,
    loadComponent: () =>
      import('./retiradas/disponibilidade.page').then((m) => m.DisponibilidadePage),
  },
  {
    path: 'volumes',
    canActivate: [autenticadoGuard, primeiroAcessoGuard, papelGuard('Administrador', 'Operador')],
    loadComponent: () => import('./retiradas/volumes.page').then((m) => m.VolumesPage),
  },
  {
    path: 'painel',
    canActivate: GUARDAS_DE_ADMINISTRADOR,
    loadComponent: () => import('./retiradas/painel.page').then((m) => m.PainelPage),
  },
];
