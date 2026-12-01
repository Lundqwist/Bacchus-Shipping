// Development only: the React dev server forwards API calls, the sitemap and robots.txt to the
// ASP.NET Core server, so the browser sees one origin (cookies work, no CORS needed).
const { createProxyMiddleware } = require('http-proxy-middleware');

module.exports = function (app) {
  app.use(
    createProxyMiddleware(['/api', '/sitemap.xml', '/robots.txt'], {
      // API_URL lets a second copy run side by side, e.g. API_URL=http://localhost:5120 PORT=3120 npm start
      target: process.env.API_URL || 'http://localhost:5110',
      changeOrigin: false,
      logLevel: 'warn',
    })
  );
};
