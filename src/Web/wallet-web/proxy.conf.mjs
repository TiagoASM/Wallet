// Dev server proxy: the browser calls /api/ledger/... on port 4200 (same origin, so no CORS) and the
// dev server forwards it to the Ledger API. Aspire passes the API address through environment variables
// (WithReference in AppHost.cs). The Gateway will take over this role in roadmap step 6.
const ledgerApi =
  process.env['services__ledger-api__https__0'] ??
  process.env['services__ledger-api__http__0'] ??
  process.env['LEDGER_API_HTTPS'] ??
  process.env['LEDGER_API_HTTP'];

if (ledgerApi) {
  console.log(`[proxy] /api/ledger -> ${ledgerApi}`);
} else {
  console.warn('[proxy] Ledger API address not found. Start the app with `aspire run`.');
}

export default ledgerApi
  ? {
      '/api/ledger': {
        target: ledgerApi,
        // Local development certificate.
        secure: false,
        changeOrigin: true,
        pathRewrite: { '^/api/ledger': '' },
      },
    }
  : {};
