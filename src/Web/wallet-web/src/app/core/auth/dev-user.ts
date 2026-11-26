import { Injectable, signal } from '@angular/core';

const STORAGE_KEY = 'wallet.dev-user-id';

/**
 * TEMPORARY, testing only (CLAUDE.md section 3.2): who we pretend to be, sent as X-User-Id.
 * Replaced by the Keycloak login in roadmap step 6.
 */
@Injectable({ providedIn: 'root' })
export class DevUser {
  private readonly current = signal(readStored());

  readonly userId = this.current.asReadonly();

  set(userId: string): void {
    const value = userId.trim();
    this.current.set(value);
    localStorage.setItem(STORAGE_KEY, value);
  }
}

function readStored(): string {
  return localStorage.getItem(STORAGE_KEY) ?? 'alice';
}
