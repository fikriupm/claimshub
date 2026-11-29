import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Session } from './session';

export const userIdInterceptor: HttpInterceptorFn = (request, next) => {
  const userId = inject(Session).user().id;
  return next(request.clone({ setHeaders: { 'X-User-Id': String(userId) } }));
};
