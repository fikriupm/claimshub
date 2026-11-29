import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { SEEDED_USERS, Session } from './session/session';

const CLAIMANT_LINKS = [
  { path: '/claims', label: 'My claims' },
  { path: '/notifications', label: 'Notifications' },
];
const OFFICER_LINKS = [
  { path: '/queue', label: 'Queue' },
  { path: '/assigned', label: 'My claims' },
  { path: '/reports', label: 'Reports' },
];

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
})
export class App {
  protected readonly session = inject(Session);
  private readonly router = inject(Router);
  protected readonly users = SEEDED_USERS;
  protected readonly links = computed(() => (this.session.isOfficer() ? OFFICER_LINKS : CLAIMANT_LINKS));

  protected switchUser(event: Event) {
    this.session.switchTo(Number((event.target as HTMLSelectElement).value));
    // Start on the new user's home screen. Data from the last user is not reused.
    this.router.navigateByUrl('/');
  }
}
