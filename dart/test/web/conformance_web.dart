// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
//
// The same conformance checks compiled to JavaScript (the Flutter web build path), run under Node:
//   dart compile js -O2 -o .dart_tool/conformance_web.js test/web/conformance_web.dart
//   node test/web/run_node.cjs
// run_node.cjs reads vectors.json and puts its text in globalThis.ionepalVectors (dart:io does not
// exist in JavaScript), then reads globalThis.ionepalFailed to set the exit code.

import 'dart:convert';
import 'dart:js_interop';

import '../src/conformance_checks.dart';

@JS('ionepalVectors')
external String get _vectors;

@JS('ionepalFailed')
external set _failed(int value);

void main() {
  final r = runConformance(jsonDecode(_vectors) as Map<String, dynamic>);
  r.failures.forEach(print);
  print('JavaScript (dart compile js) conformance');
  print(r.summary());
  _failed = r.failed == 0 && r.total > 0 ? 0 : 1;
}
