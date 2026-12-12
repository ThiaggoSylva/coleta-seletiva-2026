import { Routes } from '@angular/router';

export const TRANSPARENCIA_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./transparencia.page').then((m) => m.TransparenciaPage),
  },
  {
    path: ':id',
    loadComponent: () =>
      import('./transparencia-detalhe.page').then((m) => m.TransparenciaDetalhePage),
  },
];
