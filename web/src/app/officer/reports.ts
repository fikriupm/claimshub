import { Component, computed, inject } from '@angular/core';
import { ClaimsApi } from '../api/claims-api';
import { Exposure, OfficerWorkload } from '../api/models';
import { MoneyPipe } from '../shared/format';
import { ProblemAlert } from '../shared/problem-alert';
import { Remote } from '../shared/remote';

@Component({
  selector: 'app-reports',
  imports: [MoneyPipe, ProblemAlert],
  template: `
    <h1>Reports</h1>

    <section class="section" aria-labelledby="workload-title">
      <h2 id="workload-title">Workload</h2>
      <p class="muted">Claims per officer. Closed = settled and rejected. The bar shows open claims, on one scale for all officers.</p>
      <app-problem-alert [problem]="workload.problem()" />
      @if (workload.loading()) {
        <p class="muted" aria-live="polite">Loading workload…</p>
      } @else if (workload.value(); as rows) {
        <ul class="list">
          @for (row of rows; track row.officerId) {
            <li class="row">
              <span class="row-main">
                <span class="row-title">{{ row.officerName }}</span>
                <span class="row-sub">
                  @if (row.oldestOpenClaimAgeDays === null) {
                    No open claims
                  } @else {
                    Oldest open claim: {{ row.oldestOpenClaimAgeDays }}
                    {{ row.oldestOpenClaimAgeDays === 1 ? 'day' : 'days' }}
                  }
                </span>
                @if (maxOpen() > 0) {
                  <span class="bar-track" aria-hidden="true">
                    <span class="bar-fill" [style.width.%]="(row.openClaims / maxOpen()) * 100"></span>
                  </span>
                }
              </span>
              <span class="row-figures">
                <span><strong>{{ row.openClaims }}</strong> open</span>
                <span><strong>{{ row.closedClaims }}</strong> closed</span>
              </span>
            </li>
          }
        </ul>
      }
    </section>

    <section class="section" aria-labelledby="exposure-title">
      <h2 id="exposure-title">Exposure</h2>
      <p class="muted">Sum of reserves on open claims. Each currency is shown on its own; amounts are never converted.</p>
      <app-problem-alert [problem]="exposure.problem()" />
      @if (exposure.loading()) {
        <p class="muted" aria-live="polite">Loading exposure…</p>
      } @else if (exposure.value(); as rows) {
        @if (rows.length === 0) {
          <p class="empty">No open claims, so there is no exposure.</p>
        } @else {
          <ul class="list">
            @for (row of rows; track row.market + row.type + row.currency) {
              <li class="row">
                <span class="row-main">
                  <span class="row-title">{{ row.market }} · {{ row.type }}</span>
                  <span class="row-sub">
                    {{ row.openClaims }} open {{ row.openClaims === 1 ? 'claim' : 'claims' }}
                  </span>
                </span>
                <span class="row-amount">{{ row.totalReserve | money: row.currency }}</span>
              </li>
            }
          </ul>
        }
      }
    </section>
  `,
})
export class Reports {
  protected readonly workload = new Remote<OfficerWorkload[]>();
  protected readonly exposure = new Remote<Exposure[]>();
  /** The longest bar is the officer with the most open claims. */
  protected readonly maxOpen = computed(() =>
    Math.max(0, ...(this.workload.value() ?? []).map((row) => row.openClaims)),
  );

  constructor() {
    const api = inject(ClaimsApi);
    this.workload.load(api.workload());
    this.exposure.load(api.exposure());
  }
}
