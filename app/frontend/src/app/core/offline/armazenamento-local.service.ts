import { Injectable, InjectionToken, inject } from '@angular/core';
import { IDBPDatabase, openDB } from 'idb';

/** Tempo de vida dos dados locais da rota (RNF-05; DT-27). */
export const EXPIRACAO_DOS_DADOS_MS = new InjectionToken<number>('EXPIRACAO_DOS_DADOS_MS', {
  providedIn: 'root',
  factory: () => 12 * 60 * 60 * 1000,
});

const NOME_DO_BANCO = 'coleta-seletiva-coletor';
const VERSAO_DO_BANCO = 1;
const STORE_DE_CHAVES = 'chaves';
const STORE_DE_DADOS = 'dados';
const ID_DA_CHAVE = 'chave-da-rota';
const CHAVE_DA_ROTA = 'rota-baixada';

interface EsquemaDoBanco {
  chaves: { key: string; value: CryptoKey };
  dados: {
    key: string;
    value: { id: string; iv: Uint8Array<ArrayBuffer>; conteudo: ArrayBuffer; expiraEm: number };
  };
}

interface RegistroCifrado {
  id: string;
  iv: Uint8Array<ArrayBuffer>;
  conteudo: ArrayBuffer;
  expiraEm: number;
}

/**
 * Guarda os dados do coletor no IndexedDB cifrados com AES-GCM. A chave é
 * gerada como não exportável e fica em store separada; o logout e a expiração
 * apagam banco e chave (RNF-05; DT-27).
 */
@Injectable({ providedIn: 'root' })
export class ArmazenamentoLocalCifrado {
  private readonly expiracaoMs = inject(EXPIRACAO_DOS_DADOS_MS);
  private banco: Promise<IDBPDatabase<EsquemaDoBanco>> | null = null;
  private chave: Promise<CryptoKey> | null = null;

  salvarRota(rota: unknown): Promise<void> {
    return this.salvarDado(CHAVE_DA_ROTA, rota);
  }

  obterRota<T>(): Promise<T | null> {
    return this.obterDado<T>(CHAVE_DA_ROTA);
  }

  async salvarDado(chave: string, valor: unknown): Promise<void> {
    const chaveDeCifra = await this.obterChave();
    const iv = crypto.getRandomValues(new Uint8Array(12));
    const conteudo = await crypto.subtle.encrypt(
      { name: 'AES-GCM', iv },
      chaveDeCifra,
      new TextEncoder().encode(JSON.stringify(valor)),
    );

    await this.gravarRegistro({
      id: chave,
      iv,
      conteudo,
      expiraEm: Date.now() + this.expiracaoMs,
    });
  }

  async obterDado<T>(chave: string): Promise<T | null> {
    const registro = await this.lerRegistro(chave);
    if (registro === null) {
      return null;
    }

    if (registro.expiraEm <= Date.now()) {
      await this.limparTudo();
      return null;
    }

    const chaveDeCifra = await this.obterChave();
    const claro = await crypto.subtle.decrypt(
      { name: 'AES-GCM', iv: registro.iv },
      chaveDeCifra,
      registro.conteudo,
    );

    return JSON.parse(new TextDecoder().decode(claro)) as T;
  }

  /** Apaga o banco e descarta a chave. Chamado no logout e na expiração. */
  async limparTudo(): Promise<void> {
    const banco = this.banco;
    this.banco = null;
    this.chave = null;

    if (banco !== null) {
      try {
        (await banco).close();
      } catch {
        // Banco que nunca abriu não precisa de fechamento.
      }
    }

    if (typeof indexedDB === 'undefined') {
      return;
    }

    await new Promise<void>((resolver) => {
      const requisicao = indexedDB.deleteDatabase(NOME_DO_BANCO);
      let concluido = false;
      const concluir = () => {
        if (concluido) {
          return;
        }

        concluido = true;
        clearTimeout(limite);
        resolver();
      };
      // Banco ainda aberto por outra aba não pode travar o logout.
      const limite = setTimeout(concluir, 1000);
      requisicao.onsuccess = concluir;
      requisicao.onerror = concluir;
      requisicao.onblocked = concluir;
    });
  }

  private async gravarRegistro(registro: RegistroCifrado): Promise<void> {
    const banco = await this.abrirBanco();
    await banco.put(STORE_DE_DADOS, registro, registro.id);
  }

  private async lerRegistro(chave: string): Promise<RegistroCifrado | null> {
    const banco = await this.abrirBanco();
    const registro = await banco.get(STORE_DE_DADOS, chave);
    return registro ?? null;
  }

  private obterChave(): Promise<CryptoKey> {
    this.chave ??= this.carregarOuCriarChave();
    return this.chave;
  }

  private async carregarOuCriarChave(): Promise<CryptoKey> {
    const banco = await this.abrirBanco();
    const existente = await banco.get(STORE_DE_CHAVES, ID_DA_CHAVE);
    if (existente !== undefined) {
      return existente;
    }

    const nova = await crypto.subtle.generateKey({ name: 'AES-GCM', length: 256 }, false, [
      'encrypt',
      'decrypt',
    ]);
    await banco.put(STORE_DE_CHAVES, nova, ID_DA_CHAVE);
    return nova;
  }

  private abrirBanco(): Promise<IDBPDatabase<EsquemaDoBanco>> {
    this.banco ??= openDB<EsquemaDoBanco>(NOME_DO_BANCO, VERSAO_DO_BANCO, {
      upgrade(banco) {
        if (!banco.objectStoreNames.contains(STORE_DE_CHAVES)) {
          banco.createObjectStore(STORE_DE_CHAVES);
        }

        if (!banco.objectStoreNames.contains(STORE_DE_DADOS)) {
          banco.createObjectStore(STORE_DE_DADOS);
        }
      },
    });

    return this.banco;
  }
}
