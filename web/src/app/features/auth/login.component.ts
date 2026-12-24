import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { SgeSelectBuscaComponent } from '../../shared/sge-select-busca/sge-select-busca.component';
import { AuthService, EmpresaLoginOpcao } from '../../core/auth.service';
import { EmpresasService } from '../../core/empresas.service';

@Component({
  selector: 'app-login',
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    SgeSelectBuscaComponent,
  ],
  template: `
    <div class="login">
      <form class="login__card" [formGroup]="form" (ngSubmit)="entrar()">
        <div class="login__marca">
          <img
            class="login__logo"
            src="/logo-sge.png"
            alt="SGe — Sistema de Gerenciamento Eletrônico"
          />
        </div>
        <p class="login__produto">SGe.Net ERP</p>

        @if (carregando()) {
          <mat-progress-bar mode="indeterminate" />
        }

        <sge-select-busca formControlName="idEmpresa"
                          rotulo="Empresa"
                          prefixIcon="business"
                          valorVazio=""
                          [permitirLimpar]="false"
                          subscriptSizing="dynamic"
                          [opcoes]="empresasOpcoes()" />

        <mat-form-field appearance="outline">
          <mat-label>Usuário</mat-label>
          <mat-icon matPrefix>person</mat-icon>
          <input matInput formControlName="login" autocomplete="username" autofocus />
        </mat-form-field>

        <mat-form-field appearance="outline">
          <mat-label>Senha</mat-label>
          <mat-icon matPrefix>lock</mat-icon>
          <input matInput type="password" formControlName="senha" autocomplete="current-password" />
        </mat-form-field>

        @if (erro()) {
          <p class="login__erro">{{ erro() }}</p>
        }

        <button
          mat-flat-button
          class="sge-btn-brand login__entrar"
          type="submit"
          [disabled]="carregando() || form.invalid"
        >
          <mat-icon>login</mat-icon>
          Entrar
        </button>
      </form>
    </div>
  `,
  styles: [`
    .login {
      display: flex;
      min-height: 100vh;
      align-items: center;
      justify-content: center;
      background: linear-gradient(135deg, var(--sge-brand-dark), var(--sge-brand));
      padding: 1rem;
    }

    .login__card {
      width: min(380px, 100%);
      display: flex;
      flex-direction: column;
      gap: 1rem;
      background: #fff;
      border: 1px solid rgba(255, 255, 255, 0.35);
      border-radius: 14px;
      padding: 2.25rem;
      box-shadow: 0 18px 50px rgba(15, 23, 42, .28);
    }

    .login__marca {
      display: block;
      margin-top: 0.25rem;
    }

    .login__logo {
      width: 100%;
      height: auto;
      display: block;
    }

    .login__produto {
      color: var(--sge-text-muted);
      font-size: 0.95rem;
      margin: -0.75rem 0 0.25rem;
      text-align: center;
    }

    .login__entrar {
      height: 44px;
    }

    .login__erro {
      color: #b71c1c;
      margin: 0;
      text-align: center;
      font-size: 0.9rem;
    }
  `],
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly empresasService = inject(EmpresasService);
  private readonly router = inject(Router);

  readonly carregando = signal(false);
  readonly erro = signal('');
  readonly empresas = signal<EmpresaLoginOpcao[]>([]);
  readonly empresasOpcoes = computed(() =>
    this.empresas().map((e) => ({ id: e.id, descricao: e.razaoSocial })));

  readonly form = this.fb.nonNullable.group({
    idEmpresa: ['', Validators.required],
    login: ['', Validators.required],
    senha: ['', Validators.required],
  });

  constructor() {
    this.empresasService.opcoesLogin().subscribe({
      next: (empresas) => this.empresas.set(empresas),
      error: () => this.erro.set('Não foi possível carregar as empresas. Tente novamente.'),
    });
  }

  entrar(): void {
    if (this.form.invalid) return;
    this.erro.set('');
    this.carregando.set(true);
    const { login, senha, idEmpresa } = this.form.getRawValue();

    this.auth.login(login, senha, Number(idEmpresa)).subscribe({
      next: () => {
        this.carregando.set(false);
        void this.router.navigate(['/']);
      },
      error: (err: HttpErrorResponse) => {
        this.carregando.set(false);
        this.erro.set(err.status === 401 ? 'Usuário ou senha inválidos.' : 'Falha ao entrar. Tente novamente.');
      },
    });
  }
}
