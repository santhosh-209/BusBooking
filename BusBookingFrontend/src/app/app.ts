import { Component, HostListener, inject, signal } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { AuthService } from './core/services/auth.service';

@Component({
  imports: [RouterOutlet, RouterLink],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly title = signal('BusBookingFrontend');
  protected readonly auth = inject(AuthService);
  protected readonly menuOpen = signal(false);

  constructor() {
    // On every page load, ask the backend who is logged in (the cookie survives a refresh).
    this.auth.refresh().subscribe();
  }

  toggleMenu(event: Event) {
    event.stopPropagation();   // so the click is not also treated as "click outside"
    this.menuOpen.update((open) => !open);
  }

  closeMenu() {
    this.menuOpen.set(false);
  }

  logout() {
    this.closeMenu();
    this.auth.logout();
  }

  @HostListener('document:click')
  onDocumentClick() {
    this.closeMenu();
  }

  @HostListener('document:keydown.escape')
  onEscape() {
    this.closeMenu();
  }
}