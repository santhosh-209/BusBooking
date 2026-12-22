import { Component, inject,signal } from '@angular/core';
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

  protected readonly http = inject(HttpClient);

  protected readonly isLogin = signal(true);

  protected readonly success = signal('');

  protected readonly failed = signal('');

  toggleMode() {
    this.isLogin.update(value => !value);
    this.success.set('');
    this.failed.set('');
  }

loginWithGitHub() {
  window.location.href =
    'http://localhost:5000/api/GitHubAuth/github-login';
}
  onLogin(email: string, password: string) {

    this.success.set('');
    this.failed.set('');

    const payload = { email, password };

    this.http.post<{ message: string }>(
      'http://localhost:5000/api/Auth/Login',
      payload,
      { withCredentials: true }
    ).subscribe({

      next: res => {
        this.success.set(res.message);
        console.log('Login successful:', res.message);
        // this.router.navigate(['/jobs']);
      },

      error: err => {
        console.error('Login API error:', err);

        this.failed.set(
          err.error?.message ?? 'Login failed. Check your email and password.'
        );
      },

    });
  }

  onRegister(username: string, email: string, password: string) {

    console.log('hi');
    this.success.set('');
    this.failed.set('');

    // Backend RegisterRequestDto expects Name, Email and Password
    const payload = {
      name: username,
      email,
      password
    };

    this.http.post<{ message: string }>(
      'http://localhost:5000/api/Auth/register',
      payload
    ).subscribe({

      next: res => {
        this.isLogin.set(true);

        this.success.set(
          res.message ?? 'Registered successfully. Please login.'
        );
      },

      error: err => {
        console.error('Register API error:', err);

        this.failed.set(
          err.error?.message ?? 'Registration failed.'
        );
      },

    });
  }
}
