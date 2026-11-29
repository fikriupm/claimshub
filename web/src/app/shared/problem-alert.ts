import { Component, computed, input } from '@angular/core';
import { Problem } from '../api/problem';

@Component({
  selector: 'app-problem-alert',
  template: `
    @if (problem(); as p) {
      <div class="alert" role="alert">
        <p class="alert-title">{{ p.title }}</p>
        @if (p.detail) {
          <p>{{ p.detail }}</p>
        }
        @if (hasFieldErrors()) {
          <p>Fix the fields marked below.</p>
        }
      </div>
    }
  `,
})
export class ProblemAlert {
  readonly problem = input<Problem | null>(null);
  protected readonly hasFieldErrors = computed(
    () => Object.keys(this.problem()?.fieldErrors ?? {}).length > 0,
  );
}
