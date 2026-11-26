import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { DevUser } from './dev-user';
import { devUserInterceptor } from './dev-user-interceptor';

describe('devUserInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([devUserInterceptor])), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('adds X-User-Id to API calls', () => {
    TestBed.inject(DevUser).set('Tiago');

    http.get('/api/ledger/accounts').subscribe();

    expect(backend.expectOne('/api/ledger/accounts').request.headers.get('X-User-Id')).toBe('Tiago');
  });

  it('leaves other requests untouched', () => {
    http.get('/assets/logo.svg').subscribe();

    expect(backend.expectOne('/assets/logo.svg').request.headers.has('X-User-Id')).toBe(false);
  });
});
