import { Component, computed, effect, inject } from '@angular/core';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { Papel } from './core/auth/auth.models';
import { AuthService } from './core/auth/auth.service';
import { NotificacoesService } from './core/servicos/notificacoes.service';
import { SinoNotificacoes } from './shared/notificacoes/sino-notificacoes';

const ROTULOS_DE_PAPEL: Record<Papel, string> = {
  Administrador: 'Administrador',
  Operador: 'Operador',
  Cidadao: 'Cidadão',
  Coletor: 'Coletor',
  AdministradorDaPlataforma: 'Administrador da plataforma',
};

@Component({
  imports: [RouterOutlet, RouterLink, SinoNotificacoes],
  selector: 'app-root',
  templateUrl: './app.html',
})
export class App {
  private readonly router = inject(Router);
  private readonly notificacoes = inject(NotificacoesService);
  protected readonly auth = inject(AuthService);

  constructor() {
    effect(() => {
      if (this.auth.autenticado()) {
        this.notificacoes.iniciar();
      } else {
        this.notificacoes.parar();
      }
    });
  }

  protected readonly rotuloDoPapel = computed(() => {
    const papel = this.auth.papel();
    return papel === null ? '' : ROTULOS_DE_PAPEL[papel];
  });

  protected readonly inicial = computed(() => {
    const nome = this.auth.contaAtual()?.nome?.trim() ?? '';
    return nome.length === 0 ? '·' : nome.slice(0, 1).toUpperCase();
  });

  protected sair(): void {
    this.auth.logout().subscribe(() => {
      void this.router.navigate(['/acesso/login']);
    });
  }
}
