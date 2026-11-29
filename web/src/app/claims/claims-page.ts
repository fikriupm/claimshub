import { Component, computed, effect, inject, input, untracked } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ClaimListKind, ClaimsApi } from '../api/claims-api';
import { ClaimSummary } from '../api/models';
import { ClaimList } from '../shared/claim-list';
import { ProblemAlert } from '../shared/problem-alert';
import { Remote } from '../shared/remote';

const PAGES: Record<ClaimListKind, { title: string; hint: string; empty: string }> = {
  mine: {
    title: 'My claims',
    hint: 'Newest first. Open a claim to see its timeline.',
    empty: 'You have no claims yet.',
  },
  queue: {
    title: 'Queue',
    hint: 'Unassigned claims, oldest first. Open one to read it and pick it up.',
    empty: 'The queue is empty.',
  },
  assigned: {
    title: 'My claims',
    hint: 'Open claims assigned to you, oldest first.',
    empty: 'You have no open claims.',
  },
};

@Component({
  selector: 'app-claims-page',
  imports: [ClaimList, ProblemAlert, RouterLink],
  template: `
    <div class="page-head">
      <div>
        <h1>{{ page().title }}</h1>
        <p class="muted">{{ page().hint }}</p>
      </div>
      @if (list() === 'mine') {
        <a class="btn btn-primary" routerLink="/claims/new">Submit a claim</a>
      }
    </div>

    <app-problem-alert [problem]="claims.problem()" />
    @if (claims.loading()) {
      <p class="muted" aria-live="polite">Loading claims…</p>
    } @else if (claims.value(); as value) {
      <app-claim-list [claims]="value" [emptyText]="page().empty" />
    }
  `,
})
export class ClaimsPage {
  /** From the route data. */
  readonly list = input.required<ClaimListKind>();
  protected readonly page = computed(() => PAGES[this.list()]);
  protected readonly claims = new Remote<ClaimSummary[]>();
  private readonly api = inject(ClaimsApi);

  constructor() {
    effect(() => {
      const kind = this.list();
      untracked(() => this.claims.load(this.api.listClaims(kind)));
    });
  }
}
