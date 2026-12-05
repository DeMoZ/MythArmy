const http = require('http'), fs = require('fs'), path = require('path');
const root = path.resolve(process.argv[2]), port = +process.argv[3];
const types = {'.html': 'text/html', '.js': 'application/javascript', '.wasm': 'application/wasm', '.data': 'application/octet-stream', '.json': 'application/json', '.png': 'image/png', '.css': 'text/css', '.ico': 'image/x-icon'};
http.createServer((q, r) => {
  let p = path.resolve(root, '.' + decodeURIComponent(q.url.split('?')[0]));
  if (p !== root && !p.startsWith(root + path.sep)) { r.writeHead(403); return r.end(); }
  if (fs.existsSync(p) && fs.statSync(p).isDirectory()) p = path.join(p, 'index.html');
  fs.readFile(p, (e, d) => {
    if (e) { r.writeHead(404); return r.end(); }
    r.writeHead(200, {'Content-Type': types[path.extname(p)] || 'application/octet-stream', 'Cache-Control': 'no-store'});
    r.end(d);
  });
}).listen(port, '0.0.0.0');
