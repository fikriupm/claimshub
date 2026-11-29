import { HttpErrorResponse } from '@angular/common/http';

// A ProblemDetails error from the API, in a shape the screens can show.
export interface Problem {
  status: number;
  title: string;
  detail: string | null;
  /** Field errors from a 400, keyed by lower-case field name ("policyid"). */
  fieldErrors: Record<string, string[]>;
}

// Plain words instead of HTTP phrases such as "Bad Request". The server's detail says what is wrong.
const STATUS_TITLES: Record<number, string> = {
  400: 'Check your input',
  401: 'Unknown user',
  403: 'Not allowed',
  404: 'Not found',
  409: 'Cannot do this now',
  500: 'Something went wrong on the server',
};

export function toProblem(error: unknown): Problem {
  if (!(error instanceof HttpErrorResponse)) {
    return { status: 0, title: 'Something went wrong', detail: 'Try again.', fieldErrors: {} };
  }

  const body = error.error;
  if (body && typeof body === 'object' && typeof body.title === 'string') {
    return {
      status: error.status,
      title: STATUS_TITLES[error.status] ?? body.title,
      detail: typeof body.detail === 'string' ? body.detail : null,
      fieldErrors: lowerCaseKeys(body.errors ?? {}),
    };
  }

  if (error.status === 0 || error.status >= 502) {
    return {
      status: error.status,
      title: 'Cannot reach the server',
      detail: 'Check that the API is running, then try again.',
      fieldErrors: {},
    };
  }

  return { status: error.status, title: 'Something went wrong', detail: 'Try again.', fieldErrors: {} };
}

export function fieldError(problem: Problem | null, field: string): string | null {
  return problem?.fieldErrors[field.toLowerCase()]?.[0] ?? null;
}

function lowerCaseKeys(errors: Record<string, string[]>): Record<string, string[]> {
  return Object.fromEntries(Object.entries(errors).map(([key, value]) => [key.toLowerCase(), value]));
}
