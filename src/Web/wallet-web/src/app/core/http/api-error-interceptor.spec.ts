import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Toasts } from '../toast/toasts';
import { apiErrorInterceptor } from './api-error-interceptor';

describe('apiErrorInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let toasts: Toasts;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([apiErrorInterceptor])), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    toasts = TestBed.inject(Toasts);
  });

  afterEach(() => backend.verify());

  function failingCall(url = '/api/ledger/accounts') {
    const result: { error?: unknown } = {};
    http.post(url, {}).subscribe({ error: (error) => (result.error = error) });
    return { request: backend.expectOne(url), result };
  }

  function toastMessages() {
    return toasts.all().map((toast) => [toast.message, toast.variant]);
  }

  it('shows the ProblemDetails detail as an error toast and still fails the call', () => {
    const { request, result } = failingCall();

    request.flush(
      { title: 'Not Found', status: 404, detail: 'Account was not found.', code: 'Ledger.AccountNotFound' },
      { status: 404, statusText: 'Not Found' },
    );

    expect(toastMessages()).toEqual([['Account was not found.', 'danger']]);
    expect(result.error).toBeDefined();
  });

  it('uses the title when there is no detail', () => {
    const { request } = failingCall();

    request.flush({ title: 'Conflict', status: 409 }, { status: 409, statusText: 'Conflict' });

    expect(toastMessages()).toEqual([['Conflict', 'danger']]);
  });

  it('falls back to a generic message when there is no ProblemDetails', () => {
    const { request } = failingCall();

    request.flush('Bad gateway', { status: 502, statusText: 'Bad Gateway' });

    expect(toastMessages()).toEqual([['Something went wrong (HTTP 502). Please try again.', 'danger']]);
  });

  it('explains when the server cannot be reached', () => {
    const { request } = failingCall();

    request.error(new ProgressEvent('error'));

    expect(toastMessages()[0][0]).toContain('Cannot reach the server');
  });

  it('ignores calls outside the API', () => {
    const { request } = failingCall('/assets/config.json');

    request.flush('missing', { status: 404, statusText: 'Not Found' });

    expect(toasts.all()).toEqual([]);
  });
});
