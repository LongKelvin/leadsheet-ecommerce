import { APP_BASE_HREF } from '@angular/common';
import { CommonEngine, isMainModule } from '@angular/ssr/node';
import express from 'express';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import bootstrap from './main.server';

const serverDistFolder = dirname(fileURLToPath(import.meta.url));
const browserDistFolder = resolve(serverDistFolder, '../browser');
const indexHtml = join(browserDistFolder, 'index.html'); // Use browser index.html

const app = express();
const commonEngine = new CommonEngine();

// OAuth callback route MUST be first, before any other routes
app.get('/auth/callback*', (req, res, next) => {
  console.log('CALLBACK ROUTE HIT:', req.url);
  console.log('Query params:', req.query);
  console.log('Serving client-side index.html for callback');

  // Set headers to prevent caching of the callback response
  res.set({
    'Cache-Control': 'no-cache, no-store, must-revalidate',
    'Pragma': 'no-cache',
    'Expires': '0'
  });

  res.sendFile(indexHtml, (err) => {
    if (err) {
      console.error('Error serving index.html for /auth/callback:', err);
      res.status(500).send('Server Error: Unable to serve callback page');
    } else {
      console.log('Successfully served client index.html for callback');
    }
  });
});


app.get('/auth/callback', (req, res, next) => {
  console.log('EXACT CALLBACK ROUTE HIT:', req.url);
  console.log('Query params:', req.query);
  console.log('Serving client-side index.html for exact callback');

  res.set({
    'Cache-Control': 'no-cache, no-store, must-revalidate',
    'Pragma': 'no-cache',
    'Expires': '0'
  });

  res.sendFile(indexHtml, (err) => {
    if (err) {
      console.error('Error serving index.html for exact /auth/callback:', err);
      res.status(500).send('Server Error: Unable to serve callback page');
    } else {
      console.log('Successfully served client index.html for exact callback');
    }
  });
});

/**
 * Serve static files from /browser
 * Pattern matches files with extensions only (e.g., .js, .css, .png)
 */
app.get(
  '**/*.*',
  express.static(browserDistFolder, {
    maxAge: '1y',
  })
);

/**
 * Handle all other requests by rendering the Angular application with SSR
 */
app.get('**', (req, res, next) => {
  console.log('Rendering SSR for:', req.url);
  const { protocol, originalUrl, baseUrl, headers } = req;

  commonEngine
    .render({
      bootstrap,
      documentFilePath: join(serverDistFolder, 'index.server.html'), // SSR template
      url: `${protocol}://${headers.host}${originalUrl}`,
      publicPath: browserDistFolder,
      providers: [{ provide: APP_BASE_HREF, useValue: baseUrl }],
    })
    .then((html) => res.send(html))
    .catch((err) => {
      console.error('SSR Error for', originalUrl, ':', err);
      next(err);
    });
});

/**
 * Start the server if this module is the main entry point
 */
if (isMainModule(import.meta.url)) {
  const port = process.env['PORT'] || 4000;
  app.listen(port, () => {
    console.log(`Node Express server listening on http://localhost:${port}`);
  });
}
