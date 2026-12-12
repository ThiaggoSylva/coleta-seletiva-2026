import { Routes } from '@angular/router';
import { autenticadoGuard, papelGuard, primeiroAcessoGuard } from '../../core/auth/auth.guards';

const GUARDAS_DA_PLATAFORMA = [
  autenticadoGuard,
  primeiroAcessoGuard,
  papelGuard('AdministradorDaPlataforma'),
];

export const PLATAFORMA_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'verificacoes',
  },
  {
    path: 'verificacoes',
    canActivate: GUARDAS_DA_PLATAFORMA,
    loadComponent: () => import('./verificacoes.page').then((m) => m.VerificacoesPage),
  },
  {
    path: 'fatores-impacto',
    canActivate: GUARDAS_DA_PLATAFORMA,
    loadComponent: () => import('./fatores-impacto.page').then((m) => m.FatoresDeImpactoPage),
  },
];
