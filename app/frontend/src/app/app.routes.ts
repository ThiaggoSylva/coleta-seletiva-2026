import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'acesso/login',
  },
  {
    path: 'acesso',
    loadChildren: () => import('./features/acesso/acesso.routes').then((m) => m.ACESSO_ROUTES),
  },
  {
    path: 'cidadao',
    loadChildren: () => import('./features/cidadao/cidadao.routes').then((m) => m.CIDADAO_ROUTES),
  },
  {
    path: 'pontos',
    loadChildren: () => import('./features/publico/publico.routes').then((m) => m.PUBLICO_ROUTES),
  },
  {
    path: 'coletor',
    loadChildren: () => import('./features/coletor/coletor.routes').then((m) => m.COLETOR_ROUTES),
  },
  {
    path: 'organizacao',
    loadChildren: () =>
      import('./features/organizacao/organizacao.routes').then((m) => m.ORGANIZACAO_ROUTES),
  },
  {
    path: 'emails/descadastrar',
    loadComponent: () =>
      import('./features/emails/descadastrar.page').then((m) => m.DescadastrarEmailPage),
  },
  {
    path: 'em-breve',
    loadChildren: () => import('./features/roadmap/roadmap.routes').then((m) => m.ROADMAP_ROUTES),
  },
];
