import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ProfileSummary } from '../../../core/models/profile.models';
import { AuthService } from '../../../core/services/auth.service';
import { ProfileService, profileError } from '../../../core/services/profile.service';

@Component({
  selector: 'app-profile-page',
  imports: [FormsModule, RouterLink, DatePipe, CurrencyPipe],
  templateUrl: './profile-page.html',
  styleUrl: './profile-page.css',
})
export class ProfilePage implements OnInit {
  protected auth = inject(AuthService);
  private profileService = inject(ProfileService);
  private router = inject(Router);

  tab = signal<'overview' | 'settings'>('overview');

  // overview
  summary = signal<ProfileSummary | null>(null);
  loading = signal(true);
  error = signal('');

  // edit name
  nameInput = signal('');
  savingName = signal(false);
  nameMsg = signal('');
  nameErr = signal('');

  // change password
  currentPassword = signal('');
  newPassword = signal('');
  confirmPassword = signal('');
  showPasswords = signal(false);
  savingPassword = signal(false);
  pwMsg = signal('');
  pwErr = signal('');

  // live password strength meter
  strength = computed(() => {
    const p = this.newPassword();
    if (!p) return { percent: 0, label: '', level: '' };
    const points = [
      p.length >= 8,
      p.length >= 12,
      /[a-z]/.test(p) && /[A-Z]/.test(p),
      /\d/.test(p),
      /[^A-Za-z0-9]/.test(p),
    ].filter(Boolean).length;

    if (p.length < 8) return { percent: 15, label: 'Too short (minimum 8 characters)', level: 'weak' };
    if (points <= 2) return { percent: 35, label: 'Weak', level: 'weak' };
    if (points === 3) return { percent: 60, label: 'Fair', level: 'fair' };
    if (points === 4) return { percent: 80, label: 'Good', level: 'good' };
    return { percent: 100, label: 'Strong', level: 'strong' };
  });

  ngOnInit() {
    const u = this.auth.user();
    if (u) this.nameInput.set(u.name);

    // The statistics are for customers; an admin has no booking history.
    if (this.auth.isAdmin()) {
      this.loading.set(false);
      return;
    }

    this.profileService.getSummary().subscribe({
      next: (s) => {
        this.summary.set(s);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        if (err.status === 401) {
          this.auth.clear();
          this.router.navigate(['/login']);
          return;
        }
        this.error.set(profileError(err));
        this.loading.set(false);
      },
    });
  }

  setTab(tab: 'overview' | 'settings') {
    this.tab.set(tab);
  }

  saveName() {
    this.nameMsg.set('');
    this.nameErr.set('');
    const name = this.nameInput().trim();

    if (name.length < 2) {
      this.nameErr.set('Name must be at least 2 characters.');
      return;
    }
    if (name === this.auth.user()?.name) {
      this.nameErr.set('That is already your name.');
      return;
    }

    this.savingName.set(true);
    this.profileService.updateName(name).subscribe({
      next: (u) => {
        this.auth.user.set(u);        // the navbar updates by itself
        this.nameMsg.set('Name updated.');
        this.savingName.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.nameErr.set(profileError(err));
        this.savingName.set(false);
      },
    });
  }

  changePassword() {
    this.pwMsg.set('');
    this.pwErr.set('');
    const current = this.currentPassword();
    const next = this.newPassword();

    if (!current || !next || !this.confirmPassword()) {
      this.pwErr.set('Please fill in all three password fields.');
      return;
    }
    if (next.length < 8) {
      this.pwErr.set('New password must be at least 8 characters.');
      return;
    }
    if (next !== this.confirmPassword()) {
      this.pwErr.set('New password and confirmation do not match.');
      return;
    }
    if (next === current) {
      this.pwErr.set('New password must be different from the current one.');
      return;
    }

    this.savingPassword.set(true);
    this.profileService.changePassword(current, next).subscribe({
      next: (res) => {
        this.pwMsg.set(res.message);
        this.currentPassword.set('');
        this.newPassword.set('');
        this.confirmPassword.set('');
        this.savingPassword.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.pwErr.set(profileError(err));
        this.savingPassword.set(false);
      },
    });
  }

  logout() {
    this.auth.logout();
  }

  // Opens the search page already filled with this route (the search page restores "lastSearch").
  searchRoute(source: string, destination: string) {
    try {
      sessionStorage.setItem('lastSearch', JSON.stringify({ source, destination, date: '' }));
    } catch {
      /* storage can be blocked, the search page simply opens empty */
    }
    this.router.navigate(['/search']);
  }

  departsIn(iso: string): string {
    const mins = Math.floor((new Date(iso).getTime() - Date.now()) / 60000);
    if (mins <= 0) return 'Departing now';
    const days = Math.floor(mins / 1440);
    const hours = Math.floor((mins % 1440) / 60);
    if (days > 0) return `in ${days}d ${hours}h`;
    return hours > 0 ? `in ${hours}h ${mins % 60}m` : `in ${mins}m`;
  }
}