import { Injectable, computed, signal } from '@angular/core';
import { UserRole } from '../api/models';

export interface SeededUser {
  id: number;
  name: string;
  role: UserRole;
}

// The users from the API seed data. Fake login: the server checks every role and ownership rule.
export const SEEDED_USERS: readonly SeededUser[] = [
  { id: 1, name: 'Claimant 1', role: 'Claimant' },
  { id: 2, name: 'Claimant 2', role: 'Claimant' },
  { id: 3, name: 'Officer 1', role: 'Officer' },
  { id: 4, name: 'Officer 2', role: 'Officer' },
];

const STORAGE_KEY = 'claimshub.userId';

@Injectable({ providedIn: 'root' })
export class Session {
  readonly user = signal<SeededUser>(readStoredUser());
  readonly isOfficer = computed(() => this.user().role === 'Officer');

  switchTo(userId: number) {
    const user = SEEDED_USERS.find((u) => u.id === userId);
    if (!user) return;
    this.user.set(user);
    try {
      localStorage.setItem(STORAGE_KEY, String(user.id));
    } catch {
      // Storage can be blocked. The picker still works for this visit.
    }
  }
}

export function userName(userId: number | null): string {
  return SEEDED_USERS.find((u) => u.id === userId)?.name ?? `User ${userId}`;
}

function readStoredUser(): SeededUser {
  try {
    const stored = Number(localStorage.getItem(STORAGE_KEY));
    return SEEDED_USERS.find((u) => u.id === stored) ?? SEEDED_USERS[0];
  } catch {
    return SEEDED_USERS[0];
  }
}
