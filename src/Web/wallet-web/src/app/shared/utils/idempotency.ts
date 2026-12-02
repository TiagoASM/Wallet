/**
 * Idempotency keys for requests that move money (backend header `Idempotency-Key`).
 *
 * A form creates one key when it opens and sends it on every submit, so a retry after a timeout or a double click
 * is recognised by the server and never moves money twice. Once the server has given a final answer, the next
 * submit is a new operation and needs a new key (otherwise a changed amount would be rejected with 422).
 */
export function newIdempotencyKey(): string {
  return crypto.randomUUID();
}

/**
 * True when the server definitely answered and remembered that answer for the key: the next submit needs a new key.
 * No status (network error or timeout), 409 (still running or conflict) and 5xx are not remembered by the server,
 * so the same key must be reused to retry safely.
 */
export function needsNewIdempotencyKey(status: number | undefined): boolean {
  if (status === undefined) {
    return false;
  }

  return status < 500 && status !== 409;
}
