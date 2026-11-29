import { signal } from '@angular/core';
import { Observable } from 'rxjs';
import { Problem, toProblem } from '../api/problem';

// One loaded value with its loading and error state. Used by every screen that reads from the API.
export class Remote<T> {
  readonly value = signal<T | undefined>(undefined);
  readonly loading = signal(false);
  readonly problem = signal<Problem | null>(null);

  load(source: Observable<T>) {
    this.loading.set(true);
    this.problem.set(null);
    source.subscribe({
      next: (value) => {
        this.value.set(value);
        this.loading.set(false);
      },
      error: (error) => {
        this.problem.set(toProblem(error));
        this.loading.set(false);
      },
    });
  }
}
