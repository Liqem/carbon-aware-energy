import { createServer } from './neso-stub.mjs';

const port = Number(process.env.NESO_STUB_PORT ?? 5100);
createServer().listen(port, () => console.log(`NESO stub listening on http://localhost:${port}`));
