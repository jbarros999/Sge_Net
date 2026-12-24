import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { AuthService } from '../../core/auth.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

@Component({
  selector: 'app-alterar-senha',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    SgePageHeaderComponent,
  ],
  template: `
    <sge-page-header titulo="Alterar minha senha" icone="key">
      <a mat-stroked-button routerLink="/dashboard">Voltar</a>
    </sge-page-header>

    <form class="senha" [formGroup]="form" (ngSubmit)="alterar()">
      <mat-form-field appearance="outline">
        <mat-label>Senha atual</mat-label>
        <input matInput type="password" formControlName="senhaAtual" autocomplete="current-password" />
      </mat-form-field>

      <mat-form-field appearance="outline">
        <mat-label>Nova senha</mat-label>
        <input matInput type="password" formControlName="novaSenha" autocomplete="new-password" />
      </mat-form-field>

      <mat-form-field appearance="outline">
        <mat-label>Repita a nova senha</mat-label>
        <input matInput type="password" formControlName="confirmarNovaSenha" autocomplete="new-password" />
        @if (form.controls.confirmarNovaSenha.touched
          && form.controls.novaSenha.value !== form.controls.confirmarNovaSenha.value) {
          <mat-error>As senhas não coincidem.</mat-error>
        }
      </mat-form-field>

      @if (erro()) {
        <p class="senha__mensagem senha__mensagem--erro" role="alert">{{ erro() }}</p>
      }
      @if (sucesso()) {
        <p class="senha__mensagem senha__mensagem--sucesso" role="status">{{ sucesso() }}</p>
      }

      <button mat-flat-button class="sge-btn-brand" type="submit" [disabled]="salvando() || form.invalid">
        <mat-icon>key</mat-icon>
        {{ salvando() ? 'Salvando...' : 'Alterar senha' }}
      </button>
    </form>
  `,
  styles: [`
    .senha {
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
      max-width: 480px;
      margin-top: 1rem;
      padding: 1.25rem;
      background: var(--sge-surface);
      border: 1px solid var(--sge-border);
      border-radius: var(--sge-radius);
      box-shadow: var(--sge-shadow);
    }

    .senha__mensagem { margin: 0 0 0.5rem; }
    .senha__mensagem--erro { color: #b71c1c; }
    .senha__mensagem--sucesso { color: #1b5e20; }
  `],
})
export class AlterarSenhaComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);

  readonly salvando = signal(false);
  readonly erro = signal('');
  readonly sucesso = signal('');

  readonly form = this.fb.nonNullable.group({
    senhaAtual: ['', Validators.required],
    novaSenha: ['', Validators.required],
    confirmarNovaSenha: ['', Validators.required],
  });

  alterar(): void {
    this.erro.set('');
    this.sucesso.set('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { senhaAtual, novaSenha, confirmarNovaSenha } = this.form.getRawValue();
    if (novaSenha !== confirmarNovaSenha) {
      this.form.controls.confirmarNovaSenha.markAsTouched();
      this.erro.set('A confirmação da nova senha não confere.');
      return;
    }

    this.salvando.set(true);
    this.auth.alterarSenha(senhaAtual, novaSenha, confirmarNovaSenha)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.salvando.set(false);
          this.form.reset();
          this.sucesso.set('Senha alterada com sucesso.');
        },
        error: (err: HttpErrorResponse) => {
          this.salvando.set(false);
          this.erro.set(this.extrairErro(err));
        },
      });
  }

  private extrairErro(err: HttpErrorResponse): string {
    if (err.status === 401) return err.error?.erro ?? 'A senha atual está incorreta.';
    if (err.status === 429) return 'Muitas tentativas. Aguarde um minuto e tente novamente.';
    if (Array.isArray(err.error?.erros)) return err.error.erros.join(' ');
    return 'Não foi possível alterar a senha.';
  }
}
