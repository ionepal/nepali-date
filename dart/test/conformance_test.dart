// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
//
// Runs the shared conformance vectors (../../conformance/vectors.json) that every ionepal library
// must pass. A plain program (no package:test): `dart run test/conformance_test.dart`.
// Exit code 0 = every vector passed, 1 = a failure.

import 'dart:convert';
import 'dart:io';

import 'src/conformance_checks.dart';

void main() {
  final script = File.fromUri(Platform.script);
  final vectors = File.fromUri(script.parent.uri.resolve('../../conformance/vectors.json'));
  final v = jsonDecode(vectors.readAsStringSync()) as Map<String, dynamic>;
  final r = runConformance(v);
  r.failures.forEach(print);
  print('Dart VM conformance (${vectors.path})');
  print(r.summary());
  exitCode = r.failed == 0 && r.total > 0 ? 0 : 1;
}
