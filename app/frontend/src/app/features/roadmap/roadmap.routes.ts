import { Routes } from '@angular/router';
import { autenticadoGuard, papelGuard, primeiroAcessoGuard } from '../../core/auth/auth.guards';

const GUARDAS_DA_EQUIPE = [
  autenticadoGuard,
  primeiroAcessoGuard,
  papelGuard('Administrador', 'Operador'),
];

export const ROADMAP_ROUTES: Routes = [
  {
    path: 'transparencia-impacto',
    data: { modulo: 'transparencia-impacto' },
    loadComponent: () => import('./em-breve.page').then((m) => m.EmBrevePage),
  },
];
