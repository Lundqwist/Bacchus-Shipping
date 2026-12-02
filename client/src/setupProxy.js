// Development only: the React dev server forwards API calls, the sitemap and robots.txt to the
// ASP.NET Core server, so the browser sees one origin (cookies work, no CORS needed).
const { createProxyMiddleware } = require('http-proxy-middleware');

// Create React App finds this file by its name (src/setupProxy.js) and runs it when `npm start` begins.
// "app" is the dev server; app.use(...) adds a step that handles matching requests.
module.exports = function (app) {
  app.use(
    // Requests whose path starts with one of these are sent on to the API server ("target").
    createProxyMiddleware(['/api', '/sitemap.xml', '/robots.txt'], {
      // API_URL lets a second copy run side by side, e.g. API_URL=http://localhost:5120 PORT=3120 npm start
      target: process.env.API_URL || 'http://localhost:5110',
      // Keep the browser's own address in the request, so the API sees the same site as the browser.
      changeOrigin: false,
      // Only print warnings and errors, not a line for every request.
      logLevel: 'warn',
    })
  );
};
