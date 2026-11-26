import { defineConfig } from '@hey-api/openapi-ts';

/**
 * Generates the Ledger API types and Angular client into src/app/api/ledger (never edit by hand).
 * Input is the committed snapshot openapi/ledger.json; refresh it with `npm run api:fetch` while
 * `aspire run` is up, then `npm run api:generate`.
 */
export default defineConfig({
  input: './openapi/ledger.json',
  output: {
    path: './src/app/api/ledger',
  },
  plugins: [
    // Relative path: the dev server proxies /api/ledger to the Ledger API (proxy.conf.mjs); the Gateway later.
    { name: '@hey-api/client-angular', baseUrl: '/api/ledger' },
    '@angular/common',
  ],
});
