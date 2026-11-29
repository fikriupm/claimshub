import { inject } from '@angular/core';
import { CanMatchFn } from '@angular/router';
import { UserRole } from '../api/models';
import { Session } from './session';

// Usability only: it hides screens for the other role. The server enforces every rule.
// Returns false (not a redirect), so the router tries the next route, for example "claims/:id".
export function roleGuard(role: UserRole): CanMatchFn {
  return () => inject(Session).user().role === role;
}
