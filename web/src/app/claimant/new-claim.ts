import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ClaimsApi } from '../api/claims-api';
import { Policy } from '../api/models';
import { Problem, fieldError, toProblem } from '../api/problem';
import { ProblemAlert } from '../shared/problem-alert';
import { Remote } from '../shared/remote';

const DESCRIPTION_MAX_LENGTH = 2000;

@Component({
  selector: 'app-new-claim',
  imports: [ReactiveFormsModule, ProblemAlert, RouterLink],
  template: `
    <a class="back" routerLink="/claims">← My claims</a>
    <h1>Submit a claim</h1>
    <p class="muted">Tell us what happened. An officer will review your claim.</p>

    <app-problem-alert [problem]="policies.problem()" />
    @if (policies.value()?.length === 0) {
      <p class="empty">You have no policies, so you cannot submit a claim.</p>
    } @else if (policies.value(); as list) {
      <form class="panel form" [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <app-problem-alert [problem]="problem()" />

        <div class="field">
          <label for="policy">Policy</label>
          <select id="policy" formControlName="policyId" [attr.aria-invalid]="showError('policyId')">
            <option [ngValue]="null" disabled>Choose a policy</option>
            @for (policy of list; track policy.id) {
              <option [ngValue]="policy.id">
                {{ policy.policyNumber }} · {{ policy.type }} · {{ policy.market }}
              </option>
            }
          </select>
          @if (showError('policyId')) {
            <p class="field-error">{{ errorFor('policyId', 'Choose the policy this claim is for.') }}</p>
          }
        </div>

        <div class="field">
          <label for="incidentDate">Date of the incident</label>
          <input id="incidentDate" type="date" formControlName="incidentDate" [max]="today"
                 [attr.aria-invalid]="showError('incidentDate')" />
          @if (showError('incidentDate')) {
            <p class="field-error">{{ errorFor('incidentDate', 'Enter the date of the incident.') }}</p>
          }
        </div>

        <div class="field">
          <label for="description">What happened</label>
          <textarea id="description" rows="5" formControlName="description"
                    [attr.maxlength]="maxLength" [attr.aria-invalid]="showError('description')"
                    placeholder="For example: another car hit my rear bumper at a junction."></textarea>
          @if (showError('description')) {
            <p class="field-error">{{ errorFor('description', 'Describe what happened.') }}</p>
          }
        </div>

        <div class="form-actions">
          <button class="btn btn-primary" type="submit" [disabled]="busy()">
            {{ busy() ? 'Submitting…' : 'Submit claim' }}
          </button>
        </div>
      </form>
    } @else if (policies.loading()) {
      <p class="muted" aria-live="polite">Loading your policies…</p>
    }
  `,
})
export class NewClaim {
  private readonly api = inject(ClaimsApi);
  private readonly router = inject(Router);

  protected readonly policies = new Remote<Policy[]>();
  protected readonly problem = signal<Problem | null>(null);
  protected readonly busy = signal(false);
  protected readonly submitted = signal(false);
  protected readonly maxLength = DESCRIPTION_MAX_LENGTH;
  /** The browser's today as "YYYY-MM-DD". The server allows up to UTC today + 1 day. */
  protected readonly today = localToday();

  protected readonly form = new FormGroup({
    policyId: new FormControl<number | null>(null, Validators.required),
    incidentDate: new FormControl('', { nonNullable: true, validators: Validators.required }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(DESCRIPTION_MAX_LENGTH)],
    }),
  });

  constructor() {
    this.policies.load(this.api.myPolicies());
  }

  protected showError(field: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[field];
    return (this.submitted() && control.invalid) || fieldError(this.problem(), field) !== null;
  }

  protected errorFor(field: string, fallback: string): string {
    return fieldError(this.problem(), field) ?? fallback;
  }

  protected submit() {
    this.submitted.set(true);
    if (this.form.invalid) return;

    const { policyId, incidentDate, description } = this.form.getRawValue();
    this.busy.set(true);
    this.problem.set(null);
    this.api.submitClaim({ policyId: policyId!, incidentDate, description: description.trim() }).subscribe({
      next: (claim) => this.router.navigate(['/claims', claim.id]),
      error: (error) => {
        this.problem.set(toProblem(error));
        this.busy.set(false);
      },
    });
  }
}

function localToday(): string {
  const now = new Date();
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
}
