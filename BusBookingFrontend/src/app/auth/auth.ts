import { AuthService } from '../core/services/auth.service'; 
import { Component, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';

@Component({
  imports: [],
  selector: 'app-auth',
  styleUrl: './auth.css',
  templateUrl: './auth.html',
})
export class Auth {

  private router = inject(Router);

  private authService = inject(AuthService);  

  protected readonly http = inject(HttpClient);

  protected readonly isLogin = signal(true);

  protected readonly isAdmin = signal(false);

  protected readonly setupCode = signal('');

  protected readonly success = signal('');

  protected readonly failed = signal('');

  setRole(admin: boolean) {
    this.isAdmin.set(admin);
    this.isLogin.set(true);
    this.clear();
  }

  toggleMode() {
    this.isLogin.update(value => !value);
    this.clear();
  }

  private clear() {
    this.success.set('');
    this.failed.set('');
    this.setupCode.set('');
  }

  loginWithGitHub() {
    window.location.href =
      'http://localhost:5000/api/GitHubAuth/github-login';
  }

  // ---------- User ----------

  onLogin(email: string, password: string) {

    this.success.set('');
    this.failed.set('');

    this.http.post<{ message: string }>(
      'http://localhost:5000/api/User/Login',
      { email, password },
      { withCredentials: true }
    ).subscribe({

      next: () => this.authService.refresh().subscribe(() => this.router.navigate(['/search'])),

      error: err => {
        this.failed.set(
          err.error?.message ?? 'Login failed. Check your email and password.'
        );
      },

    });
  }

  onRegister(username: string, email: string, password: string) {

    this.success.set('');
    this.failed.set('');

    this.http.post<{ message: string }>(
      'http://localhost:5000/api/User/register',
      { name: username, email, password }
    ).subscribe({

      next: res => {
        this.isLogin.set(true);
        this.success.set(res.message ?? 'Registered successfully. Please login.');
      },

      error: err => {
        this.failed.set(err.error?.message ?? 'Registration failed.');
      },

    });
  }

  // ---------- Admin ----------

  onAdminLogin(email: string, password: string) {

    this.success.set('');
    this.failed.set('');

    this.http.post<{ message: string }>(
      'http://localhost:5000/api/admin/auth/login',
      { email, password },
      { withCredentials: true }
    ).subscribe({
      next: () => {
        // this.router.navigate(['/admin/add-bus']);
        this.authService.refresh().subscribe();
        console.log('Admin login successfully.');
      },
      error: err => {
        this.failed.set(err.error?.message ?? 'Admin login failed.');
      },

    });
  }

  onAdminRegister(username: string, email: string, password: string) {

    this.success.set('');
    this.failed.set('');

    this.http.post<{ message: string }>(
      'http://localhost:5000/api/admin/auth/register',
      { name: username, email, password, setupCode: this.setupCode() }
    ).subscribe({

      next: res => {
        this.isLogin.set(true);
        this.setupCode.set('');
        this.success.set(res.message ?? 'Admin registered. Please login.');
      },

      error: err => {
        this.failed.set(err.error?.message ?? 'Admin registration failed.');
      },

    });
  }
}