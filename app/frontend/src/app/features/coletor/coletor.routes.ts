import { Routes } from '@angular/router';
import { autenticadoGuard, papelGuard, primeiroAcessoGuard } from '../../core/auth/auth.guards';

export const COLETOR_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    canActivate: [autenticadoGuard, primeiroAcessoGuard, papelGuard('Coletor')],
    loadComponent: () => import('./rota/rota-do-coletor.page').then((m) => m.RotaDoColetorPage),
  },
];
