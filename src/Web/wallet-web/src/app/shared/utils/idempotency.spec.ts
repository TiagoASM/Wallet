import { needsNewIdempotencyKey, newIdempotencyKey } from './idempotency';

describe('idempotency', () => {
  it('creates a different key every time', () => {
    expect(newIdempotencyKey()).not.toEqual(newIdempotencyKey());
  });

  it.each([200, 201, 400, 404, 422])('needs a new key after a final answer (%s)', (status) => {
    expect(needsNewIdempotencyKey(status)).toBe(true);
  });

  it.each([undefined, 409, 500, 502, 503])('keeps the key to retry safely (%s)', (status) => {
    expect(needsNewIdempotencyKey(status)).toBe(false);
  });
});
