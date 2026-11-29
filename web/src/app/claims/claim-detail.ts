import {
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { ClaimsApi } from '../api/claims-api';
import { ClaimDetail as ClaimDetailModel } from '../api/models';
import { Problem, fieldError, toProblem } from '../api/problem';
import { Session, userName } from '../session/session';
import { MoneyPipe, StatusLabelPipe, TimestampPipe } from '../shared/format';
import { ProblemAlert } from '../shared/problem-alert';
import { Remote } from '../shared/remote';
import { StatusBadge } from '../shared/status-badge';

type Action = 'pickup' | 'reserve' | 'question' | 'answer' | 'settle' | 'reject';
type Decision = 'settle' | 'reject';

const TEXT_MAX_LENGTH = 2000;
/** A positive amount with at most 2 decimals. The server checks it again. */
const MONEY_PATTERN = /^\d{1,16}(\.\d{1,2})?$/;

@Component({
  selector: 'app-claim-detail',
  imports: [ReactiveFormsModule, RouterLink, MoneyPipe, TimestampPipe, StatusLabelPipe, StatusBadge, ProblemAlert],
  templateUrl: './claim-detail.html',
})
export class ClaimDetail {
  /** From the route parameter. */
  readonly id = input.required<string>();

  private readonly api = inject(ClaimsApi);
  private readonly injector = inject(Injector);
  protected readonly session = inject(Session);
  protected readonly claim = new Remote<ClaimDetailModel>();
  protected readonly busy = signal<Action | null>(null);
  protected readonly failed = signal<{ action: Action; problem: Problem } | null>(null);
  protected readonly confirming = signal<Decision | null>(null);
  protected readonly maxLength = TEXT_MAX_LENGTH;
  protected readonly userName = userName;
  private readonly confirmDialog = viewChild<ElementRef<HTMLDialogElement>>('confirmDialog');

  protected readonly answer = textControl();
  protected readonly question = textControl();
  protected readonly rejectReason = textControl();
  protected readonly settleAmount = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.pattern(MONEY_PATTERN)],
  });
  protected readonly reserveAmount = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.pattern(MONEY_PATTERN)],
  });

  // Hiding actions is for usability only. The server checks every role and ownership rule.
  protected readonly isOfficer = this.session.isOfficer;
  protected readonly isAssignedToMe = computed(
    () => this.claim.value()?.assignedOfficerId === this.session.user().id,
  );
  protected readonly isOpen = computed(() => {
    const status = this.claim.value()?.status;
    return status !== undefined && status !== 'Settled' && status !== 'Rejected';
  });
  protected readonly canPickUp = computed(
    () => this.isOfficer() && this.claim.value()?.status === 'Submitted' && this.claim.value()?.assignedOfficerId === null,
  );
  protected readonly canWork = computed(() => this.isOfficer() && this.isAssignedToMe() && this.isOpen());
  protected readonly hasOfficerActions = computed(() => this.canPickUp() || this.canWork());
  protected readonly canDecide = computed(() => this.canWork() && this.claim.value()?.status === 'UnderReview');
  protected readonly openQuestion = computed(
    () => this.claim.value()?.informationRequests.find((r) => r.answer === null) ?? null,
  );
  protected readonly canAnswer = computed(
    () => !this.isOfficer() && this.claim.value()?.status === 'AwaitingInfo' && this.openQuestion() !== null,
  );
  protected readonly backLink = computed(() => {
    if (!this.isOfficer()) return { path: '/claims', label: 'My claims' };
    return this.isAssignedToMe() ? { path: '/assigned', label: 'My claims' } : { path: '/queue', label: 'Queue' };
  });
  protected readonly nextStep = computed(() => {
    const claim = this.claim.value();
    if (!claim) return '';
    if (!this.isOfficer()) {
      switch (claim.status) {
        case 'Submitted': return 'An officer will pick up your claim and review it.';
        case 'UnderReview': return 'An officer is reviewing your claim.';
        case 'AwaitingInfo': return 'The officer needs more information. Answer the question below.';
        case 'Settled': return 'Your claim is settled. This decision is final.';
        case 'Rejected': return 'Your claim is rejected. The reason is shown below.';
      }
    }
    if (!this.isOpen()) return 'This claim is closed. It can no longer change.';
    if (this.canPickUp()) return 'This claim is in the queue. Pick it up to review it.';
    if (!this.isAssignedToMe()) return `Assigned to ${userName(claim.assignedOfficerId)}. Only that officer can act on it.`;
    return claim.status === 'AwaitingInfo'
      ? "Waiting for the claimant's answer. You can still change the reserve."
      : 'Review the claim. Ask a question, or settle or reject it.';
  });

  constructor() {
    effect(() => {
      const id = Number(this.id());
      untracked(() => this.claim.load(this.api.getClaim(id)));
    });
  }

  protected problemFor(action: Action): Problem | null {
    const failed = this.failed();
    return failed?.action === action ? failed.problem : null;
  }

  protected errorFor(action: Action, field: string, control: FormControl<string>, fallback: string): string | null {
    const serverError = fieldError(this.problemFor(action), field);
    if (serverError) return serverError;
    return control.invalid && control.touched ? fallback : null;
  }

  protected pickUp() {
    this.run('pickup', this.api.pickUp(this.claimId()));
  }

  protected saveReserve() {
    if (!this.isValid(this.reserveAmount)) return;
    this.run('reserve', this.api.setReserve(this.claimId(), Number(this.reserveAmount.value)), () =>
      this.reserveAmount.reset(),
    );
  }

  protected sendQuestion() {
    if (!this.isValid(this.question)) return;
    this.run('question', this.api.askQuestion(this.claimId(), this.question.value.trim()), () =>
      this.question.reset(),
    );
  }

  protected sendAnswer() {
    if (!this.isValid(this.answer)) return;
    this.run('answer', this.api.answer(this.claimId(), this.answer.value.trim()), () => this.answer.reset());
  }

  // Settle and reject are final legal decisions, so the officer confirms them first.
  protected askToConfirm(decision: Decision) {
    const control = decision === 'settle' ? this.settleAmount : this.rejectReason;
    if (!this.isValid(control)) return;
    this.confirming.set(decision);
    // Open only after the dialog shows this decision, never the previous one.
    afterNextRender(() => this.confirmDialog()?.nativeElement.showModal(), { injector: this.injector });
  }

  protected confirmDecision() {
    const decision = this.confirming();
    this.confirmDialog()?.nativeElement.close();
    if (decision === 'settle') {
      this.run('settle', this.api.settle(this.claimId(), Number(this.settleAmount.value)));
    } else if (decision === 'reject') {
      this.run('reject', this.api.reject(this.claimId(), this.rejectReason.value.trim()));
    }
  }

  protected cancelDecision() {
    this.confirmDialog()?.nativeElement.close();
  }

  private claimId(): number {
    return this.claim.value()!.id;
  }

  private isValid(control: FormControl<string>): boolean {
    control.markAsTouched();
    return control.valid;
  }

  private run(action: Action, request: Observable<ClaimDetailModel>, onSuccess?: () => void) {
    this.busy.set(action);
    this.failed.set(null);
    request.subscribe({
      next: (updated) => {
        this.claim.value.set(updated);
        this.busy.set(null);
        onSuccess?.();
      },
      error: (error) => {
        this.failed.set({ action, problem: toProblem(error) });
        this.busy.set(null);
      },
    });
  }
}

function textControl() {
  return new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(TEXT_MAX_LENGTH), Validators.pattern(/\S/)],
  });
}
