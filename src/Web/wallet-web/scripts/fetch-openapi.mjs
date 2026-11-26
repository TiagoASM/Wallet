// Saves the Ledger OpenAPI document to openapi/ledger.json (the input of `npm run api:generate`).
// Needs `aspire run` (it goes through the dev server proxy). Usage: npm run api:fetch [-- <url>]
import { writeFile } from 'node:fs/promises';

const url = process.argv[2] ?? 'http://localhost:4200/api/ledger/openapi/v1.json';

const response = await fetch(url);
if (!response.ok) {
  console.error(`Could not fetch ${url}: ${response.status} ${response.statusText}. Is aspire run up?`);
  process.exit(1);
}

const document = await response.json();

// The server address is machine-specific; the client uses the relative /api/ledger base URL instead.
delete document.servers;

await writeFile(new URL('../openapi/ledger.json', import.meta.url), JSON.stringify(document, null, 2) + '\n');
console.log(`Saved openapi/ledger.json from ${url}`);
