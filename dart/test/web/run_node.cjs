// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Runs the dart2js build of test/web/conformance_web.dart under Node. See that file.
const fs = require('fs');
const path = require('path');
const root = path.resolve(__dirname, '..', '..');
globalThis.ionepalVectors = fs.readFileSync(path.resolve(root, '..', 'conformance', 'vectors.json'), 'utf8');
globalThis.ionepalFailed = 1;
require(path.resolve(root, process.argv[2] || '.dart_tool/conformance_web.js'));
process.on('exit', () => { process.exitCode = globalThis.ionepalFailed; });
